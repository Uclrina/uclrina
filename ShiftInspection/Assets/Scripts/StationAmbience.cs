using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    // Same transport for every stem. Changing cameras only changes gains.
    readonly AudioSource[] beds=new AudioSource[6];
    float duckFor,pressure;
    bool lastPress;
    readonly AudioClip[] contacts=new AudioClip[20];
    AudioSource heartbeat;
    bool straining;
    float nextBeat;
    readonly AudioSource[] hardwareVoices=new AudioSource[8];
    readonly float[] trims=new float[8];
    int lastCue,lastCallers;
    float contactMix=1;

    void PrepareAmbience() {
        string[] parts={"Snap","Desk","Wait","Go","Throw","Valve","Latch","Stamp","Bell","Recall","Retreat",
            "Tooth0","Tooth1","Tooth2","Spring","CarrierLost","CarrierBack","Brace","Rise","Chalk"};
        heartbeat=root.AddComponent<AudioSource>();
        heartbeat.playOnAwake=false;
        heartbeat.spatialBlend=0;
        heartbeat.priority=184;
        heartbeat.clip=Resources.Load<AudioClip>("NightAudio/FoleyHeart");
        for(int i=0;i<parts.Length;i++)contacts[i]=Resources.Load<AudioClip>("NightAudio/Foley"+parts[i]);
        for(int i=0;i<hardwareVoices.Length;i++) {
            var source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.priority=175;
            hardwareVoices[i]=source;
        }
        string[] names={"Return","Strain","Motor","ReturnPipe","Gust","Monitor"};
        for(int i=0;i<names.Length;i++) {
            var clip=Resources.Load<AudioClip>("NightAudio/"+names[i]);
            if(!clip) continue;
            var source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.loop=true;
            source.priority=180;
            source.volume=0;
            source.clip=clip;
            beds[i]=source;
        }
    }
    void StartAmbience() {
        double start=AudioSettings.dspTime+.15;
        foreach(var source in beds) if(source) source.PlayScheduled(start);
    }

    internal void DuckAmbience() => duckFor=.65f;

    void PlayHardware(int part,float pan,float gain) {
        int lane=part==19?7:part>=17?6:part>=15?5:part>=11?4:part==0?0:part<=3 || part==10?1:part<=6?2:3;
        var source=hardwareVoices[lane];
        if(!source || !contacts[part])return;
        source.clip=contacts[part];
        source.panStereo=pan;
        trims[lane]=gain;
        source.volume=gain*contactMix;
        source.Play();
    }

    void HearSignal(StationPlayer[] players,string localId) {
        int response=0,ring=0;
        foreach(var p in players) {
            if(p.id==localId) {
                response=p.Cue;
                straining=p.condition?.straining==true;
            }
            else if(p.signal==NightWatch.Call) ring|=1<<p.badge;
        }
        if(response!=lastCue && response>=NightWatch.Wait)
            PlayHardware(response==NightWatch.Retreat?10:response,.32f,.16f);
        if((ring&~lastCallers)!=0 && cctv && cctv.enabled)
            PlayHardware(1,-.24f,.2f);
        lastCue=response;
        lastCallers=ring;
    }

    void CabinetContact(int bay) {
        if(!eye || !eye.enabled || StationLayout.Floor(layout.Relays[bay])!=visibleFloor)return;
        var source=switches[bay].position;
        var distance=source-eye.transform.position;
        float strength=RoomLevel(distance,source);
        if(strength>0)PlayHardware(4+bay,.75f*Vector3.Dot(eye.transform.right,distance.normalized),.174f*strength);
    }

    void MixAmbience(int tile,int san,bool monitor,bool servicing,float dt) {
        bool pressed=fieldRig!=null && fieldRig.RadioPressed;
        if(lastPress!=pressed) DuckAmbience();
        lastPress=pressed;
        duckFor=Mathf.Max(0,duckFor-dt);
        float stress=Mathf.InverseLerp(75,12,san);
        float target=shadowNearby?1:stress*.76f;
        pressure=Mathf.Lerp(pressure,target,1-Mathf.Exp(-dt*(target>pressure?2.4f:.46f)));
        int level=StationLayout.Floor(tile);
        bool safe=StationLayout.IsShelter(tile);
        bool duck=cueTime>0 || duckFor>0;
        bool warning=duck || (annunciator && annunciator.isPlaying) || (receiver && receiver.isPlaying) ||
            (encounter && encounter.isPlaying && encounter.volume>.03f);
        contactMix=warning?.18f:Mathf.MoveTowards(contactMix,1,dt*4);
        if(servo && servo.isPlaying) {
            if(monitor)servo.Stop();
            else servo.volume=relayGain*contactMix*(hardwareVoices[1].isPlaying?.18f:1);
        }
        // No remote vitals in the wearer's audio. Yield to threat and signal cues.
        bool active=straining && san>0 && !monitor && !safe;
        if(active && heartbeat.clip) {
            nextBeat-=dt;
            if(nextBeat<=0) {
                nextBeat=Mathf.Lerp(.84f,.465f,stress);
                heartbeat.pitch=Mathf.Lerp(.91f,1.15f,stress);
                heartbeat.Play();
            }
        } else nextBeat=0;
        float pulseGain=active?Mathf.Lerp(.104f,.22f,stress)*contactMix:0;
        if(hardwareVoices[1].isPlaying)pulseGain*=.22f;
        heartbeat.volume=Mathf.MoveTowards(heartbeat.volume,pulseGain,dt*5);
        for(int i=0;i<hardwareVoices.Length;i++) {
            var source=hardwareVoices[i];
            if(!source || !source.isPlaying)continue;
            if(monitor && i==2)source.Stop();
            else source.volume=trims[i]*contactMix*(i>=4 && hardwareVoices[1].isPlaying?.22f:1f);
        }
        float gain=duck?.17f:servicing?.46f:1;
        float room=monitor?.22f:1;
        Fade(0,(safe?.074f:.135f)*room);
        Fade(1,(safe?0:.123f)*pressure*room);
        Fade(2,(level==6?0:safe?.083f:.043f)*room);
        Fade(3,(level==3?.108f:level==2?.027f:0)*room);
        Fade(4,(level==6?.132f:level==5?.049f:.012f)*room);
        Fade(5,monitor?.064f:0);

        void Fade(int index,float value) {
            var audio=beds[index];
            if(!audio) return;
            float speed=duck && audio.volume>value*gain?32f:2.3f;
            audio.volume=Mathf.Lerp(audio.volume,value*gain,1-Mathf.Exp(-dt*speed));
        }
    }
}
}
