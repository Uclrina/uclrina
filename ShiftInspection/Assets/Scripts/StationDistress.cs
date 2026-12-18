using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    sealed class Signal {
        internal GameObject object3D;
        internal Material finish,pool;
        internal Transform glow;
        internal int step,contactTick=-100;
        internal double rescuedAt=-1;
    }
    readonly Dictionary<string,Signal> signals=new Dictionary<string,Signal>();
    readonly List<string> closedSignals=new List<string>();
    readonly AudioClip[] calls=new AudioClip[5];
    int lastMark,lastCaution=-1;
    AudioSource callSource;
    double nextChime;
    int lastSaved=-1;
    bool resultsPlayed;
    bool wearerDown;

    // A lamp belongs to one casualty. A change in the room rescue count alone
    // must never turn an absent player's lamp green.
    internal void SetDistress(StationMessage snapshot,StationPlayer local) {
        if(lastCaution>=0 && snapshot.Caution>=0 && snapshot.cautionUntil!=lastCaution &&
            (StationLayout.Floor(snapshot.Caution)==StationLayout.Floor(local.tile) || local.tile==StationLayout.SecurityConsole))
            PlayHardware(19,-.15f,.17f);
        lastCaution=snapshot.cautionUntil;
        closedSignals.Clear();
        foreach(var pair in signals)
            if(pair.Value.rescuedAt<0 || snapshot.Finished)closedSignals.Add(pair.Key);
        bool rescued=snapshot.rescues>lastSaved && lastSaved>=0;
        bool down=local.condition?.lost==true;
        if(!snapshot.Finished && lastSaved>=0 && down!=wearerDown) {
            if(down)PlayHardware(17,0,.2f);
            else if(rescued)PlayHardware(18,0,.22f);
        }
        wearerDown=down;
        int tick=0;
        bool released=false;
        foreach(var member in snapshot.players) {
            if(snapshot.Finished)break;
            signals.TryGetValue(member.id,out var signal);
            if(member.condition?.lost!=true) {
                if(rescued && signal!=null && signal.rescuedAt<0 && member.condition!=null) {
                    closedSignals.Remove(member.id);
                    signal.rescuedAt=Time.realtimeSinceStartupAsDouble;
                    signal.finish.SetFloat("_Aid",1);
                }
                continue;
            }
            closedSignals.Remove(member.id);
            if(signal==null) {
                var source=Resources.Load<GameObject>("Folklore/ContactLamp");
                if(!source) continue;
                signal=new Signal{object3D=Object.Instantiate(source,root.transform,false),
                    finish=new Material(Resources.Load<Shader>("FolkloreSkin"))};
                foreach(var r in signal.object3D.GetComponentsInChildren<Renderer>()) r.sharedMaterial=signal.finish;
                if(groundShader) {
                    signal.pool=new Material(groundShader);
                    signal.glow=Ground(root.transform,1.25f,1.25f,signal.pool);
                }
                signals.Add(member.id,signal);
            }
            Vector3 point=Tile(member.tile,.018f);
            Vector3 shift=CrewOffset(member,snapshot.players,out var offset);
            signal.object3D.transform.position=point+shift+offset;
            if(signal.glow) signal.glow.position=signal.object3D.transform.position+Vector3.up*.012f;
            signal.finish.SetFloat("_LampBase",signal.object3D.transform.position.y);
            signal.rescuedAt=-1;
            // A full green lamp requires the server's lost -> awake transition.
            int aid=Mathf.Clamp(member.condition.aid,0,99);
            int step=aid==0?0:1+aid*3/100;
            bool near=StationCrew.InContact(local,member,layout);
            // The move and the contact reset arrive in separate packets. A
            // skipped progress update must not silence the returning spring.
            int clock=snapshot.watch?.tick??(int)(Time.realtimeSinceStartupAsDouble*5);
            if(step==0 && signal.step>0 && clock-signal.contactTick<=2)released=true;
            if(near && step>signal.step)tick=Mathf.Max(tick,step);
            signal.step=step;
            if(step==0)signal.contactTick=-100;
            else if(near)signal.contactTick=clock;
            signal.finish.SetFloat("_Aid",aid*.01f);
        }
        foreach(var id in closedSignals) RemoveSignal(id);
        if(!snapshot.Finished) {
            if(tick>0)PlayHardware(10+tick,0,.13f);
            else if(released)PlayHardware(14,0,.14f);
        }
        if(snapshot.Finished && !resultsPlayed) {
            PlayCall(snapshot.failed?3:2);
            resultsPlayed=true;
        } else if(rescued) PlayCall(1);
        else if(!snapshot.Finished && snapshot.markUntil>lastMark) PlayCall(4);
        lastMark=snapshot.markUntil;
        lastSaved=snapshot.rescues;
        if(signals.Count==0) nextChime=0;
    }

    void RemoveSignal(string id) {
        var item=signals[id];
        item.object3D.SetActive(false);
        DestroyOwned(item.object3D);
        if(item.glow) DestroyOwned(item.glow.gameObject);
        if(item.pool) DestroyOwned(item.pool);
        DestroyOwned(item.finish);
        signals.Remove(id);
    }

    void PulseSignals() {
        if(signals.Count==0) return;
        double now=Time.realtimeSinceStartupAsDouble;
        bool waiting=false;
        closedSignals.Clear();
        float pulse=Mathf.Pow(.5f+.5f*Mathf.Cos((float)(now%1.4)*Mathf.PI/0.7f),3);
        foreach(var pair in signals) {
            var signal=pair.Value;
            bool done=signal.rescuedAt>=0;
            if(done && now-signal.rescuedAt>=1.25) {
                closedSignals.Add(pair.Key);
                continue;
            }
            waiting|=!done && signal.step==0;
            signal.finish.SetFloat("_Signal",done?1:.48f+.52f*pulse);
            if(signal.pool) {
                Color hue=done?new Color(.07f,1,.65f,0):signal.step>0?
                    new Color(1,.5f,.052f,0):new Color(1,.11f,.024f,0);
                signal.pool.color=hue*(done?.39f:.14f+.24f*pulse);
            }
        }
        foreach(var id in closedSignals)RemoveSignal(id);
        if(!waiting)return;
        if(now<nextChime || cueTime>0) return;
        PlayCall(0);
        nextChime=now+5.6;
    }

    void PlayCall(int mode) {
        if(!callSource) {
            callSource=root.AddComponent<AudioSource>();
            callSource.playOnAwake=false;
            callSource.spatialBlend=0;
        }
        if(!calls[mode]) {
            const int rate=24000;
            float[] notes=mode switch {
                0=>new[]{830f,622f},1=>new[]{392f,587f,784f},
                4=>new[]{523f,698f},2=>new[]{294f,440f,587f,740f},_=>new[]{330f,247f,196f,147f}
            };
            var data=new float[rate*2];
            for(int k=0;k<notes.Length;k++) {
                int start=(int)(k*rate*(mode<2?.16f:.3f));
                for(int j=0;j<rate;j++) {
                    float time=(float)j/rate;
                    float phase=2*Mathf.PI*notes[k]*time;
                    float env=Mathf.Min(1,time*100)*Mathf.Exp(-time*(mode==0?19:7));
                    data[start+j]+=env*(.68f*Mathf.Sin(phase)+.19f*Mathf.Sin(2.01f*phase));
                }
            }
            calls[mode]=AudioClip.Create("Shift signal "+mode,data.Length,1,rate,false);
            calls[mode].SetData(data,0);
        }
        DuckAmbience();
        callSource.PlayOneShot(calls[mode],mode==0?.13f:.22f);
    }

    void DisposeSignals() {
        foreach(var pair in signals) {
            if(pair.Value.pool) DestroyOwned(pair.Value.pool);
            DestroyOwned(pair.Value.finish);
        }
        signals.Clear();
        foreach(var clip in calls) if(clip) DestroyOwned(clip);
    }
}
}
