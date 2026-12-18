using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    // Two voices per listener group allow the sole and room tail to decay.
    // Walking is derived from rendered poses, never sent as voice or gameplay input.
    readonly AudioClip[] soles=new AudioClip[15];
    readonly AudioSource[] steps=new AudioSource[4];
    readonly float[] bootGain=new float[4];
    int localStep,crewStep;
    float crewWait,stepMix=1;

    void PrepareFootsteps() {
        var types=new[]{"Tile","Boards","Water","Felt","Concrete"};
        for(int i=0;i<soles.Length;i++)
            soles[i]=Resources.Load<AudioClip>("NightAudio/Boot"+types[i/3]+i%3);
        for(int i=0;i<steps.Length;i++) {
            var voice=root.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=0;
            voice.priority=190;
            voice.volume=0;
            steps[i]=voice;
        }
    }

    void MixFootsteps(int tile,bool stairs,bool running,bool monitor,bool servicing,float dt) {
        if(!steps[0]) return;
        crewWait=Mathf.Max(0,crewWait-dt);
        bool threat=cueTime>0 || duckFor>0 || (receiver && receiver.isPlaying) ||
            (annunciator && annunciator.isPlaying) || (encounter && encounter.isPlaying && encounter.volume>.03f);
        float target=monitor?0:threat?.19f:servicing?.38f:1f;
        stepMix=Mathf.Lerp(stepMix,target,1-Mathf.Exp(-dt*(target<stepMix?42:7)));
        for(int i=0;i<steps.Length;i++) {
            if(bootGain[i]<=0) continue;
            if(monitor) {
                steps[i].Stop();
                bootGain[i]=0;
            } else if(!steps[i].isPlaying) bootGain[i]=0;
            steps[i].volume=bootGain[i]*stepMix;
        }
        if(!monitor && fieldRig!=null && fieldRig.BootContact!=0)
            PlayBoot(fieldRig.BootContact,tile,stairs,running,false,fieldRig.BootContact*.09f,1);
    }

    float StepDistance(Vector3 separation,Vector3 position) {
        return crewWait>0?0:RoomLevel(separation,position);
    }

    float RoomLevel(Vector3 separation,Vector3 position) {
        if(separation.sqrMagnitude>144f) return 0;
        float distance=separation.magnitude;
        float level=(1-Mathf.SmoothStep(0,1,distance/12f))/(1+.035f*distance*distance);
        // Use the same plan as the actors. No colliders are needed on combined walls.
        for(float offset=.35f;offset<distance;offset+=.55f) {
            var p=position-separation*(offset/distance);
            int x=Mathf.RoundToInt(p.x/Cell),y=Mathf.RoundToInt(-p.z/Cell);
            if(!layout.Open(x,y,visibleFloor) && !StationLayout.IsShaft(x,y))return level*.21f;
        }
        return level;
    }

    void PlayBoot(int foot,int tile,bool stairs,bool running,bool remote,float pan,float strength) {
        if(!steps[0]) return;
        int surface=stairs?4:StationLayout.Floor(tile) switch {
            0 or 1=>0,2 or 5=>1,3=>2,4=>3,_=>4
        };
        int count=remote?crewStep++:localStep++;
        int index=(remote?2:0)+(count&1);
        var voice=steps[index];
        var sole=soles[surface*3+(count+(remote?1:0))%3];
        if(!sole) return;
        if(remote) crewWait=.163f;
        voice.clip=sole;
        voice.pitch=(running?1.046f:.976f)+foot*.014f+((count*7)%5)*.009f;
        voice.panStereo=pan;
        bootGain[index]=(remote?.123f:.152f)*(running?1.18f:1)*strength;
        voice.volume=bootGain[index]*stepMix;
        voice.Play();
    }
}
}
