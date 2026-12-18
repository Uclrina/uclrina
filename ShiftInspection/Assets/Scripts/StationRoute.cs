using System;
using static ShiftInspection.StationLayout;

namespace ShiftInspection {
// Only floor geometry and explicit team signals are inputs. Never query hidden actors.
internal sealed class StationRoute {
    readonly int[] queue=new int[TileCount],parent=new int[TileCount],depth=new int[TileCount];
    readonly int[] path=new int[TileCount];
    int origin=-1,excluded=-1;
    internal bool HoldShort { get; private set; }
    StationLayout plan;
    internal int Count { get; private set; }
    internal bool Rescue { get; private set; }
    internal int Target { get; private set; }
    internal int Choice { get; private set; }=-1;
    internal bool Personal { get; private set; }
    // Only confirmed footsteps. A reply freezes these at the instant of receipt,
    // so walking the first edge backwards cannot turn the next arrow around.
    readonly int[] recent=new int[4],returnPath=new int[4];
    int length,remaining;
    bool responding;
    internal bool Backtracking { get; private set; }
    internal void Reset() {
        length=remaining=0;
        responding=Backtracking=false;
        Choice=-1;
        plan=null;
    }
    internal void Footstep(StationLayout layout,int tile,bool retreat) {
        if(!layout.Open(tile)) {
            length=remaining=0;
            responding=false;
            return;
        }
        if(length==0 || recent[length-1]!=tile) {
            if(length>0 && !layout.CanStep(recent[length-1],tile))length=0;
            if(length>=2 && recent[length-2]==tile)length--;
            else {
                if(length==recent.Length)Array.Copy(recent,1,recent,0,--length);
                recent[length++]=tile;
            }
            if(remaining>=2 && tile==returnPath[remaining-2])remaining--;
            else remaining=0;
        }
        if(retreat && !responding) {
            remaining=length;
            Array.Copy(recent,returnPath,length);
        }
        responding=retreat;
        if(!retreat)remaining=0;
    }
    internal void Choose(int destination,int records) {
        if(destination==Choice || destination<0 || destination>TaskCount) Choice=-1;
        else if(destination==TaskCount || (records&(1<<destination))==0) Choice=destination;
    }

    // A team call temporarily takes precedence without losing the player's destination.
    internal void Guide(StationLayout layout,int start,int marker,ReadOnlySpan<int> lost,int records,int caution=-1) {
        if(Choice>=0 && Choice<TaskCount && (records&(1<<Choice))!=0) Choice=-1;
        if(Choice==TaskCount && start==SecurityConsole) Choice=-1;
        int personal=Choice<0?-1:Choice==TaskCount?SecurityConsole:layout.Relays[Choice];
        bool signal=layout.Open(marker);
        Update(layout,start,signal?marker:personal,lost,caution);
        if(!Rescue && responding && remaining>0 && returnPath[remaining-1]==start) {
            Count=remaining;
            Target=returnPath[0];
            for(int i=0;i<Count;i++)path[i]=returnPath[Count-1-i];
            Backtracking=true;
            HoldShort=false;
            // A retreat is a literal trail of footsteps. Never invent a turn.
            for(int i=1;i<Count;i++) if(path[i]==caution) {Count=i;HoldShort=true;break;}
            return;
        }
        Personal=!signal && !Rescue && Count>0;
    }
    internal int this[int step] => path[step];

    void BuildTree(StationLayout layout,int start,int caution) {
        plan=layout;
        origin=start;
        excluded=caution;
        Array.Fill(parent,-1);
        parent[start]=start;
        depth[start]=0;
        queue[0]=start;
        int tail=1;
        for(int n=0;n<tail;n++) {
            int tile=queue[n];
            // Retain the predecessor for a dead end, but never expand
            // through the warning. Someone already there can still leave.
            if(tile==excluded && tile!=start)continue;
            Visit(tile,layout.Step(tile,0,-1),ref tail);
            Visit(tile,layout.Step(tile,1,0),ref tail);
            Visit(tile,layout.Step(tile,0,1),ref tail);
            Visit(tile,layout.Step(tile,-1,0),ref tail);
        }
    }

    void Visit(int from,int tile,ref int tail) {
        if(tile<0 || parent[tile]>=0) return;
        parent[tile]=from;
        depth[tile]=depth[from]+1;
        queue[tail++]=tile;
    }

    internal void Update(StationLayout layout,int start,int marker,ReadOnlySpan<int> lost,int caution=-1) {
        Count=0;
        HoldShort=false;
        Backtracking=false;
        Personal=false;
        Target=-1;
        Rescue=false;
        if(!layout.Open(start) || (lost.IsEmpty && !layout.Open(marker))) return;
        if(!layout.Open(caution))caution=-1;
        if(plan!=layout || origin!=start || excluded!=caution) BuildTree(layout,start,caution);
        int end=-1,waiting=-1;
        foreach(int t in lost) {
            if(!layout.Open(t)) continue;
            if(parent[t]<0 || (t==caution && Floor(parent[t])!=Floor(t))) {
                if(waiting<0 || t<waiting)waiting=t;
                continue;
            }
            // Stop on the near side of a casualty, without asking the player to enter its cell.
            int stop=Floor(parent[t])==Floor(t)?parent[t]:t;
            if(end>=0 && (depth[stop]>depth[end] || (depth[stop]==depth[end] && t>=Target))) continue;
            Target=t;
            end=stop;
            Rescue=true;
        }
        if(end<0 && waiting>=0) {
            Target=waiting;
            Rescue=true;
        } else if(end<0 && layout.Open(marker)) {
            Target=marker;
            if(parent[marker]>=0 && (marker!=caution || marker==start))end=marker;
        }
        if(end<0 && Target>=0 && caution>=0 && parent[caution]>=0) {
            end=parent[caution];
            HoldShort=true;
        }
        if(end<0) return;
        Count=depth[end]+1;
        for(int i=Count-1;i>=0;i--) {
            path[i]=end;
            end=parent[end];
        }
    }
}
}
