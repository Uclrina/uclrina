using ShiftInspection;
using static ShiftInspection.NightWatch;

namespace LastShift.Server;
internal sealed class FloorWatch {
    readonly int[][] range=new int[StationLayout.Floors][];
    readonly Dictionary<Player,int> viewers=new();
    readonly StationLayout plan;
    readonly int[] sites=new int[StationLayout.Floors], beams=new int[StationLayout.Floors], voices=new int[StationLayout.Floors];
    int repeatUntil;
    int tick;
    // Per-round floor clocks. An unmanned camera cannot summon a resident.
    readonly int[] reveal=new int[StationLayout.Floors];
    int signs, awake, hostile;
    bool Hunting(int i)=>(hostile & (1<<i))!=0;
    internal void Enter(int tile) {
        int i=StationLayout.Floor(tile);
        if(StationLayout.IsShelter(tile) || reveal[i]!=0) return;
        int delay=31+(int)(unchecked((uint)plan.Seed*2654435761u+(uint)i*7919u)%20);
        reveal[i]=Math.Max(75,tick+delay);
    }

    internal FloorWatch(StationLayout layout) {
        plan=layout;
        for(int i=0;i<range.Length;i++) {
            sites[i]=Site(layout,i).tile;
            range[i]=layout.DistancesFrom(new[]{sites[i]});
        }
    }

    internal int Tick => tick;
    internal int Coverage {
        get {
            int mask=0;
            foreach(var floor in viewers.Values) mask|=1<<floor;
            return mask;
        }
    }
    internal int Observation(Player player,int channel) {
        if(player.Tile!=StationLayout.SecurityConsole || channel<0 || channel>=StationLayout.TaskCount+StationLayout.Floors)
            return -1;
        if(channel<StationLayout.TaskCount)
            return viewers.ContainsKey(player)?-1:plan.Relays[channel];
        int floor=channel-StationLayout.TaskCount;
        return viewers.TryGetValue(player,out int current) && current==floor?sites[floor]:-1;
    }

    internal bool Hear(Player p,int level) {
        int i=StationLayout.Floor(p.Tile),distance=range[i][p.Tile],reach=HearingRange(level);
        if(!Hunting(i) || viewers.ContainsKey(p) || StationLayout.IsShelter(p.Tile) || distance<0 || distance>reach) return false;
        if(tick<p.VoiceUntil && reach<=p.VoiceRange) return false;
        p.VoiceRange=reach;
        p.VoiceFloor=i;
        voices[i]=p.VoiceUntil=tick+ReplyTicks;
        return true;
    }

    internal bool Probe(Player p) {
        int tile=p.Tile,i=StationLayout.Floor(tile),distance=range[i][tile];
        if(!Hunting(i) || viewers.ContainsKey(p) || StationLayout.IsShelter(tile) || distance<=0 || distance>4 ||
            !p.Lamp || tick<p.BeamUntil) return false;
        int stride=p.Heading switch { 0=>-StationLayout.W,1=>1,2=>StationLayout.W,_=>-1 };
        for(int k=0;k<distance;k++){
            if(!plan.CanStep(tile,tile+stride)) return false;
            tile+=stride;
        }
        if(tile!=sites[i]) return false;
        p.RepeatedBeam=i==4 && p.BeamFloor==i && p.BeamUntil>0 && tick-p.BeamUntil<=15;
        p.BeamFloor=i;
        beams[i]=p.BeamUntil=tick+ReplyTicks;
        if(p.RepeatedBeam) repeatUntil=p.BeamUntil;
        return true;
    }

    internal object Snapshot(IEnumerable<Player> players) {
        int alerts=0;
        foreach(var p in players)
            if(Threat(p)>=0) alerts|=1<<StationLayout.Floor(p.Tile);
        return new { tick,alerts,beams,voices,repeatUntil,phased=true,signs,awake,hostile };
    }

    internal void Leave(Player player) => viewers.Remove(player);

    internal bool Input(Player player,int index,int action) {
        if(player.Tile!=StationLayout.SecurityConsole || index<0 || index>=range.Length) return false;
        if(action==-1) return viewers.Remove(player);
        if(action!=0) return false;
        viewers[player]=index;
        return true;
    }

    internal bool Advance() {
        tick++;
        bool changed=false;
        for(int i=0;i<reveal.Length;i++) {
            if(reveal[i]==0) continue;
            int bit=1<<i;
            if(tick==reveal[i]-15) { signs|=bit; changed=true; }
            if(tick==reveal[i]) { awake|=bit; changed=true; }
            if(tick==reveal[i]+10) { hostile|=bit; changed=true; }
        }
        if(changed) return true;
        for(int i=0;i<sites.Length;i++)
            if(beams[i]>=tick || voices[i]>=tick) return true;
        return viewers.Count>0;
    }

    // Observation is read-only. Lens controls never enter this calculation.
    internal int Threat(Player player) {
        int i=StationLayout.Floor(player.Tile);
        int distance=range[i][player.Tile];
        if(!Hunting(i) || distance<0 || StationLayout.IsShelter(player.Tile)) return -1;
        int left=player.BeamFloor==i?player.BeamUntil-tick:0;
        bool heard=player.VoiceFloor==i && tick<player.VoiceUntil && distance<=player.VoiceRange;
        if(Provoked(i,distance,left,heard,player.RepeatedBeam)) return 2;
        return Active(i,distance,player.Lamp,player.Condition.Running,Beat(plan.Seed,i,tick))?2:-1;
    }
}
