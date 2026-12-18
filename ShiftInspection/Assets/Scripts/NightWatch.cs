using System;

namespace ShiftInspection {
// Local optics for camera controls. Floor indices are zero based.
internal static class NightWatch {
    internal const int Watcher=1, Bride=6;
    internal const int Flash=1, Zoom=2, Shutter=3, Negative=4;
    internal const int Lead=6;
    internal static bool Timed(int floor) => floor==0 || floor==3 || floor==Bride;
    // Ticks until the next onset, or zero / negative elapsed ticks inside it.
    // Each nominal cycle has one onset. Look across both seams for spillover.
    internal static int Beat(int seed,int floor,int tick) {
        if(!Timed(floor)) return int.MaxValue;
        int period=floor==3?25:20, centre=floor==0?5:floor==3?18:12;
        int spread=floor==3?4:3, duration=floor==Bride?8:7;
        int cycle=tick/period, phase=tick%period;
        for(int k=-1;k<=1;k++) {
            uint h=unchecked((uint)seed ^ ((uint)(cycle+k)*0x9e3779b9u) ^ ((uint)(floor+1)*0x85ebca6bu));
            h=unchecked((h^(h>>16))*0x7feb352du);
            h=unchecked((h^(h>>15))*0x846ca68bu);
            int offset=(int)((h^(h>>16))%(uint)(2*spread+1))-spread;
            int until=k*period+centre+offset-phase;
            if(until > -duration) return until;
        }
        throw new InvalidOperationException("Missing encounter cycle");
    }

    internal static bool Active(int i,int distance,bool lamp,bool running,int beat) {
        if(distance<0) return false;
        return i switch {
            0 => distance<=2 && beat<=0,
            Bride => distance<=2 && lamp && beat<=0,
            2 => false, // The fox listens for speech, never equipment state.
            3 => distance<=1 || (distance==2 && beat<=0),
            4 => distance<=3 && running,
            5 => distance<=2 && !lamp,
            Watcher => distance<=3,
            _ => false
        };
    }

    internal const int ReplyTicks=10;
    internal const int CautionTicks=40;
    // Silent field calls last five seconds. A desk cue replaces the call
    // for three seconds and never feeds into threat or movement.
    internal const int Call=1,Wait=2,Proceed=3,Retreat=4,CallTicks=25,CueTicks=15;
    internal static int HearingRange(int level) => level switch { 1=>1,2=>2,3=>4,_=>-1 };
    internal static bool Provoked(int floor,int distance,int beamLeft,bool speech,bool repeated) {
        if(distance<0) return false;
        bool lit=beamLeft>0;
        return floor switch {
            0 => speech && distance<=2,
            Bride => lit && distance<=2,
            2 => speech && distance<=3,
            3 => (speech || (lit && beamLeft<=6 && beamLeft>=3)) && distance<=2,
            4 => (speech || (lit && repeated)) && distance<=3,
            Watcher => lit && beamLeft<=5 && distance<=4,
            _ => false
        };
    }

    // Pick an interior sight line without consuming the floor generator's random stream.
    internal static (int tile,int camera) Site(StationLayout layout,int floor) {
        int first=floor*StationLayout.FloorArea;
        int start=(int)((uint)layout.Seed%StationLayout.FloorArea);
        int target=Array.Find(layout.Relays,id=>StationLayout.Floor(id)==floor);
        int best=int.MinValue;
        (int tile,int camera) result=(-1,-1);
        for(int i=0;i<StationLayout.FloorArea;i++) {
            int tile=first+(start+i)%StationLayout.FloorArea;
            if(!layout.Open(tile) || StationLayout.IsShelter(tile) || tile==target ||
                StationLayout.StairDestination(tile)>=0 || (floor==0 && StationLayout.Y(tile)<3)) continue;
            int score=target>0?-Math.Abs(StationLayout.X(tile)-StationLayout.X(target))-
                Math.Abs(StationLayout.Y(tile)-StationLayout.Y(target)):0;
            foreach(int next in layout.Neighbors(tile)) {
                if(next==target || StationLayout.Floor(next)!=floor || StationLayout.IsShelter(next)) continue;
                int value=score+(StationLayout.StairDestination(next)<0?2:0);
                if(value<=best) continue;
                best=value;
                result=(tile,next);
            }
        }
        if(result.tile<0) throw new InvalidOperationException("Missing floor sight line");
        return result;
    }
}
}
