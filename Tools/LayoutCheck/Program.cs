using ShiftInspection;
using LastShift.Server;
using static ShiftInspection.StationLayout;

foreach(var (input,port,expected) in new (string,string,string)[] {
    ("127.0.0.1","7777","127.0.0.1:7777"),(" 192.168.8.72:6210\n","7777","192.168.8.72:6210"),
    ("[2001:db8::45]:9000",null,"[2001:db8::45]:9000"),("::1","8080","[::1]:8080"),
    ("[::1]","1","[::1]:1"),("172.30.6.2:65535",null,"172.30.6.2:65535"),
    ("::ffff:127.0.0.1","7777","127.0.0.1:7777")
}) {
    if(!StationAddress.TryRead(input,port,out var parsed,out _) || parsed.ToString()!=expected)
        throw new Exception("Lobby address "+input);
}
foreach(string input in new[]{"0.0.0.0:1","255.255.255.255:4","[::]:77","[ff02::1]:890","192.168.5.7:",
    "localhost:7777","127.1:80","1.2.3.4:0","1.2.3.4:65536","[::1]foo:44","127.0.0.1","127.0.0.1:88\n--arg",
    "[127.0.0.1]:80","224.1.2.3:50","http://10.0.0.1:1","[::ffff:0.0.0.0]:1","2001:db8::8"})
    if(StationAddress.TryRead(input,null,out _,out _))throw new Exception("Accepted "+input);
foreach(string literal in new[]{"10.0.0.1","172.16.0.2","172.31.255.9","192.168.1.2"})
    if(!StationAddress.PrivateV4(System.Net.IPAddress.Parse(literal)))throw new Exception(literal);
foreach(string literal in new[]{"169.254.1.1","127.0.0.1","172.15.255.2","172.32.0.1","192.0.2.5","::1"})
    if(StationAddress.PrivateV4(System.Net.IPAddress.Parse(literal)))throw new Exception(literal);
Console.WriteLine("OK 7 endpoint round trips, 17 invalid invitations, 10 local address classifications");

const int first=317493, count=1000;
CautionCheck.Run(first,count);
StationLayout previous=null;
var route=new StationRoute();
var escape=new StationRoute();
int open=0;
int reachChecks=0,corners=0,stairs=0,walls=0;
var old=Generate(1489501369);
var repeated=Generate(667536003);
if(old.HasSamePlan(repeated) || !old.Relays.SequenceEqual(repeated.Relays) || RoundSelection.Fresh(repeated,old))
    throw new Exception("Repeated landmark regression");
int rejected=0;
StationLayout accepted=null;
for(int seed=first;seed<first+count;seed++) {
    void Check(bool ok,string what) {
        if(!ok) throw new Exception($"seed {seed} {what}");
    }
    var map=Generate(seed);
    var replay=Generate(seed);
    Check(map.HasSamePlan(replay) && map.Relays.SequenceEqual(replay.Relays) && map.Shadow==replay.Shadow,"replay");
    Check(!map.HasSamePlan(previous),"duplicate plan");
    if(accepted!=null) {
        bool fresh=RoundSelection.Fresh(map,accepted);
        Check(fresh==(map.Relays.Zip(accepted.Relays).Count(pair=>pair.First!=pair.Second)>=2),"turnover");
        if(!fresh) rejected++;
        else accepted=map;
    } else accepted=map;
    var distance=map.DistancesFrom(new[]{Exit});
    // Compare the bounded game query with the independent full flood fill.
    // Cover at least one moving and one stationary patrol on every storey.
    for(int level=0;level<Floors;level++) {
        int stair=Id(level%2==0?11:1,level%2==0?5:3,level);
        var site=NightWatch.Site(map,level);
        foreach(int column in StairColumns) {
            if(level==Floors-1)break;
            int landing=Id(column,UpLandingY(column),level);
            int opposite=StairDestination(landing);
            Check(map.ShadowReach(landing,opposite,-1)==(1,opposite,opposite) &&
                map.ShadowReach(opposite,landing,-1)==(1,landing,landing),"two-way stair acoustics");
        }
        foreach(var (to,from) in new[]{(site.tile,-1),(site.camera,site.tile),(stair,StairDestination(stair))}) {
            var exact=map.DistancesFrom(new[]{to,from});
            for(int p=0;p<TileCount;p++) {
                if(!map.Open(p))continue;
                var hit=map.ShadowReach(p,to,from);
                if(hit.distance!=(exact[p]<=2?exact[p]:-1))throw new Exception($"shadow reach {seed}/{p}/{from}/{to}");
                reachChecks++;
                int dx=Math.Abs(X(p)-X(to)),dy=Math.Abs(Y(p)-Y(to));
                if(from<0 && hit.distance<0 && Floor(p)==level && dx*dx+dy*dy<=4)walls++;
                if(hit.distance<0)continue;
                if(hit.target!=to && hit.target!=from)throw new Exception("wrong occupied endpoint");
                if(Floor(hit.target)!=Floor(p))stairs++;
                if(hit.distance!=2)continue;
                if(hit.via!=hit.target) {
                    if(!map.CanStep(p,hit.via) || !map.CanStep(hit.via,hit.target))
                        throw new Exception("invalid turn");
                    if(X(p)!=X(hit.target) && Y(p)!=Y(hit.target) && Floor(p)==Floor(hit.target))corners++;
                } else if(map.Neighbors(p).Count(n=>map.CanStep(n,hit.target))<2)
                    throw new Exception("bearing through solid corner");
            }
        }
    }
    Check(distance[SecurityConsole]>=0 && map.Relays.Distinct().Count()==TaskCount && map.Relays.All(t=>distance[t]>0),"objective");
    for(int t=0;t<TileCount;t++) {
        if(!map.Open(t)) continue;
        Check(distance[t]>=0,$"unreachable {t}");
        open++;
    }
    for(int f=0;f<Floors;f++) {
        if(NightWatch.Timed(f)) {
            int previousOnset=-1;
            var gaps=new HashSet<int>();
            for(int t=0;t<1000;t++) {
                int beat=NightWatch.Beat(seed,f,t);
                if(beat!=0) continue;
                int duration=f==NightWatch.Bride?8:7;
                if(previousOnset>=0) {
                    Check(t-previousOnset>=duration+NightWatch.Lead,"overlapping warnings");
                    gaps.Add(t-previousOnset);
                }
                previousOnset=t;
                for(int j=-Math.Min(t,NightWatch.Lead);j<duration;j++) {
                    int step=NightWatch.Beat(replay.Seed,f,t+j);
                    Check(step==-j,"broken countdown");
                    Check(NightWatch.Active(f,2,true,false,step)==(j>=0),"exposure mismatch");
                    if(f==NightWatch.Bride) Check(!NightWatch.Active(f,2,false,false,step),"unlit bride");
                    if(f==3) Check(NightWatch.Active(f,1,true,false,step),"pump inner ring");
                }
                Check(NightWatch.Beat(seed,f,t+duration)>0,"late ending");
                if(seed==first && t<125)Console.WriteLine($"{f+1}F onset {t} danger {duration}");
            }
            Check(gaps.Count>1,"constant cycle");
        }
        var (tile,camera)=NightWatch.Site(map,f);
        Check((tile,camera)==NightWatch.Site(replay,f) && Floor(tile)==f && Floor(camera)==f &&
            map.CanStep(camera,tile) && !IsShelter(tile) && !map.Relays.Contains(tile),"sight line "+f);
        if(seed==first) Console.WriteLine($"{f+1}F camera {camera} -> {tile}");
    }
    foreach(int destination in map.Relays.Concat(Enumerable.Range(0,Floors).Select(i=>NightWatch.Site(map,i).tile))) {
        route.Update(map,Exit,destination,Array.Empty<int>());
        Check(route.Target==destination && !route.Rescue && route.Count==distance[destination]+1 &&
            route[0]==Exit && route[route.Count-1]==destination,"marker path");
        for(int n=1;n<route.Count;n++) Check(map.CanStep(route[n-1],route[n]),"marker edge");
        escape.Reset();
        int last=route.Count-1;
        for(int n=0;n<=last;n++)escape.Footstep(map,route[n],false);
        escape.Footstep(map,destination,true);
        escape.Guide(map,destination,Exit,new[]{Exit},0);
        Check(escape.Rescue && !escape.Backtracking,"rescue before retreat");
        int stopIndex=Math.Max(0,last-3);
        for(int n=last;n>=stopIndex;n--) {
            escape.Footstep(map,route[n],true);
            escape.Guide(map,route[n],SecurityConsole,Array.Empty<int>(),0);
            Check(escape.Backtracking && escape.Count==n-stopIndex+1,"retreat length");
            for(int k=0;k<escape.Count;k++)Check(escape[k]==route[n-k],"incorrect reverse edge");
        }
        escape.Footstep(map,route[stopIndex],false);
        escape.Guide(map,route[stopIndex],SecurityConsole,Array.Empty<int>(),0);
        Check(!escape.Backtracking && escape.Target==SecurityConsole,"expired retreat");
        route.Update(map,Exit,SecurityConsole,new[]{destination});
        Check(route.Rescue && route.Target==destination && route.Count==distance[destination],"rescue length");
        int stop=route[route.Count-1];
        Check(Floor(stop)==Floor(destination) && map.CanStep(stop,destination),"rescue contact");
        route.Update(map,stop,-1,new[]{Exit,destination});
        Check(route.Count==1,"stop on contact");
        route.Update(map,destination,Exit,Array.Empty<int>());
        Check(route.Count==distance[destination]+1,"reverse");
        route.Update(map,destination,-1,Array.Empty<int>());
        Check(route.Count==0 && route.Target==-1,"expiration");
    }
    for(int choice=0;choice<=TaskCount;choice++){
        int target=choice==TaskCount?SecurityConsole:map.Relays[choice];
        route.Choose(-1,0);
        route.Choose(choice,0);
        route.Guide(map,Exit,-1,Array.Empty<int>(),0);
        Check(route.Personal && route.Target==target && route.Count==distance[target]+1,"personal");
        int signal=NightWatch.Site(map,1).tile;
        route.Guide(map,Exit,signal,Array.Empty<int>(),0);
        Check(!route.Personal && route.Target==signal && !route.Rescue,"console override");
        route.Guide(map,Exit,signal,new[]{map.Relays[0]},0);
        Check(route.Rescue && route.Target==map.Relays[0] && !route.Personal,"aid override");
        route.Guide(map,Exit,-1,Array.Empty<int>(),0);
        Check(route.Target==target && route.Personal,"rejoin route");
        route.Guide(map,choice==TaskCount?SecurityConsole:Exit,-1,Array.Empty<int>(),1<<choice);
        Check(route.Count==0 && route.Choice==-1,"done");
        route.Choose(choice,0);route.Choose(choice,0);
        Check(route.Choice==-1,"toggle");
        if(choice<TaskCount) {
            route.Choose(choice,1<<choice);
            Check(route.Choice==-1,"already claimed");
        }
    }
    foreach(int col in StairColumns) for(int level=0;level<Floors;level++) foreach(int y in new[]{3,5}){
        int a=Id(col,y,level),b=StairDestination(a);
        Check(map.Open(a),"landing blocked");
        if(b<0)continue;
        Check(map.Step(a,0,4-y)==b && map.Step(b,0,y-4)==a && Math.Abs(Floor(b)-level)==1,"sign destination");
        route.Guide(map,a,b,Array.Empty<int>(),0);
        Check(route.Count==2 && route[1]==b && !route.Personal,"landing path");
    }
    previous=map;
}
if(corners==0 || stairs==0 || walls==0)throw new Exception("incomplete acoustic coverage");
Console.WriteLine($"OK {reachChecks} shadow comparisons, {corners} corners, {stairs} stairs, {walls} nearest walls");
Console.WriteLine($"OK {count*(Floors-1)*StairColumns.Length} two-way stair sound paths");
Console.WriteLine($"OK {count} seeds from {first}, {open} open cells, {count*TaskCount} tasks, {count*Floors} sites");
Console.WriteLine($"OK {count*10} marker paths, relief stops, return paths and expiry checks");
Console.WriteLine($"OK {count*4} destination selections, priorities, resumption, cancellation and {count*24} stair directions");
Console.WriteLine($"OK {count*10} backtracks, rescue priority, reverse steps and expiry");
Console.WriteLine($"OK {count*3000} timed floor ticks, countdowns, reach and duration");
Console.WriteLine($"OK same-target pair rejected, {count-rejected} plans retained, {rejected} skipped");

if(args.Contains("--shadow-cost")) {
    var plan=Generate(first);
    var seats=Enumerable.Range(0,TileCount).Where(plan.Open).ToArray();
    var steps=seats.SelectMany(p=>plan.Neighbors(p).Select(n=>(tile:p,from:n))).ToArray();
    (int sum,long bytes) Sample(bool flood,int ticks) {
        long before=GC.GetAllocatedBytesForCurrentThread();
        int sum=0;
        for(int t=0;t<ticks;t++) {
            var edge=steps[t%steps.Length];
            var all=flood?plan.DistancesFrom(new[]{edge.tile,edge.from}):null;
            for(int i=0;i<8;i++) {
                int listener=seats[(t+31*i)%seats.Length];
                int range=flood?all[listener]:plan.ShadowReach(listener,edge.tile,edge.from).distance;
                sum+=range>2?-1:range;
            }
        }
        return (sum,GC.GetAllocatedBytesForCurrentThread()-before);
    }
    Sample(true,64);
    Sample(false,64);
    var baseline=Sample(true,2000);
    var bounded=Sample(false,2000);
    if(baseline.sum!=bounded.sum || bounded.bytes>=baseline.bytes)throw new Exception("Shadow reach regression");
    Console.WriteLine($"OK 2000 ticks x 8 seats shadow-only managed bytes flood={baseline.bytes} bounded={bounded.bytes}");
}
