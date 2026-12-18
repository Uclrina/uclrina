using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ShiftInspection;

namespace LastShift.Server;

internal sealed class Player(string id,string name) {
    internal string Id { get; }=id;
    internal string Name { get; }=name;
    internal int Badge { get; init; }
    internal string? Ticket { get; init; }
    internal int Tile { get; set; }=-1;
    internal int Heading { get; set; }=1;
    internal bool Ready { get; set; }
    internal bool Volunteer;
    internal int Boxes,Bridges,Watched,Assists,LastLoss;
    internal bool Lamp { get; set; }=true;
    internal bool Radio { get; set; }
    internal int BeamUntil,VoiceUntil,BeamFloor,VoiceFloor,VoiceRange;
    internal int Panel,Reading,Link;
    internal int Signal,SignalUntil;
    internal int Comms;
    internal int OffsetX,OffsetZ,Yaw;
    internal bool Analog;
    internal double LastPassage;
    internal int PassageX,PassageZ;
    internal double TalkBudget,LastTalk;
    internal bool RepeatedBeam,AtSpawn;
    internal PlayerCondition Condition { get; set; }=new();
}

internal sealed partial class StationRoom(int? fixedSeed,CancellationToken stopping) {
    const int MinPlayers=2, MaxPlayers=8, AllRecords=(1<<StationLayout.TaskCount)-1;
    readonly object gate=new();
    readonly Dictionary<Peer,Player> members=new();
    long nextId;
    Round? round;
    StationLayout? previousLayout,pendingLayout;

    sealed class Round(StationLayout layout) {
        internal StationLayout Layout { get; }=layout;
        internal ShadowPatrol Shadow { get; }=new(layout);
        internal FloorWatch Watch { get; }=new(layout);
        internal int Revision, Records;
        internal readonly SnapshotWriter Frames=new();
        internal bool Pending;
        internal readonly int[] Spoken=new int[MaxPlayers+1];
        internal bool Submitted,Failed;
        internal int CheckedIn,ShiftSize;
        internal object[]? Ledger;
        internal string Missing="";
        internal bool Finished => Submitted || Failed;
        internal double Started { get; }=Now;
        internal string Shift { get; }=Guid.NewGuid().ToString("N");
        internal double? WaitingSince;
        internal double Paused;
        internal int LastCountdown=-1;
        internal int Seconds,Rescues;
        internal int MarkTile=-1,MarkUntil;
        internal int CautionTile=-1,CautionUntil,NextCaution;
        internal readonly int[] NextCue=new int[StationLayout.Floors];
    }

    internal bool Enter(Peer peer,string? requestedName,bool canResume,string? ticket,string? shift) {
        lock(gate) {
            if(ExpireSeats() && round!=null && round.WaitingSince==null)PublishState(round);
            if(!string.IsNullOrEmpty(ticket) || !string.IsNullOrEmpty(shift))
                return Resume(peer,ticket,shift);
            if(round?.WaitingSince!=null) {
                peer.Error("队伍正在等待原队员恢复连接，请稍后再试。");
                return false;
            }
            if(members.Count+away.Count>=MaxPlayers) {
                peer.Error("巡检大厅已满。");
                return false;
            }

            var player=new Player($"p{++nextId}",CallSign(requestedName)) {
                Ticket=canResume?Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)):null,
                Badge=Enumerable.Range(1,MaxPlayers).First(n=>members.Values.All(other=>other.Badge!=n)
                    && away.Values.All(a=>a.Player.Badge!=n))
            };
            if(round!=null) Spawn(player,round);
            members.Add(peer,player);
            Welcome(peer,player);
            if(round==null) {
                BroadcastLobby();
            } else {
                round.Frames.Reset();
                peer.Send(Snapshot("start",round));
                PublishState(round);
            }
            return true;
        }
    }

    internal void Leave(Peer peer,bool voluntary=false) {
        lock(gate) {
            if(!members.Remove(peer,out var leaving)) return;
            if(leaving.Comms!=0) PublishListeners();
            round?.Watch.Leave(leaving);
            if(round!=null) {
                if(!voluntary && !round.Finished && leaving.Ticket!=null) {
                    ReleaseControls(round,leaving);
                    away[leaving.Ticket]=new Seat(leaving,Now+Grace);
                }
                if(members.Count<MinPlayers && !voluntary && CanWait()) {
                    if(round.WaitingSince==null) {
                        round.WaitingSince=Now;
                        foreach(var p in members.Values)ReleaseControls(round,p);
                    }
                    Hold(round);
                } else if(members.Count<MinPlayers)
                    ReturnToLobby("队伍人数不足，已返回大厅。");
                else
                    PublishState(round);
            } else {
                BroadcastLobby();
                StartIfReady();
            }
        }
    }

    internal void Handle(Peer peer,JsonElement message) {
        string? type=Wire.Text(message,"type");
        if(type=="ping") {
            peer.Send(Wire.Encode(new {type="pong"}));
            return;
        }
        if(type=="pong") return;

        lock(gate) {
            if(!members.TryGetValue(peer,out var player)) return;
            if(round?.WaitingSince!=null)return;
            if(type=="volunteer") {
                if(round==null && Wire.Boolean(message,"volunteer",out bool offer) && player.Volunteer!=offer) {
                    player.Volunteer=offer;
                    BroadcastLobby();
                }
                return;
            }
            if(type=="ready") {
                if(round!=null) {
                    peer.Error("准备状态只能在大厅更改。");
                } else if(!Wire.Boolean(message,"ready",out bool ready)) {
                    peer.Error("准备状态无效。");
                } else if(ready!=player.Ready) {
                    player.Ready=ready;
                    BroadcastLobby();
                    StartIfReady();
                }
                return;
            }
            if(type=="listen") {
                if(round==null || round.Finished) return;
                if(Wire.Integer(message,"mode",out int mode) && mode>=0 && mode<=2 && player.Comms!=mode) {
                    player.Comms=mode;
                    PublishListeners();
                }
                return;
            }
            if(round==null) {
                peer.Error("队伍尚未开局。");
                return;
            }

            if(round.Finished) return;
            if(player.Condition.Lost) {
                peer.Error("失神中，请等待队友接应。");
                return;
            }

            // Updating and publishing under the same lock preserves snapshot order for every player.
            switch(type) {
                // Fine motion is cosmetic only. Tiles, doors, stairs, exposure
                // and interactions are always derived from accepted moves.
                case "pose":
                    if(AtTile(player,message,player.Tile) &&
                        Wire.Integer(message,"ox",out int ox) && Wire.Integer(message,"oz",out int oz) &&
                        StationLayout.ValidOffset(player.Tile,ox,oz) &&
                        Wire.Integer(message,"yaw",out int yaw) && yaw is >=0 and <360 &&
                        (!player.Analog || player.OffsetX!=ox || player.OffsetZ!=oz || player.Yaw!=yaw)) {
                        player.Analog=true;
                        player.OffsetX=ox; player.OffsetZ=oz; player.Yaw=yaw;
                        PublishState(round,coalesce:true);
                    }
                    break;
                case "panel":
                    if(Wire.Integer(message,"panel",out int panel) && Wire.Integer(message,"reading",out int reading) &&
                        StationCircuit.Valid(panel,reading) && (panel==0 ||
                        (AtTile(player,message,round.Layout.Relays[panel-1]) && (round.Records&(1<<(panel-1)))==0)) &&
                        (player.Panel!=panel || player.Reading!=reading)) {
                        player.Panel=panel;
                        player.Reading=reading;
                        PublishState(round);
                    }
                    break;
                case "link":
                    if(Wire.Integer(message,"link",out int link) && link>=0 && link<=StationLayout.TaskCount &&
                        AtTile(player,message,StationLayout.SecurityConsole) && player.Link!=link &&
                        (link==0 || members.Values.Any(p=>p.Panel==link))) {
                        player.Link=link;
                        PublishState(round);
                    }
                    break;
                case "caution":
                    // A human opinion about one cell, never a query about the shadow.
                    if(!Wire.Integer(message,"channel",out int lens) || lens<StationLayout.TaskCount ||
                       round.Watch.Observation(player,lens)<0 ||
                       !Wire.Integer(message,"tile",out int tile) || !round.Layout.Open(tile) ||
                       StationLayout.IsShelter(tile) || StationLayout.Floor(tile)!=lens-StationLayout.TaskCount ||
                       !Wire.Integer(message,"cautionUntil",out int expected) || expected!=round.CautionUntil)break;
                    if(expected==0 && round.Watch.Tick>=round.NextCaution) {
                        round.CautionTile=tile;
                        round.CautionUntil=round.Watch.Tick+NightWatch.CautionTicks;
                        round.NextCaution=round.Watch.Tick+5;
                    } else if(expected>0 && tile==round.CautionTile) {
                        round.CautionTile=-1;
                        round.CautionUntil=0;
                    } else break;
                    PublishState(round);
                    break;
                case "mark":
                    // Only the server knows which point the selected camera covers.
                    if(Wire.Integer(message,"channel",out int channel) && round.Watch.Tick>=round.MarkUntil) {
                        int focus=round.Watch.Observation(player,channel);
                        if(focus>=0) {
                            round.MarkTile=focus;
                            round.MarkUntil=round.Watch.Tick+30;
                            PublishState(round);
                        }
                    }
                    break;
                case "lens":
                    if(!round.Submitted && Wire.Integer(message,"floor",out int floor) &&
                        Wire.Integer(message,"action",out int action) && round.Watch.Input(player,floor,action)) {
                        if(action==0) player.Watched|=1<<floor;
                        PublishState(round);
                    }
                    break;
                case "walk":
                case "move":
                    Move(peer,player,round,message,type=="walk");
                    break;
                case "turn":
                    if(!Wire.Integer(message,"heading",out int heading) || heading is <0 or >3) {
                        peer.Error("朝向无效。");
                    } else if(player.Heading!=heading) {
                        player.Heading=heading;
                        PublishState(round,coalesce:true);
                    }
                    break;
                case "probe":
                    if(!round.Submitted && Wire.Integer(message,"tile",out int site) && site==player.Tile &&
                        Wire.Integer(message,"heading",out int direction) && direction==player.Heading &&
                        player.Lamp && !StationLayout.IsShelter(site) && player.Panel==0) {
                        // A flash into a wall still calls the desk. Only a direct
                        // line of sight can cause the resident's beam reaction.
                        bool hit=round.Watch.Probe(player);
                        if(player.Signal==0) {
                            player.Signal=NightWatch.Call;
                            player.SignalUntil=round.Watch.Tick+NightWatch.CallTicks;
                            PublishState(round);
                        } else if(hit) PublishState(round);
                    }
                    break;
                case "cue":
                    if(Wire.Integer(message,"floor",out int levelIndex) && levelIndex>=0 && levelIndex<StationLayout.Floors &&
                        Wire.Integer(message,"action",out int cue) && cue is NightWatch.Wait or NightWatch.Proceed or NightWatch.Retreat &&
                        round.Watch.Observation(player,levelIndex+StationLayout.TaskCount)>=0 &&
                        round.Watch.Tick>=round.NextCue[levelIndex]) {
                        bool changed=false;
                        foreach(var field in members.Values) {
                            if(field.Condition.Lost || StationLayout.IsShelter(field.Tile) ||
                                StationLayout.Floor(field.Tile)!=levelIndex || field.Signal==cue) continue;
                            field.Signal=cue;
                            field.SignalUntil=round.Watch.Tick+NightWatch.CueTicks;
                            changed=true;
                        }
                        if(changed) {
                            round.NextCue[levelIndex]=round.Watch.Tick+2;
                            PublishState(round);
                        }
                    }
                    break;
                case "speech":
                    if(!round.Submitted && Wire.Integer(message,"tile",out int origin) && origin==player.Tile &&
                        Wire.Integer(message,"level",out int level) && round.Watch.Hear(player,level))
                        PublishState(round);
                    break;
                case "equipment":
                    if(!Wire.Boolean(message,"lamp",out bool lamp) || !Wire.Boolean(message,"radio",out bool radio)) {
                        peer.Error("装备状态无效。");
                    } else if(player.Lamp!=lamp || player.Radio!=radio) {
                        player.Lamp=lamp;
                        player.Radio=radio;
                        PublishState(round);
                    }
                    break;
                case "record":
                    Recover(peer,player,round,message);
                    break;
                case "submit":
                    Submit(peer,player,round,message);
                    break;
                default:
                    peer.Error("无法识别该巡检请求。");
                    break;
            }
        }
    }

    StationLayout NextLayout() {
        if(pendingLayout!=null) return pendingLayout;
        StationLayout layout;
        do { layout=StationLayout.Generate(fixedSeed??Random.Shared.Next(1,int.MaxValue)); }
        while(fixedSeed==null && previousLayout!=null && !RoundSelection.Fresh(layout,previousLayout));
        return pendingLayout=layout;
    }

    void StartIfReady() {
        if(members.Count<MinPlayers || members.Values.Any(player=>!player.Ready)) return;
        var layout=NextLayout();
        pendingLayout=null;
        var started=new Round(layout);
        foreach(var player in members.Values) Spawn(player,started);
        previousLayout=layout;
        round=started;
        Broadcast(Snapshot("start",started));
        Console.WriteLine($"START seed={layout.Seed} players={members.Count}");
        _=RunRound(started);
        _=FlushLoop(started);
    }

    static double Now => Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;

    async Task RunRound(Round current) {
        double last=Now,nextPatrol=last+current.Shadow.Delay;
        using var tick=new PeriodicTimer(TimeSpan.FromMilliseconds(200));
        try {
            while(await tick.WaitForNextTickAsync(stopping)) {
                lock(gate) {
                    if(!ReferenceEquals(current,round) || current.Finished) return;
                    double now=Now;
                    bool expired=ExpireSeats();
                    if(!ReferenceEquals(current,round))return;
                    if(current.WaitingSince!=null) {
                        nextPatrol+=now-last;
                        last=now;
                        Hold(current);
                        continue;
                    }
                    float elapsed=(float)Math.Min(now-last,.6);
                    last=now;
                    bool changed=now>=nextPatrol;
                    if(changed) {
                        current.Shadow.Advance(members.Values);
                        nextPatrol=now+current.Shadow.Delay;
                    }
                    changed|=current.Watch.Advance();
                    if(current.CautionUntil!=0) {
                        if(current.Watch.Tick>=current.CautionUntil) {
                            current.CautionTile=-1;
                            current.CautionUntil=0;
                            changed=true;
                        } else if(current.Watch.Tick%5==0)changed=true;
                    }
                    if(current.MarkTile>=0 && current.Watch.Tick>=current.MarkUntil) {
                        current.MarkTile=-1;
                        current.MarkUntil=0;
                        changed=true;
                    }
                    foreach(var player in members.Values) {
                        if(player.Signal!=0 && player.SignalUntil<=current.Watch.Tick) changed=true;
                        changed|=Expose(current,player,elapsed,now);
                    }
                    // An absent player cannot shelter another player or use
                    // disconnects as a way to wait out an active threat.
                    foreach(var seat in away.Values) Expose(current,seat.Player,elapsed,now);
                    // Resolve all exposure first, independent of join order.
                    if(members.Values.All(p=>p.Condition.Lost)) {
                        Finish(current,false);
                        return;
                    }
                    foreach(var p in members.Values) {
                        if(!p.Condition.Lost) continue;
                        p.Radio=false;
                        bool InReach(Player other)=>other!=p && !other.Condition.Lost &&
                            StationLayout.Floor(other.Tile)==StationLayout.Floor(p.Tile) &&
                            (other.Tile==p.Tile || current.Layout.CanStep(other.Tile,p.Tile));
                        changed|=p.Condition.Support(members.Values.Any(InReach),elapsed,now);
                        if(!p.Condition.Lost) {
                            current.Rescues++;
                            foreach(var other in members.Values) if(InReach(other)) other.Assists++;
                        }
                    }
                    if(changed || expired) PublishState(current);
                }
            }
        } catch(OperationCanceledException) when(stopping.IsCancellationRequested) {
        }
    }

    static bool Expose(Round current,Player p,float elapsed,double now) {
        bool lost=p.Condition.Lost;
        var shadow=current.Shadow;
        int reach=current.Layout.ShadowReach(p.Tile,shadow.Tile,shadow.FromTile).distance;
        int distance=reach>=0?reach:current.Watch.Threat(p);
        bool changed=p.Condition.Update(elapsed,now,p.AtSpawn || StationLayout.IsShelter(p.Tile),distance);
        if(!lost && p.Condition.Lost) p.LastLoss=reach>=0?-1:StationLayout.Floor(p.Tile)+1;
        return changed;
    }

    void PublishListeners() {
        int listeners=0;
        foreach(var p in members.Values) if(p.Comms!=0) listeners|=1<<p.Badge;
        if(listeners==0) return;
        var frame=Wire.Encode(new {type="listeners",listeners});
        foreach(var (peer,p) in members) if(p.Comms!=0) peer.Send(frame);
    }

    internal void RelayVoice(Peer sender,byte[] data) {
        lock(gate) {
            if(round==null || round.Finished || round.WaitingSince!=null ||
                !members.TryGetValue(sender,out var player) || player.Comms!=2 || player.Condition.Lost) return;
            double now=Now;
            player.TalkBudget=Math.Min(4,player.TalkBudget+(now-player.LastTalk)*26);
            player.LastTalk=now;
            int sequence=StationFrames.U16(data,5);
            if(player.TalkBudget<1 || !StationFrames.Newer(sequence,sender.Received)) return;
            sender.Received=sequence;
            player.TalkBudget--;
            data[4]=(byte)player.Badge;
            // Sequence belongs to this badge, even across a reconnect.
            StationFrames.Put(data,5,++round.Spoken[player.Badge]);
            foreach(var (peer,p) in members) {
                if(peer==sender || p.Comms==0) continue;
                if(peer.Route?.TrySend(data)!=true) peer.TryVoice(data);
            }
        }
    }

    void Spawn(Player player,Round current) {
        player.Boxes=player.Bridges=player.Watched=player.Assists=player.LastLoss=0;
        player.Comms=0;
        player.TalkBudget=player.LastTalk=0;
        int exit=StationLayout.Exit;
        var occupied=members.Values.Where(other=>other!=player).Select(other=>other.Tile).ToHashSet();
        var distances=current.Layout.DistancesFrom(new[]{exit});
        player.Tile=Enumerable.Range(0,StationLayout.FloorArea)
            .Where(tile=>distances[tile]>=0 && !occupied.Contains(tile) && !current.Shadow.Blocks(tile))
            .OrderByDescending(StationLayout.IsShelter).ThenBy(tile=>distances[tile]).First();
        player.AtSpawn=true;
        player.LastPassage=0;
        player.Analog=false;
        player.OffsetX=player.OffsetZ=player.Yaw=0;
        player.Heading=1;
        if(current.Layout.Step(player.Tile,1,0)<0) {
            int south=current.Layout.Step(player.Tile,0,1);
            player.Heading=south>=0 && StationLayout.Floor(south)==0?2:0;
        }
        player.Lamp=true;
        player.Radio=false;
        player.BeamUntil=player.VoiceUntil=0;
        player.Signal=player.SignalUntil=0;
        player.RepeatedBeam=false;
        player.Panel=player.Reading=player.Link=0;
        player.Condition=new PlayerCondition();
    }

    // Two nearby doorways or a U-turn can be crossed within one frame.
    // Check actual metres traversed, without imposing a tile-sized timer.
    static bool Passage(Player player,int from,int to,int x,int z,double now) {
        if(!StationLayout.ValidOffset(to,x,z))return false;
        int dx=(StationLayout.X(to)-StationLayout.X(from))*350;
        int dz=(StationLayout.Y(from)-StationLayout.Y(to))*350;
        bool stairs=StationLayout.Floor(from)!=StationLayout.Floor(to);
        int edge=stairs?350:175;
        int depth=edge+(dx!=0?Math.Sign(dx)*x:Math.Sign(dz)*z);
        if(depth<0 || depth>9 || (stairs && Math.Abs(x)>88))return false;
        if(player.LastPassage<=0)return player.Condition.CanMove(now);
        int sx=dx+x-player.PassageX, sz=dz+z-player.PassageZ;
        double elapsed=Math.Sqrt(sx*sx+sz*sz)/(100*StationLayout.RunSpeed);
        return player.LastPassage+elapsed<=now+.25;
    }

    void Move(Peer peer,Player player,Round current,JsonElement message,bool walk) {
        double now=Now;
        int x=0,z=0,yaw=0;
        bool wantsRun=false;
        if(!Wire.Integer(message,"fromTile",out int from) || from!=player.Tile) {
            peer.Error("移动来源与服务端位置不一致。");
        } else if(!Wire.Integer(message,"tile",out int target) || !current.Layout.CanStep(from,target)) {
            peer.Error("只能移动到相邻的开放格。");
        } else if(current.Shadow.Blocks(target)) {
            peer.Error("影子挡住了去路。等它走开，或找另一条路。");
        } else if(message.TryGetProperty("run",out _) && !Wire.Boolean(message,"run",out wantsRun)) {
            peer.Error("冲刺状态无效。");
        } else if(walk && (!Wire.Integer(message,"ox",out x) || !Wire.Integer(message,"oz",out z) ||
                  !Wire.Integer(message,"yaw",out yaw) || yaw is <0 or >=360 || !Passage(player,from,target,x,z,now))) {
            peer.Error("请沿开放通道移动。");
        } else if(!walk && !player.Condition.CanMove(now)) {
            peer.Error(player.Condition.Running?"正在完成上一步冲刺。":"正在完成楼梯移动。");
        } else {
            player.Condition.BeginStep(wantsRun,StationLayout.Floor(from)!=StationLayout.Floor(target),now);
            current.Watch.Leave(player);
            player.AtSpawn=false;
            if(StationLayout.Floor(from)!=StationLayout.Floor(target)) player.Signal=player.SignalUntil=0;
            player.Tile=target;
            player.Analog=walk;
            player.OffsetX=player.PassageX=x;
            player.OffsetZ=player.PassageZ=z;
            player.Yaw=yaw;
            player.LastPassage=walk?now:0;
            current.Watch.Enter(target);
            PublishState(current);
        }
    }

    void Recover(Peer peer,Player player,Round current,JsonElement message) {
        if(!Wire.Integer(message,"task",out int task) || task<0 || task>=StationLayout.TaskCount ||
            !AtTile(player,message,current.Layout.Relays[task])) {
            peer.Error("请在对应任务点完成检修。");
            return;
        }
        int bit=1<<task;
        if((current.Records&bit)!=0) {
            peer.Error("该记录盒已由队伍回收。");
            return;
        }
        current.Records|=bit;
        player.Boxes|=bit;
        foreach(var desk in members.Values) if(desk.Link==task+1) desk.Bridges|=bit;
        PublishState(current);
    }

    void Submit(Peer peer,Player player,Round current,JsonElement message) {
        if(!AtTile(player,message,StationLayout.SecurityConsole) || current.Records!=AllRecords) {
            peer.Error("请收齐三个记录盒后到安保室提交。");
            return;
        }
        // The normal key press is conditional, even if a teammate steps out
        // between the client's last snapshot and this request. No form of
        // submission can discard another player's reserved seat.
        if(away.Count>0 || (message.TryGetProperty("together",out _) &&
            (!Wire.Boolean(message,"together",out bool together) ||
            (together && members.Values.Any(p=>!Home(p)))))) {
            peer.Error("还有队员未归。");
            return;
        }
        Finish(current,true);
    }

    static bool Home(Player p)=>StationLayout.IsShelter(p.Tile) && !p.Condition.Lost;

    void Finish(Round current,bool success) {
        if(current.Finished) return;
        current.ShiftSize=members.Count+away.Count;
        current.CheckedIn=members.Values.Count(Home);
        // Freeze before releasing seats. Late joins and reused badges cannot rewrite the shift.
        current.Ledger=members.Values.Concat(away.Values.Select(a=>a.Player)).OrderBy(p=>p.Badge)
            .Select(p=>{
                bool absent=!members.Values.Contains(p);
                return (object)new {
                    id=p.Id,name=p.Name,badge=p.Badge,level=StationLayout.Floor(p.Tile)+1,
                    home=!absent && Home(p),lost=p.Condition.Lost,absent,
                    boxes=p.Boxes,bridges=p.Bridges,watched=p.Watched,assists=p.Assists,lastLoss=p.LastLoss
                };
            }).ToArray();
        current.Missing=members.Values.FirstOrDefault(p=>!Home(p))?.Name??away.Values.FirstOrDefault()?.Player.Name??"";
        away.Clear();
        current.Submitted=success;
        current.Failed=!success;
        current.Seconds=(int)(Now-current.Started-current.Paused);
        current.Shadow.Withdraw();
        current.CautionTile=-1;
        current.CautionUntil=0;
        PublishState(current);
        _=ReturnAfterResult(current);
    }

    async Task ReturnAfterResult(Round completed) {
        try {
            await Task.Delay(TimeSpan.FromSeconds(8),stopping);
        } catch(OperationCanceledException) {
            return;
        }
        lock(gate) {
            if(ReferenceEquals(completed,round)) ReturnToLobby(completed.Failed?"全员失神。准备后重新出发。":"巡检已完成。准备后可开始下一局。");
        }
    }

    void ReturnToLobby(string message) {
        away.Clear();
        round=null;
        foreach(var player in members.Values) {
            player.Comms=0;
            player.Ready=false;
            player.Volunteer=false;
            player.Tile=-1;
            player.Signal=player.SignalUntil=0;
            player.Panel=player.Reading=player.Link=0;
        }
        BroadcastLobby(message);
    }

    static bool AtTile(Player player,JsonElement message,int expected) =>
        player.Tile==expected && Wire.Integer(message,"tile",out int tile) && tile==expected;

    object[] Roster() => members.Values.Select(player=>(object)new {
        id=player.Id,name=player.Name,badge=player.Badge,ready=player.Ready,volunteer=player.Volunteer,tile=player.Tile,
        heading=player.Heading,lamp=player.Lamp,radio=player.Radio,
        analog=player.Analog,ox=player.OffsetX,oz=player.OffsetZ,yaw=player.Yaw,
        panel=player.Panel,reading=player.Reading,link=player.Link,
        // Earlier v3 clients can understand a caution but not the return path.
        signal=player.Signal==NightWatch.Retreat?NightWatch.Wait:player.Signal,
        retreat=player.Signal==NightWatch.Retreat,signalUntil=player.SignalUntil,
        condition=new { stamina=player.Condition.Stamina,san=player.Condition.San,
            straining=player.Condition.Straining && !StationLayout.IsShelter(player.Tile),
            lost=player.Condition.Lost,aid=player.Condition.Aid,grace=player.Condition.Grace,
            running=player.Condition.Running,exhausted=player.Condition.Exhausted }
    }).ToArray();

    byte[] Snapshot(string type,Round current) => Wire.Encode(new {
        type,seed=current.Layout.Seed,revision=current.Revision,records=current.Records,shift=current.Shift,absent=AbsentMask(),
        submitted=current.Submitted,failed=current.Failed,seconds=current.Seconds,rescues=current.Rescues,players=Roster(),
        checkedIn=current.CheckedIn,shiftSize=current.ShiftSize,missing=current.Missing,ledger=current.Ledger,
        markTile=current.MarkTile,markUntil=current.MarkUntil,
        cautionTile=current.CautionTile,cautionUntil=current.CautionUntil,
        coverage=current.Finished?0:current.Watch.Coverage,
        watch=current.Watch.Snapshot(members.Values),
        shadow=new {
            tile=current.Shadow.Tile,fromTile=current.Shadow.FromTile,heading=current.Shadow.Heading,
            travelSeconds=current.Shadow.TravelTime
        }
    });

    void PublishState(Round current,bool coalesce=false) {
        // Clear stale readings before checking links, regardless of member order.
        int online=0;
        foreach(var p in members.Values) {
            if(current.Finished || p.Condition.Lost || StationLayout.IsShelter(p.Tile) || current.Watch.Tick>=p.SignalUntil)
                p.Signal=p.SignalUntil=0;
            if(p.Panel==0) continue;
            int bit=1<<(p.Panel-1);
            if(current.Finished || p.Condition.Lost || (current.Records&bit)!=0 ||
                p.Tile!=current.Layout.Relays[p.Panel-1]) p.Panel=p.Reading=0;
            else online|=bit;
        }
        foreach(var p in members.Values)
            if(p.Link!=0 && (p.Condition.Lost || p.Tile!=StationLayout.SecurityConsole ||
                (online&(1<<(p.Link-1)))==0)) p.Link=0;
        current.Revision++;
        current.Pending=true;
        if(!coalesce || current.Finished) Flush(current);
    }

    // Batch turns only. Equipment edges, steps, signals and results are events
    // that other players may be waiting for. Keep danger simulation independent
    // from the network budget. Never send a queued snapshot after hold/lobby.
    async Task FlushLoop(Round current) {
        using var timer=new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        try {
            while(await timer.WaitForNextTickAsync(stopping)) lock(gate) {
                if(round!=current || current.Finished) return;
                if(current.Pending && current.WaitingSince==null) Flush(current);
            }
        } catch(OperationCanceledException) when(stopping.IsCancellationRequested) {}
    }

    void Flush(Round current) {
        current.Pending=false;
        var full=Snapshot("state",current);
        byte[]? compact=null;
        foreach(var peer in members.Keys)
            peer.Send(peer.Compact ? compact??=current.Frames.Encode(full,Now) : full);
    }

    void BroadcastLobby(string message="") {
        if(members.Count!=0)
            Broadcast(Wire.Encode(new {type="lobby",message,players=Roster(),nextSeed=NextLayout().Seed}));
    }

    void Broadcast(byte[] frame) {
        foreach(var peer in members.Keys) peer.Send(frame);
    }

    static string CallSign(string? text) {
        var name=new StringBuilder(16);
        if(text!=null) {
            foreach(var rune in text.Trim().EnumerateRunes()) {
                if(Rune.IsControl(rune)) continue;
                if(name.Length+rune.Utf16SequenceLength>16) break;
                name.Append(rune.ToString());
            }
        }
        return name.Length==0?"巡检员":name.ToString();
    }
}
