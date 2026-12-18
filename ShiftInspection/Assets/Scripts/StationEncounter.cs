using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    readonly AudioClip[] encounters=new AudioClip[StationLayout.Floors];
    readonly float[] nextEncounter=new float[StationLayout.Floors];
    AudioSource encounter;
    int sounding=-1,lastEvent=-1;
    float eventTime;
    int watchedFloors;
    readonly int[] nearbyBands=new int[StationLayout.Floors];
    readonly int[] falling=new int[StationLayout.Floors],critical=new int[StationLayout.Floors];
    internal int Falling(int floor)=>falling[floor];
    internal int Critical(int floor)=>critical[floor];
    readonly int[] callers=new int[StationLayout.Floors], floorCues=new int[StationLayout.Floors];
    internal int Calls(int floor)=>callers[floor];
    internal int ActiveCue(int floor)=>floorCues[floor];
    readonly int[] lastChime=new int[StationLayout.Floors];
    AudioSource annunciator;
    AudioClip chime;

    internal bool CrewNear(int i) => nearbyBands[i]!=0;
    internal int NearbyBands(int i) => nearbyBands[i];

    // Use only indications already visible at the desk. No actor coordinates,
    // hidden threats or future beats are exposed by the shortcut.
    internal int SuggestedChannel(int current) {
        if(watch==null)return -1;
        int best=-1,channel=-1;
        for(int floor=0;floor<StationLayout.Floors;floor++) {
            bool called=Calls(floor)!=0;
            if(!CrewNear(floor) && !called)continue;
            int stage=Countdown(floor);
            int urgency=critical[floor]!=0?8:falling[floor]!=0?7:FloorAlert(floor)?6:called?5:stage==4?4:stage==0?0:4-stage;
            int score=urgency*4+(Watching(floor)?0:2)+(current==floor+3?1:0);
            if(score<=best)continue;
            channel=floor+3;
            best=score;
        }
        return channel;
    }
    internal bool Watching(int i) => (watchedFloors & (1<<i))!=0;
    internal bool FloorAlert(int i) => watch!=null && watch.Danger(i);
    internal bool InReach(int tile) {
        if(StationLayout.IsShelter(tile) || watch?.Hunting(StationLayout.Floor(tile))!=true) return false;
        int floor=StationLayout.Floor(tile);
        int distance=hauntDistances[floor][tile];
        return distance>=0 && distance<=(floor==NightWatch.Watcher?4:3);
    }

    // The three lamps count down. A single continuous bar denotes the active window.
    internal int Countdown(int i) {
        if(watch==null || !watch.Hunting(i)) return 0;
        int beat=NightWatch.Beat(layout.Seed,i,(int)clockTicks);
        return beat<=0?4:beat<=NightWatch.Lead?(beat+1)/2:0;
    }

    void SignalWatch(int player) {
        int i=StationLayout.Floor(player);
        if(!Watching(i) || !NightWatch.Timed(i) || !InReach(player)) return;
        int tick=(int)clockTicks, beat=NightWatch.Beat(layout.Seed,i,tick);
        if(beat<2 || beat>NightWatch.Lead || tick+beat<=lastChime[i]) return;
        lastChime[i]=tick+beat;
        if(cueTime>0 || duckFor>0 || (receiver && receiver.isPlaying)) return;
        annunciator.Play();
    }

    static AudioClip MakeChime() {
        // Two damped switch contacts, shorter and quieter than the seven encounters.
        const int rate=24000;
        float[] samples=new float[6720];
        for(int n=0;n<samples.Length;n++) {
            bool second=n>=3000;
            float t=(second?n-3000:n)/(float)rate;
            float angle=2*Mathf.PI*t*(second?1050:790);
            float env=Mathf.Min(t*850,1)*Mathf.Exp(-t*49);
            samples[n]=env*(.7f*Mathf.Sin(angle)+.18f*Mathf.Sin(angle*2.67f));
        }
        var clip=AudioClip.Create("Watch relay",samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    void PrepareEncounters() {
        annunciator=root.AddComponent<AudioSource>();
        annunciator.playOnAwake=false;
        annunciator.spatialBlend=0;
        annunciator.priority=155;
        annunciator.volume=.19f;
        annunciator.clip=chime=MakeChime();
        encounter=root.AddComponent<AudioSource>();
        encounter.spatialBlend=0;
        encounter.loop=false;
        encounter.playOnAwake=false;
        encounter.volume=0;
        encounter.priority=115;
        for(int i=0;i<encounters.Length;i++)
            encounters[i]=Resources.Load<AudioClip>("NightAudio/Encounter"+(i+1));
    }

    void UpdateEncounter(int player,bool lamp,bool running,bool monitor,float dt) {
        if(!encounter || watch==null) return;
        eventTime+=dt;
        int i=StationLayout.Floor(player);
        int distance=hauntDistances[i][player];
        int tick=(int)clockTicks;
        bool nearby=watch.Hunting(i) && distance>=0 && distance<=4 && !monitor && !StationLayout.IsShelter(player);
        bool speaks=watch.voices?.Length==7 && watch.voices[i]>tick;
        int beam=watch.beams?.Length==7?watch.beams[i]-tick:0;
        bool eventHere=nearby && (NightWatch.Active(i,distance,lamp,running,NightWatch.Beat(layout.Seed,i,tick)) ||
            NightWatch.Provoked(i,distance,beam,speaks,watch.repeatUntil>tick));
        // Edge triggered. Switching views or sending repeated packets cannot stack a sound.
        if(eventHere && lastEvent!=i && eventTime>=nextEncounter[i] && encounters[i]) {
            nextEncounter[i]=eventTime+3.65f;
            sounding=i;
            encounter.clip=encounters[i];
            encounter.Play();
        }
        lastEvent=eventHere?i:-1;
        if(sounding<0) return;
        float gain=nearby && sounding==i?Mathf.Lerp(.37f,.16f,distance/4f):0;
        if(cueTime>0 || duckFor>0) gain*=.18f;
        if(receiver && receiver.isPlaying) gain*=.34f;
        var direction=haunts[sounding]-shown;
        direction.y=0;
        encounter.panStereo=.69f*Vector3.Dot(eye.transform.right,direction.normalized);
        encounter.volume=Mathf.Lerp(encounter.volume,gain,1-Mathf.Exp(-dt*24f));
        if(eventTime<nextEncounter[sounding]-2.55f && nearby && sounding==i) pressure=Mathf.Max(pressure,.26f);
    }
}
}
