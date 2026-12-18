using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    internal static readonly string[] ResidentNames={"Clerk","Spout","Fox","Kappa","Hollow","Veil","Parasol"};
    readonly Transform[] residents=new Transform[StationLayout.Floors];
    readonly Transform[] footprints=new Transform[StationLayout.Floors];
    readonly Vector3[] haunts=new Vector3[StationLayout.Floors];
    readonly Vector3[] sightLines=new Vector3[StationLayout.Floors];
    readonly PlantedPose[] responses=new PlantedPose[StationLayout.Floors];
    // The last two seconds in these FBXs are a Blender preview of a reaction.
    // In play, mix its peak into the live idle when the encounter actually fires.
    sealed class PlantedPose {
        public const float Loop=4;
        readonly Transform[] joints;
        readonly Quaternion[] peak;
        float amount;
        Vector3 facing;
        bool watching;
        public PlantedPose(GameObject figure,AnimationClip clip,SkinnedMeshRenderer skin) {
            joints=skin.bones;
            peak=new Quaternion[joints.Length];
            clip.SampleAnimation(figure,Loop+1);
            for(int j=0;j<joints.Length;j++) peak[j]=joints[j].localRotation;
            clip.SampleAnimation(figure,0);
        }
        public Vector3 Face(Vector3 direction,bool monitor,bool entering) {
            if(entering || watching!=monitor) {
                facing=direction;
                watching=monitor;
                amount=0;
            }
            return facing;
        }
        public void Blend(float target,float dt) {
            amount=Mathf.MoveTowards(amount,target,dt*(target>amount?2.6f:1.65f));
            if(amount<=0) return;
            float t=Mathf.SmoothStep(0,1,amount);
            for(int j=0;j<joints.Length;j++) {
                var joint=joints[j];
                joint.localRotation=Quaternion.Slerp(joint.localRotation,peak[j],t);
            }
        }
    }
    readonly int[][] hauntDistances=new int[StationLayout.Floors][];
    // Keep existing resource keys and GUIDs for replacement meshes.
    internal int Optics {get; private set;}
    internal void AdjustLens(int action) {
        if(action==NightWatch.Flash) Strobe();
        else if(action==NightWatch.Shutter) CloseIris();
        else Optics=action<=0 || action==Optics?0:action;
    }
    readonly Transform[] illusions=new Transform[2];
    readonly Material[] finishes=new Material[StationLayout.Floors];
    readonly AudioClip[] replies=new AudioClip[StationLayout.Floors];
    readonly int[] heard=new int[StationLayout.Floors];
    AudioSource receiver;
    float boost,boostDelay;
    internal bool BoostReady => boostDelay<=0;
    internal void BoostLamp() {
        boost=1;
        boostDelay=NightWatch.ReplyTicks*.2f;
        PlayHardware(0,-.33f,.16f);
    }

    // Short creature replies. The low level leaves room for the roaming shadow.
    void Reply(int i,int stamp,int distance) {
        if(heard[i]==stamp) return;
        heard[i]=stamp;
        if(!receiver) {
            receiver=root.AddComponent<AudioSource>();
            receiver.playOnAwake=false;
            receiver.spatialBlend=0;
        }
        if(!replies[i]) {
            const int rate=22050;
            float[] wave=new float[rate];
            var noise=new System.Random(513+i);
            float hz= new float[]{126,860,395,88,268,153,621}[i];
            int count=2+i%3;
            for(int j=0;j<wave.Length;j++) {
                float t=j/(float)rate;
                float p=Mathf.Repeat(t*count,1);
                float env=Mathf.Sin(Mathf.PI*p)*Mathf.Exp(-4*p);
                float angle=2*Mathf.PI*hz*(t-.13f*t*t);
                wave[j]=env*(Mathf.Sin(angle)+.4f*Mathf.Sin(angle*1.51f)+.61f*((float)noise.NextDouble()-.5f));
            }
            replies[i]=AudioClip.Create("Return "+ResidentNames[i],rate,1,rate,false);
            replies[i].SetData(wave,0);
        }
        receiver.PlayOneShot(replies[i],.33f-.04f*distance);
    }
    StationWatch watch;
    SecurityFeedEffect feed;
    float clockTicks,flashTime,shutterTime;
    readonly AnimationClip[] movements=new AnimationClip[StationLayout.Floors];
    readonly GameObject[] figures=new GameObject[StationLayout.Floors];
    readonly float[] headingOffset=new float[StationLayout.Floors];
    readonly float[] stride=new float[StationLayout.Floors];
    readonly bool[] tracked=new bool[StationLayout.Floors];

    internal void SetWatch(StationWatch state,int coverage=0,StationPlayer[] players=null) {
        // Telegraph the first arrival once, without replaying it on late join.
        if(watch!=null && state!=null && players!=null && (state.signs&~watch.signs)!=0 && previous>=0) {
            int here=StationLayout.Floor(previous);
            if(state.Warning(here) && !watch.Warning(here)) PlayHardware(4,.38f,.23f);
        }
        watch=state;
        int changed=coverage^watchedFloors;
        for(int i=0;i<StationLayout.Floors;i++)
            if((changed&(1<<i))!=0)SetTally(StationLayout.TaskCount+i,(coverage&(1<<i))!=0);
        watchedFloors=coverage;
        tallyReady=true;
        System.Array.Clear(nearbyBands,0,nearbyBands.Length);
        System.Array.Clear(callers,0,callers.Length);
        System.Array.Clear(floorCues,0,floorCues.Length);
        System.Array.Clear(falling,0,falling.Length);
        System.Array.Clear(critical,0,critical.Length);
        if(players!=null) foreach(var member in players) {
            if(member.condition?.lost==true || StationLayout.IsShelter(member.tile)) continue;
            int i=StationLayout.Floor(member.tile);
            if(member.signal==NightWatch.Call) callers[i]|=1<<Mathf.Clamp(member.badge,0,8);
            else if(member.signal>=NightWatch.Wait) floorCues[i]=member.Cue;
            int bit=1<<Mathf.Clamp(member.badge,0,8);
            if(member.condition?.straining==true) {
                falling[i]|=bit;
                if(member.condition.san<35)critical[i]|=bit;
            }
            if(member.condition?.straining==true || (hauntDistances[i]!=null && InReach(member.tile)))
                nearbyBands[i]|=bit;
        }
        // Several movement packets can carry the same tick. Don't rewind the pose
        // at every packet. The authoritative tick still controls danger and visibility.
        if(state!=null && (clockTicks<state.tick || clockTicks>=state.tick+1.5f)) clockTicks=state.tick;
    }

    internal void CloseIris() { shutterTime=.18f; }
    internal void Strobe() { flashTime=.18f; }

    internal static GameObject Resident(int index,Transform parent,Material finish) {
        var prefab=Resources.Load<GameObject>("Folklore/"+ResidentNames[index]);
        if(!prefab) return null;
        var instance=Object.Instantiate(prefab,parent,false);
        // The server clock drives these legacy clips, including the fox echoes.
        // Do not let automatic playback overwrite the pose after sampling.
        var playback=instance.GetComponent<Animation>();
        if(playback) playback.enabled=false;
        foreach(var renderer in instance.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterial=finish;
        return instance;
    }

    void BuildResidents() {
        var skinShader=Resources.Load<Shader>("FolkloreSkin");
        if(!skinShader) return;
        for(int i=0;i<residents.Length;i++) {
            var site=NightWatch.Site(layout,i);
            hauntDistances[i]=layout.DistancesFrom(new[]{site.tile});
            haunts[i]=Tile(site.tile,0);
            sightLines[i]=(Tile(site.camera,0)-haunts[i]).normalized;
            var pivot=new GameObject(ResidentNames[i]+" haunt").transform;
            pivot.SetParent(StoryFor(site.tile),false);
            pivot.SetPositionAndRotation(haunts[i],Quaternion.LookRotation(sightLines[i]));
            finishes[i]=new Material(skinShader);
            if(i==2 || i==3 || i==6) finishes[i].SetFloat("_Portrait",1);
            previewMaterials.Add(finishes[i]);
            figures[i]=Resident(i,pivot,finishes[i]);
            if(!editorOverview && figures[i]) {
                var clips=Resources.LoadAll<AnimationClip>("Folklore/"+ResidentNames[i]);
                movements[i]=System.Array.Find(clips,c=>!c.name.StartsWith("__preview__",System.StringComparison.Ordinal));
                if((i==4 || i==5) && movements[i] && movements[i].length>=5.99f) {
                    var skin=figures[i].GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if(skin) responses[i]=new PlantedPose(figures[i],movements[i],skin);
                }
            }
            if(!editorOverview) footprints[i]=Ground(pivot,i==3?1.45f:.84f,i==3?1.24f:.72f);
            if(i==2 && !editorOverview) {
                var copy=new Material(skinShader);
                copy.SetFloat("_Portrait",1);
                previewMaterials.Add(copy);
                copy.SetFloat("_Echo",1);
                // Optical doubles are not solid casters in the torch depth pass.
                copy.SetOverrideTag("RenderType","Transparent");
                for(int j=0;j<2;j++){
                    var ghost=Resident(2,pivot,copy);
                    if(!ghost) continue;
                    illusions[j]=ghost.transform;
                    ghost.transform.localScale=Vector3.one*.68f;
                    ghost.SetActive(false);
                }
            }
            residents[i]=pivot;
            if(!editorOverview) pivot.gameObject.SetActive(false);
        }
    }

    void UpdateResidents(int player,int channel,bool monitor,bool lamp,bool running,float dt) {
        clockTicks+=dt*5;
        // A tuned floor gets a snapshot every 200 ms. Don't fire early on a delayed packet.
        if(watchedFloors!=0 && watch!=null) clockTicks=Mathf.Min(clockTicks,watch.tick+.999f);
        boost=Mathf.Max(0,boost-dt*1.6f);
        boostDelay=Mathf.Max(0,boostDelay-dt);
        flashTime=Mathf.Max(0,flashTime-dt);
        int lens=channel-3;
        int action=lens<0?0:Optics;
        shutterTime=Mathf.Max(0,shutterTime-dt);
        if(lens==2 && watch?.Appeared(lens)==true && action!=NightWatch.Negative) action=5; // fox echoes
        if(lens==NightWatch.Watcher && watch?.Appeared(lens)==true && action==0) action=6; // unstable tracking
        feed.SetLens(shutterTime>0?NightWatch.Shutter:action,flashTime/.18f);
        cctv.fieldOfView=lens<0?76:Optics==NightWatch.Zoom?29:lens>=4 || lens==NightWatch.Watcher?54:48;
        if(lens<0) {
            cctv.transform.SetPositionAndRotation(mounts[channel],Quaternion.LookRotation(targets[channel]-mounts[channel]));
        } else {
            var focus=haunts[lens]+Vector3.up*(lens==3?.48f:(lens>=4 || lens==NightWatch.Watcher) && Optics==NightWatch.Zoom?1.54f:1.02f);
            var camera=FloorLens(lens);
            cctv.transform.SetPositionAndRotation(camera,Quaternion.LookRotation(focus-camera));
        }
        int tick=(int)clockTicks;
        float time=clockTicks*.2f;
        SetPractical(player,channel,monitor,time);
        for(int i=0;i<residents.Length;i++) {
            var actor=residents[i];
            if(!actor) continue;
            int range=hauntDistances[i][player];
            int beat=NightWatch.Beat(layout.Seed,i,tick);
            bool triggered=NightWatch.Active(i,range,lamp,running,beat);
            int beamEnd=watch?.beams?.Length==7?watch.beams[i]:0;
            int callEnd=watch?.voices?.Length==7?watch.voices[i]:0;
            bool lit=beamEnd>tick,answer=callEnd>tick;
            bool nearby=StationLayout.Floor(player)==i && range>=0 && range<=4;
            if(answer && nearby && !monitor) Reply(i,callEnd,range);
            bool responding=lit || answer;
            bool visible=monitor || (StationLayout.Floor(player)==i && (i==0 || i==3 || i==NightWatch.Watcher || triggered || (nearby && responding)) &&
                (haunts[i]-shown+Vector3.up*1.57f).sqrMagnitude>.86f);
            visible&=watch!=null && watch.Appeared(i);
            if(!monitor && watch!=null && watch.phased && i==0)
                visible&=range>=0 && range<=4 && !StationLayout.IsShelter(player);
            if(visible!=actor.gameObject.activeSelf) actor.gameObject.SetActive(visible);
            if(!visible) {tracked[i]=false;continue;}
            var stance=responses[i];
            var direction=sightLines[i];
            if(!monitor && range>0) direction=Vector3.ProjectOnPlane(shown-haunts[i],Vector3.up).normalized;
            if(direction.sqrMagnitude<.01f) direction=sightLines[i];
            if(stance!=null) direction=stance.Face(direction,monitor,!tracked[i]);
            bool inShot=monitor?i==lens || (lens<0 && StationLayout.Floor(layout.Relays[channel])==i):true;
            bool repeat=i==4 && watch.repeatUntil>tick;
            if(inShot && movements[i]) {
                var clip=movements[i];
                float sample=Mathf.Repeat(time,stance==null?clip.length:PlantedPose.Loop);
                if(NightWatch.Timed(i)) {
                    float actionTicks=NightWatch.Lead+(i==NightWatch.Bride?8:7);
                    sample=clip.length*Mathf.Clamp01((NightWatch.Lead-beat+(clockTicks-tick))/actionTicks);
                }
                clip.SampleAnimation(figures[i],sample);
                if(stance!=null) {
                    bool alarm=watch.Danger(i) || (!monitor && triggered);
                    float target=alarm || (i==4 && (answer || (repeat && lit)))?.94f:
                        lit?(i==5?.62f:.32f):answer?.38f:0;
                    stance.Blend(target,dt);
                }
                if(i==2 && lit && !monitor) foreach(var echo in illusions)
                    if(echo) clip.SampleAnimation(echo.gameObject,sample);
            }
            float pulse=responding?Mathf.Clamp01((Mathf.Max(beamEnd,callEnd)-clockTicks)/3f):0;
            float remaining=beamEnd-clockTicks;
            float elapsed=NightWatch.ReplyTicks-remaining;
            float strength=lit?Mathf.Clamp01(remaining/2f):0;
            finishes[i].SetFloat("_Reply",lit?strength:-pulse);
            finishes[i].SetFloat("_Resonance",!lit?0:i switch {
                0 => beat>0 && beat<=3?1:0,
                3 => remaining<=6 && remaining>=3?1:0,
                4 => repeat?1:0,
                5 => 2,
                NightWatch.Watcher => remaining<=5?3:0,
                _ => 0
            });
            if(i==2) for(int j=0;j<2;j++) {
                var ghost=illusions[j];
                if(!ghost) continue;
                ghost.gameObject.SetActive(lit && !monitor);
                ghost.localPosition=new Vector3((j==0?-1:1)*(.32f+.64f*strength),0,-.21f);
            }
            float ageTicks=tick-clockTicks;
            float windup=beat>0 && beat<=NightWatch.Lead?Mathf.SmoothStep(0,1,1-(beat+ageTicks)/NightWatch.Lead):0;
            float strike=beat<=0?Mathf.Sin(Mathf.PI*Mathf.Clamp01((-beat-ageTicks)/7f)):0;
            float sway=Mathf.Sin(time*1.9f+i);
            float rise=0,lean=0,yaw=0,advance=0;
            switch(i) {
                case 0:
                    rise=.28f*strike;
                    advance=rise*1.26f-.13f*windup;
                    lean=3*windup;
                    break;
                case NightWatch.Bride:
                    bool turned=beat<=0;
                    lean=turned?0:.65f*sway;
                    yaw=turned?0:147-68*windup;
                    advance=turned?.33f:.07f*windup;
                    break;
                case 2: yaw=16*sway; advance=.21f*sway; break;
                case 3:
                    advance=.62f*strike-.23f*windup;
                    yaw=6*sway*(1-windup);
                    break;
                case NightWatch.Watcher:
                    advance=.16f*((tick/3)%5);
                    yaw=((tick/3)%2==0?9:-9);
                    break;
            }
            if(responding) {
                float age=(NightWatch.ReplyTicks+Mathf.Min(0,clockTicks-Mathf.Max(beamEnd,callEnd)))*.2f;
                float snap=Mathf.Sin(Mathf.Clamp01(age*1.8f)*Mathf.PI);
                switch(i) {
                    case 0: lean=answer?2*snap:0; advance+=answer?.44f*snap:0; break;
                    case NightWatch.Bride: yaw=0; lean=-1.5f*pulse; advance=Mathf.Max(advance,.42f*pulse); break;
                    case 2: yaw=answer?24*Mathf.Sin(age*9)*pulse:0; advance+=.35f*pulse; break;
                    case 3:
                        if(answer) advance=Mathf.Max(advance,.86f*snap);
                        if(lit) {
                            float lunge=Mathf.Sin(Mathf.PI*Mathf.Clamp01((elapsed-3)/5));
                            advance=Mathf.Max(advance,.91f*lunge);
                            rise+=.12f*lunge;
                        }
                        break;
                    case NightWatch.Watcher: advance+=lit && remaining<=5?.45f*strength:.18f*snap; yaw=0; break;
                }
            }
            // Ease the rigid turn instead of snapping the whole mesh between key poses.
            if(!tracked[i]) {
                headingOffset[i]=yaw;
                stride[i]=advance;
                tracked[i]=true;
            } else {
                headingOffset[i]=Mathf.MoveTowardsAngle(headingOffset[i],yaw,dt*(i==NightWatch.Bride?490:215));
                stride[i]=Mathf.MoveTowards(stride[i],advance,dt*(i==3?4.8f:3.4f));
            }
            advance=stride[i];
            yaw=headingOffset[i];
            actor.SetPositionAndRotation(haunts[i]+Vector3.up*rise+direction*advance,
                Quaternion.LookRotation(direction)*Quaternion.Euler(0,yaw,lean));
            if(footprints[i]) {
                footprints[i].SetPositionAndRotation(haunts[i]+Vector3.up*(i==6?.049f:.026f)+direction*advance,
                    Quaternion.LookRotation(direction)*Quaternion.Euler(0,yaw,0));
            }
        }
    }
}
}
