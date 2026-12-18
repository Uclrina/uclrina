using System;
using System.Collections.Generic;

namespace ShiftInspection {
internal sealed class StationLayout {
    internal const int TaskCount=3, Floors=7, W=13, H=9, FloorArea=W*H, TileCount=FloorArea*Floors;
    internal const float TileMeters=3.5f, FloorHeight=3.2f, WalkSpeed=4.4f, RunSpeed=7f, StairSpeed=3.2f;
    internal const float StairRun=TileMeters, LandingRun=TileMeters*.5f;
    internal static readonly float StairSlope=(float)Math.Sqrt(StairRun*StairRun+FloorHeight*FloorHeight);
    internal static readonly float StairDistance=2*LandingRun+StairSlope;
    internal static readonly int Exit=Id(1,1,0), SecurityConsole=Id(1,3,0);
    internal static readonly int[] StairColumns={1,11};
    static readonly int[] TaskFloors={4,3,6};
    static readonly (int x,int y)[] Directions={(1,0),(0,1),(-1,0),(0,-1)};

    // Apartment floors have denser partitions than the entrance hall and roof.
    static readonly (int wallCells,int longestPartition,int horizontalChance)[] Profiles={
        (15,5,48),(24,6,68),(21,5,64),(20,5,43),(21,6,48),(25,6,67),(15,4,49)
    };

    // Use the same integer sequence in Unity and the server for every protocol seed.
    sealed class LayoutRandom {
        uint state;

        internal LayoutRandom(int seed) => state=unchecked((uint)seed);

        internal int Next(int maximum) {
            unchecked {
                uint value=state+=0x9e3779b9u;
                value=(value^(value>>16))*0x85ebca6bu;
                value=(value^(value>>13))*0xc2b2ae35u;
                value^=value>>16;
                return (int)(((ulong)value*(uint)maximum)>>32);
            }
        }

        internal int Next(int minimum,int maximum) => minimum+Next(maximum-minimum);
    }

    internal readonly int Seed;
    internal readonly int[] Relays;
    internal readonly int Shadow;
    readonly bool[] open;

    StationLayout(int seed,bool[] open,int[] relays,int shadow) {
        Seed=seed;
        this.open=open;
        Relays=relays;
        Shadow=shadow;
    }

    internal static int Id(int x,int y,int floor) => floor*FloorArea+y*W+x;
    internal static int X(int tile) => tile%W;
    internal static int Y(int tile) => tile%FloorArea/W;
    internal static int Floor(int tile) => tile/FloorArea;
    internal static bool InBounds(int x,int y) => x>=0 && x<W && y>=0 && y<H;
    internal static bool IsShaft(int x,int y) => y==4 && (x==1 || x==11);
    internal static int UpLandingY(int x) => x==1?3:5;
    internal static int DownLandingY(int x) => 8-UpLandingY(x);
    internal static bool IsShelter(int tile) => Floor(tile)==0 && X(tile)==1 && Y(tile)<=3;
    internal bool Open(int tile) => tile>=0 && tile<open.Length && open[tile];
    internal bool Open(int x,int y,int floor) => InBounds(x,y) && floor>=0 && floor<Floors && Open(Id(x,y,floor));

    internal static int StairDestination(int tile) {
        int x=X(tile),y=Y(tile),floor=Floor(tile);
        if(x!=1 && x!=11) return -1;
        if(y==UpLandingY(x) && floor<Floors-1) return Id(x,DownLandingY(x),floor+1);
        if(y==DownLandingY(x) && floor>0) return Id(x,UpLandingY(x),floor-1);
        return -1;
    }

    internal int Step(int tile,int dx,int dy) {
        if(!Open(tile) || Math.Abs(dx)+Math.Abs(dy)!=1) return -1;
        int x=X(tile)+dx,y=Y(tile)+dy,floor=Floor(tile);
        if(IsShaft(x,y)) return dx==0?StairDestination(tile):-1;
        return Open(x,y,floor)?Id(x,y,floor):-1;
    }

    // Horizontal centimetres from a room centre. A flight extends each
    // adjacent landing to the midpoint, bounded by the two handrails.
    internal static bool ValidOffset(int tile,int x,int z) {
        if(x < -175 || x>175 || z < -350 || z>350) return false;
        if(z>=-175 && z<=175) return true;
        int other=StairDestination(tile);
        return other>=0 && Math.Abs(x)<=88 && (Y(tile)-Y(other))*z>0;
    }

    internal bool CanStep(int from,int to) {
        if(!Open(from) || !Open(to)) return false;
        return Floor(from)==Floor(to)?Math.Abs(X(from)-X(to))+Math.Abs(Y(from)-Y(to))==1:StairDestination(from)==to;
    }

    internal IEnumerable<int> Neighbors(int tile) {
        foreach(var dir in Directions) {
            int next=Step(tile,dir.x,dir.y);
            if(next>=0) yield return next;
        }
    }

    // Both ends of a moving shadow are occupied until its step finishes.
    // Only distances 0..2 affect exposure. Return the first opening so
    // headphones and the server use exactly the same corridor geometry.
    internal (int distance,int via,int target) ShadowReach(int listener,int tile,int fromTile) {
        if(!Open(listener) || !Open(tile)) return (-1,-1,-1);
        if(listener==tile || listener==fromTile) return (0,listener,listener);
        if(CanStep(listener,tile)) return (1,tile,tile);
        if(CanStep(listener,fromTile)) return (1,fromTile,fromTile);
        int via=-1,target=-1;
        foreach(var dir in Directions) {
            int next=Step(listener,dir.x,dir.y);
            if(next<0)continue;
            int end=CanStep(next,tile)?tile:CanStep(next,fromTile)?fromTile:-1;
            if(end<0)continue;
            // In an open square both routes are equally short. Keep the
            // diagonal bearing instead of arbitrarily preferring one wall.
            if(target==end)return (2,end,end);
            via=next;
            target=end;
        }
        return via<0?(-1,-1,-1):(2,via,target);
    }

    internal int[] DistancesFrom(IEnumerable<int> starts) {
        var distances=new int[TileCount];
        Array.Fill(distances,-1);
        var queue=new Queue<int>();
        foreach(int start in starts) {
            if(!Open(start) || distances[start]>=0) continue;
            distances[start]=0;
            queue.Enqueue(start);
        }
        while(queue.Count>0) {
            int tile=queue.Dequeue();
            foreach(int next in Neighbors(tile)) {
                if(distances[next]>=0) continue;
                distances[next]=distances[tile]+1;
                queue.Enqueue(next);
            }
        }
        return distances;
    }

    internal (int x,int y) BackWall(int tile) {
        int x=X(tile),y=Y(tile),floor=Floor(tile);
        bool Wall(int nx,int ny) => !IsShaft(nx,ny) && !Open(nx,ny,floor);
        foreach(var dir in Directions)
            if(Wall(x+dir.x,y+dir.y) && Open(x-dir.x,y-dir.y,floor)) return dir;
        foreach(var dir in Directions)
            if(Wall(x+dir.x,y+dir.y)) return dir;
        throw new InvalidOperationException("A landmark needs a wall.");
    }

    internal static StationLayout Generate(int seed) {
        var random=new LayoutRandom(seed);
        var walkable=new bool[TileCount];
        var relays=new int[TaskCount];
        for(int floor=0;floor<Floors;floor++) GenerateFloor(random,floor,walkable);
        var layout=new StationLayout(seed,walkable,relays,Id(5,1,0));
        for(int i=0;i<relays.Length;i++) relays[i]=layout.PlaceLandmark(random,TaskFloors[i]);
        return layout;
    }

    internal bool HasSamePlan(StationLayout other) =>
        other!=null && open.AsSpan().SequenceEqual(other.open);

    static void GenerateFloor(LayoutRandom random,int floor,bool[] building) {
        var cells=new bool[FloorArea];
        var protectedCells=new bool[FloorArea];
        for(int y=1;y<H-1;y++) for(int x=1;x<W-1;x++) {
            int tile=Id(x,y,0);
            bool shaft=IsShaft(x,y);
            bool roofPlant=floor==Floors-1 && (y==2 && x>=5 && x<=6 || y==6 && x>=5 && x<=7);
            bool lobbyWall=floor==0 && x==6 && y==1;
            cells[tile]=!shaft && !roofPlant && !lobbyWall;
            bool landing=(x==1 || x==W-2) && (y==3 || y==5);
            bool lobby=floor==0 && (y==1 && x<=5 || y<=3 && x==1 || y==2 && x>=3 && x<=5);
            bool terrace=floor==Floors-1 && x>=5 && x<=7 && (y==4 || y==5);
            protectedCells[tile]=landing || lobby || terrace;
        }

        var profile=Profiles[floor];
        var cut=new int[profile.longestPartition];
        var queue=new int[FloorArea];
        var seen=new bool[FloorArea];
        int walkable=0;
        foreach(bool cell in cells) if(cell) walkable++;

        int remaining=profile.wallCells;
        for(int attempt=0;attempt<420 && remaining>0;attempt++) {
            bool horizontal=random.Next(100)<profile.horizontalChance;
            int length=random.Next(2,Math.Min(remaining+2,profile.longestPartition)+1);
            int dx=horizontal?1:0,dy=horizontal?0:1;
            int x=random.Next(1,W-1-dx*(length-1)),y=random.Next(1,H-1-dy*(length-1));
            int first=Id(x,y,0),stride=horizontal?1:W;
            // Attach most partitions to a wall and leave an interior opening for the longer ones.
            if(attempt<185 && cells[first-stride] && cells[first+stride*length]) continue;
            int door=length>=4?random.Next(1,length-1):-1;
            int count=0;
            for(int position=0;position<length;position++) {
                int tile=first+position*stride;
                if(position!=door && cells[tile] && !protectedCells[tile]) cut[count++]=tile;
            }
            if(count==0 || count>remaining) continue;
            for(int i=0;i<count;i++) cells[cut[i]]=false;
            if(FloodFloor(cells,seen,queue)==walkable-count) {
                walkable-=count;
                remaining-=count;
            } else {
                for(int i=0;i<count;i++) cells[cut[i]]=true;
            }
        }
        Array.Copy(cells,0,building,floor*FloorArea,FloorArea);
    }

    static int FloodFloor(bool[] cells,bool[] seen,int[] queue) {
        Array.Clear(seen,0,seen.Length);
        int start=Id(1,3,0),head=0,tail=1;
        queue[0]=start;
        seen[start]=true;
        while(head<tail) {
            int tile=queue[head++];
            foreach(var direction in Directions) {
                int next=tile+direction.x+W*direction.y;
                if(!cells[next] || seen[next]) continue;
                seen[next]=true;
                queue[tail++]=next;
            }
        }
        return tail;
    }

    int PlaceLandmark(LayoutRandom random,int floor) {
        var distances=DistancesFrom(new[]{Id(1,3,floor),Id(1,5,floor),Id(11,3,floor),Id(11,5,floor)});
        var candidates=new List<(int tile,int distance)>();
        for(int y=1;y<H-1;y++) for(int x=1;x<W-1;x++) {
            int tile=Id(x,y,floor);
            if(!Open(tile) || distances[tile]<2) continue;
            foreach(var direction in Directions) {
                int nx=x+direction.x,ny=y+direction.y;
                if(IsShaft(nx,ny) || Open(nx,ny,floor)) continue;
                candidates.Add((tile,distances[tile]));
                break;
            }
        }
        candidates.Sort((a,b)=>b.distance!=a.distance?b.distance.CompareTo(a.distance):a.tile.CompareTo(b.tile));
        return candidates[random.Next(Math.Min(7,candidates.Count))].tile;
    }
}
}
