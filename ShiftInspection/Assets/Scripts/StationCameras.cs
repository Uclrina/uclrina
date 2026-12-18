using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    // A floor tally mirrors the room's aggregate feed, a bay tally the
    // instrument bridge. Neither knows whether an entity is present.
    const int LensCount=StationLayout.TaskCount+StationLayout.Floors;
    readonly Renderer[] pilots=new Renderer[LensCount],tallies=new Renderer[LensCount];
    readonly GameObject[] reflectedLight=new GameObject[StationLayout.Floors];
    Material amberPilot,liveGlass,idleGlass;
    bool tallyReady;
    AudioSource servo;
    AudioClip takeFeed,dropFeed;
    float relayGain,quietUntil;

    Vector3 FloorLens(int i)=>haunts[i]+sightLines[i]*3.24f+Vector3.up*2.27f;

    void InstallCameras() {
        var model=Resources.Load<GameObject>("Folklore/CeilingEye");
        if(!model)return;
        var shell=new Material(Resources.Load<Shader>("FolkloreSkin"));
        previewMaterials.Add(shell);
        amberPilot=PreviewMaterial("Camera pilot",new Color32(231,136,46,255),1.02f);
        liveGlass=PreviewMaterial("Camera live strip",new Color32(54,244,232,255),1.62f);
        idleGlass=PreviewMaterial("Camera smoked strip",new Color32(23,36,38,255));
        Material pool=null;
        if(!editorOverview && groundShader) {
            pool=new Material(groundShader){name="Tally light on floor",color=new Color(.011f,.088f,.085f,0)};
            previewMaterials.Add(pool);
        }
        for(int n=0;n<LensCount;n++) {
            int i=n-StationLayout.TaskCount;
            int level=i<0?StationLayout.Floor(layout.Relays[n]):i;
            var parent=stories[level];
            var pos=i<0?mounts[n]:FloorLens(i);
            var aim=i<0?targets[n]:haunts[i]+Vector3.up*(i==3?.48f:1.02f);
            var orientation=Quaternion.LookRotation(aim-pos);
            var item=Object.Instantiate(model,parent,false);
            item.name="CCTV "+n;
            item.transform.SetLocalPositionAndRotation(pos,orientation);
            foreach(var part in item.GetComponentsInChildren<Renderer>()) {
                if(part.name=="Pilot") (pilots[n]=part).sharedMaterial=amberPilot;
                else if(part.name=="Tally") (tallies[n]=part).sharedMaterial=idleGlass;
                else part.sharedMaterial=shell;
            }
            if(i>=0 && pool) {
                // Keep the reflection on the camera's own tile. Z-testing
                // hides it behind doors, actors and the edges of the stairs.
                var light=Ground(parent,1.04f,1.26f,pool);
                light.name="Receiver reflection";
                light.localPosition=pos-Vector3.up*2.242f-sightLines[i]*.17f;
                light.localRotation=Quaternion.LookRotation(sightLines[i]);
                reflectedLight[i]=light.gameObject;
                light.gameObject.SetActive(false);
            }
            // The pivot is behind the front glass. Leave the optical origin
            // clear even when the operator changes focus or zooms in.
            var joint=pos+orientation*new Vector3(0,.156f,-.244f);
            float top=level==6?2.61f:2.83f;
            float rise=top+level*StationLayout.FloorHeight-joint.y;
            var cap=joint+Vector3.up*rise;
            Cube("CCTV swivel",joint+Vector3.up*(rise*.5f),new Vector3(.052f,rise,.052f),metal,parent);
            Cube("CCTV base",cap-Vector3.up*.035f,new Vector3(.144f,.074f,.119f),rail,parent);
            if(level!=6)continue;
            if(i<0) {
                // The relay cabinet already carries a cantilever on the roof.
                var end=mounts[n]+Vector3.up*.41f;
                Arm(cap,end,parent);
            } else {
                var end=cap+Vector3.Cross(Vector3.up,sightLines[i])*1.46f;
                Arm(cap,end,parent);
                Cube("Terrace service mast",end-Vector3.up*(top*.5f),new Vector3(.071f,top,.071f),metal,parent);
                Cube("Mast footing",end-Vector3.up*(top-.09f),new Vector3(.28f,.18f,.28f),rail,parent);
            }
        }
        if(editorOverview)return;
        servo=root.AddComponent<AudioSource>();
        servo.playOnAwake=false;
        servo.spatialBlend=0;
        servo.priority=190;
        takeFeed=Motor(true);
        dropFeed=Motor(false);
    }

    void Arm(Vector3 from,Vector3 to,Transform parent) {
        Cube("CCTV outrigger",(from+to)*.5f,new Vector3(.068f,.069f,(to-from).magnitude+.06f),metal,parent)
            .transform.localRotation=Quaternion.LookRotation(to-from);
    }

    void SetTally(int channel,bool live) {
        if(!pilots[channel] || !tallies[channel])return;
        pilots[channel].sharedMaterial=live?liveGlass:amberPilot;
        tallies[channel].sharedMaterial=live?liveGlass:idleGlass;
        int story=channel-StationLayout.TaskCount;
        if(story>=0 && reflectedLight[story])reflectedLight[story].SetActive(live);
        if(!tallyReady || !servo || !eye || !eye.enabled || Time.unscaledTime<quietUntil)return;
        var at=pilots[channel].bounds.center;
        var delta=at-eye.transform.position;
        if(Mathf.Abs(delta.y)>1.6f)return;
        float level=RoomLevel(delta,at);
        if(level<.095f)return;
        quietUntil=Time.unscaledTime+.28f;
        relayGain=.23f*level;
        servo.clip=live?takeFeed:dropFeed;
        servo.volume=contactMix*relayGain;
        servo.panStereo=.85f*Vector3.Dot(eye.transform.right,delta.normalized);
        servo.Play();
    }

    static AudioClip Motor(bool opening) {
        const int rate=24000;
        float duration=opening?.319f:.19f;
        float[] pcm=new float[(int)((duration+.11f)*rate)];
        var rng=new System.Random(317493);
        float phase=0,brush=0;
        for(int k=0;k<pcm.Length;k++) {
            float t=k/(float)rate;
            float x=Mathf.Clamp01(t/duration);
            float travel=Mathf.Sin(Mathf.PI*x);
            float noise=(float)rng.NextDouble()*2-1;
            brush+=.36f*(noise-brush);
            float tooth=Mathf.Lerp(182,399,opening?x:1-x)+76*travel;
            phase+=tooth*(2*Mathf.PI/rate);
            float click=Mathf.Exp(-t*130f)*.69f;
            if(t>=duration)click+=Mathf.Exp(-(t-duration)*91f);
            float whirr=.135f*Mathf.Sin(phase)+.052f*Mathf.Sin(3.03f*phase)+.103f*brush;
            pcm[k]=travel*whirr+click*(.46f*brush+.32f*Mathf.Sin(t*2583f));
        }
        var clip=AudioClip.Create(opening?"Iris engages":"Iris returns",pcm.Length,1,rate,false);
        clip.SetData(pcm,0);
        return clip;
    }
}
}
