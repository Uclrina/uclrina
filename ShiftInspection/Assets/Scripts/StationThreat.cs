using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    StationShadow shadowState;
    Vector3 shadowPosition;
    AudioSource shadowSpeaker;
    AudioClip shadowRasp,shadowStairs;
    AudioLowPassFilter shadowFilter;
    int lastCueTile=-1,lastCueDistance=-1;
    float cueTime,cueCooldown;
    bool shadowNearby;

    internal void SetShadow(StationShadow state) {
        if(state==null) return;
        int oldTile=shadowState?.tile??-1;
        shadowState=state;
        bool visible=state.tile>=0;
        if(shadow.gameObject.activeSelf!=visible) shadow.gameObject.SetActive(visible);
        if(!visible) {
            QuietShadow();
            return;
        }
        if(oldTile<0 || (oldTile!=state.tile && oldTile!=state.fromTile)) {
            shadowPosition=Tile(state.fromTile>=0?state.fromTile:state.tile,0f);
            shadow.SetPositionAndRotation(shadowPosition,Quaternion.Euler(0,state.heading*90f,0));
        }
    }

    float UpdateShadow(int player,float dt,bool viewSecurity) {
        cueTime=Mathf.Max(0f,cueTime-dt);
        cueCooldown=Mathf.Max(0f,cueCooldown-dt);
        if(shadowState!=null && shadowState.tile>=0) {
            int stair=StairOrigin(shadowState.fromTile,shadowState.tile);
            float distanceToTravel=stair>=0?StationLayout.StairDistance:Cell;
            shadowPosition=FollowTile(shadowPosition,stair,shadowState.tile,0f,dt*distanceToTravel/shadowState.travelSeconds);
            var rotation=Quaternion.RotateTowards(shadow.rotation,Quaternion.Euler(0,shadowState.heading*90f,0),dt*210f);
            shadow.SetPositionAndRotation(shadowPosition,rotation);
            // Motion is interpolated for CCTV. Exposure uses the acknowledged
            // player cell and both occupied patrol cells, even on stair flights.
            var hit=layout.ShadowReach(player,shadowState.tile,shadowState.fromTile);
            if(viewSecurity || StationLayout.IsShelter(player) || hit.distance<0) QuietShadow();
            else PointRasp(player,hit.distance,hit.via,hit.target,dt);
        }
        if(viewSecurity) return 0f;
        float envelope=cueTime/1.05f;
        return envelope*(.77f+.23f*Mathf.Cos(cueTime*22f));
    }

    void QuietShadow() {
        if(shadowNearby && shadowSpeaker)shadowSpeaker.Stop();
        shadowNearby=false;
        lastCueTile=lastCueDistance=-1;
        cueTime=0;
    }

    void PointRasp(int player,int distance,int via,int target,float dt) {
        bool stairs=StationLayout.Floor(player)!=StationLayout.Floor(target);
        bool turn=distance==2 && via!=target &&
            StationLayout.X(player)!=StationLayout.X(target) && StationLayout.Y(player)!=StationLayout.Y(target);
        // A two-step route around a corner sounds from the doorway. Across
        // an open square both paths are valid and via is the diagonal itself.
        var direction=Tile(via,0)-Tile(player,0);
        direction.y=0;
        direction.Normalize();
        float pan=.83f*Vector3.Dot(eye.transform.right,direction);
        float rear=Mathf.Clamp01(-Vector3.Dot(Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized,direction));
        float cutoff=Mathf.Lerp(turn?2250:9400,turn?1050:1690,rear);
        float gain=(distance<2?.71f:.41f)*(turn?.84f:1);
        bool play=cueCooldown<=0 && (lastCueTile!=target || lastCueDistance>distance);
        shadowNearby=true;
        if(!play && cueTime<=0)return;
        float slew=play?1:1-Mathf.Exp(-dt*30);
        shadowSpeaker.panStereo=Mathf.Lerp(shadowSpeaker.panStereo,pan,slew);
        shadowSpeaker.volume=Mathf.Lerp(shadowSpeaker.volume,gain,slew);
        shadowFilter.cutoffFrequency=Mathf.Lerp(shadowFilter.cutoffFrequency,cutoff,slew);
        if(!play)return;
        lastCueTile=target;
        lastCueDistance=distance;
        cueTime=1.05f;
        cueCooldown=1.65f;
        shadowSpeaker.clip=stairs?shadowStairs:shadowRasp;
        shadowSpeaker.Play();
    }

    void PrepareShadowAudio() {
        const int sampleRate=22050;
        var samples=new float[sampleRate];
        var random=new System.Random(715229);
        float lowNoise=0f,rough=0f;
        for(int i=0;i<samples.Length;i++) {
            float time=i/(float)sampleRate;
            float noise=(float)(random.NextDouble()*2-1);
            lowNoise=Mathf.Lerp(lowNoise,noise,.024f);
            rough=Mathf.Lerp(rough,noise,.16f);
            float rasp=(rough-lowNoise)*.65f;
            float thump=Mathf.Sin(2*Mathf.PI*(63f*time-15f*time*time))*.34f;
            float scrape=Mathf.Sin(2*Mathf.PI*(136f*time+45f*time*time))*.10f;
            float envelope=Mathf.Min(1f,time*35f)*Mathf.Pow(1f-time,1.7f);
            samples[i]=envelope*(rasp+thump+scrape);
        }
        shadowRasp=AudioClip.Create("Corridor scrape",samples.Length,1,sampleRate,false);
        shadowRasp.SetData(samples,0);
        // Short reflections and the ring of the steel rail belong only to
        // a connected flight. Keep the initial rasp common to both sounds.
        for(int i=samples.Length-1;i>=0;i--) {
            float t=i/(float)sampleRate;
            float ring=Mathf.Max(0,t-.105f);
            float metal=Mathf.Min(1,ring*340)*Mathf.Exp(-ring*6.4f)*
                (.13f*Mathf.Sin(ring*2*Mathf.PI*729)+.078f*Mathf.Sin(ring*2*Mathf.PI*1284));
            float reflected=(i>=2558?samples[i-2558]*.34f:0)+(i>=5226?samples[i-5226]*.24f:0);
            samples[i]=(.85f*samples[i]+metal+reflected)*Mathf.Clamp01((1-t)*20);
        }
        shadowStairs=AudioClip.Create("Stairwell scrape",samples.Length,1,sampleRate,false);
        shadowStairs.SetData(samples,0);
        var source=new GameObject("Patrol acoustics");
        source.transform.SetParent(root.transform,false);
        shadowSpeaker=source.AddComponent<AudioSource>();
        shadowFilter=source.AddComponent<AudioLowPassFilter>();
        shadowFilter.lowpassResonanceQ=1;
        shadowSpeaker.playOnAwake=false;
        shadowSpeaker.priority=96;
        shadowSpeaker.spatialBlend=0f;
    }
}
}
