using ShiftInspection;
using static ShiftInspection.StationLayout;

static class CautionCheck {
    static int Distance(StationLayout layout,int from,int goal,int skip) {
        var queue=new Queue<int>();
        var distances=new Dictionary<int,int>{{from,0}};
        queue.Enqueue(from);
        while(queue.TryDequeue(out int tile)) {
            if(tile==goal)return distances[tile];
            foreach(int neighbor in layout.Neighbors(tile))
                if(neighbor!=skip && distances.TryAdd(neighbor,distances[tile]+1))queue.Enqueue(neighbor);
        }
        return -1;
    }

    internal static void Run(int first,int count) {
        int detours=0,holds=0;
        var route=new StationRoute();
        for(int seed=first;seed<first+count;seed++) {
            var layout=Generate(seed);
            int target=layout.Relays[seed%TaskCount];
            int start=Exit;
            route.Reset();
            route.Choose(seed%TaskCount,0);
            route.Guide(layout,start,-1,default,0);
            int normal=route.Count;
            int i=3+seed%(normal-4);
            int avoid=route[i],next=route[i+1];
            int expected=Distance(layout,start,target,avoid);
            void Check() {
                if(route.Count==0 || route[0]!=start)throw new Exception("No route "+seed);
                for(int k=1;k<route.Count;k++)
                    if(route[k]==avoid || !layout.CanStep(route[k-1],route[k]))throw new Exception("Unsafe step "+seed);
            }
            route.Guide(layout,start,-1,default,0,avoid);
            Check();
            if(!route.Personal || route.Target!=target || route.HoldShort!=(expected<0))throw new Exception("Lost choice "+seed);
            if(expected<0) {
                holds++;
                if(!layout.CanStep(route[route.Count-1],avoid))throw new Exception("Bad stop "+seed);
            } else {
                detours++;
                if(route.Count!=expected+1 || route[expected]!=target)throw new Exception("Bad detour "+seed);
            }
            route.Guide(layout,start,avoid,default,0,avoid);
            Check();
            if(route.Personal || !route.HoldShort)throw new Exception("Conflicting markers "+seed);
            route.Guide(layout,start,-1,default,0);
            if(route.Count!=normal || route[i]!=avoid)throw new Exception("Expiry "+seed);
            route.Footstep(layout,avoid,false);
            start=next;
            route.Footstep(layout,start,true);
            route.Guide(layout,start,target,default,0,avoid);
            if(!route.HoldShort || !route.Backtracking || route.Count!=1)throw new Exception("Unsafe retreat "+seed);
            route.Guide(layout,start,target,new[]{target},0,avoid);
            Check();
            if(!route.Rescue || route.Backtracking || route.Personal)throw new Exception("Rescue priority "+seed);
            route.Guide(layout,start,target,default,0);
            if(!route.Backtracking || route.Count!=2 || route[1]!=avoid)throw new Exception("Lost footsteps "+seed);
            route.Update(layout,avoid,next,default,avoid);
            if(route.Count!=2 || route[1]!=next)throw new Exception("Trapped "+seed);
        }
        if(detours==0 || holds==0)throw new Exception("Insufficient coverage");
        Console.WriteLine($"OK manual warning {detours} detours, {holds} stops, {count} expiry, rescue, retreat and escape checks");
    }
}
