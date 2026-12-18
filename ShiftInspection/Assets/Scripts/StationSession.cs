using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace ShiftInspection {
internal enum StationSessionPhase { Offline, Connecting, Handshake, Lobby, Playing, Redial, Waiting }

[Serializable]
internal sealed class StationPlayer {
    public string id,name;
    public int tile,heading,badge,ox,oz,yaw;
    public bool analog;
    public int signal,signalUntil;
    public bool retreat;
    internal int Cue=>retreat?NightWatch.Retreat:signal;
    public int panel,reading,link;
    public bool ready,lamp,radio,volunteer;
    public StationCondition condition;
}

[Serializable]
internal sealed class StationCondition {
    public int stamina,san,aid,grace;
    public bool lost;
    public bool running,exhausted,straining;
}

[Serializable]
internal sealed class StationShadow {
    public int tile,fromTile,heading;
    public float travelSeconds;
}

[Serializable]
internal sealed class StationWatch {
    public int tick,alerts,signs,awake,hostile;
    public bool phased;
    internal bool Appeared(int floor)=>!phased || (awake&(1<<floor))!=0;
    internal bool Hunting(int floor)=>!phased || (hostile&(1<<floor))!=0;
    internal bool Warning(int floor)=>phased && !Appeared(floor) && (signs&(1<<floor))!=0;
    public int[] beams,voices;
    public int repeatUntil;
    bool TimesValid(int[] ends) {
        if(ends==null || ends.Length==0) return true;
        if(ends.Length!=StationLayout.Floors) return false;
        foreach(int end in ends) if(end<0 || end>tick+NightWatch.ReplyTicks) return false;
        return true;
    }
    internal bool Valid() => ((signs|awake|hostile)&~127)==0 && (hostile&~awake)==0 && (awake&~signs)==0 && tick>=0 && alerts>=0 && alerts<(1<<StationLayout.Floors) &&
        TimesValid(beams) && TimesValid(voices) && repeatUntil>=0 && repeatUntil<=tick+NightWatch.ReplyTicks;
    internal bool Danger(int index) => (alerts & (1<<index))!=0;
}

[Serializable]
internal sealed class StationEntry {
    public string id,name;
    public int badge,level,boxes,bridges,watched,assists,lastLoss;
    public bool home,lost,absent;
}

[Serializable]
internal sealed class StationMessage {
    public bool canVolunteer,volunteer,canCaution;
    public int cautionTile,cautionUntil;
    internal int Caution=>cautionUntil>0?cautionTile:-1;
    public StationEntry[] ledger;
    public bool crewAudio;
    public bool canRetreat;
    public bool canResume;
    public string ticket,shift;
    public int absent;
    public bool together;
    public int checkedIn,shiftSize;
    public string missing;
    public int badge,listeners;
    public bool compact,datagrams,canStride;
    public string udp,access;
    public StationWatch watch;
    public int floor,action,level,ox,oz,yaw;
    public int panel,reading,link;
    public string type,id,name,message;
    public int version,seed,nextSeed,revision,records,tile,fromTile,heading,task;
    public bool ready,lamp,radio,submitted,run,failed;
    public int rescues,seconds,channel,markTile,markUntil,coverage;
    internal bool Finished => submitted || failed;
    public StationPlayer[] players;
    public StationShadow shadow;
}

internal sealed class StationSession : IDisposable {
    internal const int ProtocolVersion=StationFrames.Version, MinimumPlayers=2, MaxPlayers=8;
    StationTcpTransport transport;
    string requestedName;
    IPEndPoint endpoint;
    string ticket,shift;
    double retryAt,recoverUntil;
    internal int Attempts { get; private set; }
    internal int Interruptions { get; private set; }
    internal int WaitingSeconds { get; private set; }
    internal int HeldRecords { get; private set; }
    internal bool Restoring => recoverUntil>0 || Phase==StationSessionPhase.Waiting;
    internal int RetrySeconds=>Mathf.Max(0,Mathf.CeilToInt((float)(recoverUntil-Time.realtimeSinceStartupAsDouble)));
    double deadline,lastIncoming,nextPing;
    StationMessage match;
    StationVoiceOutput receiver;
    readonly CrewAudio encoder=new CrewAudio();
    readonly int[] heard=new int[MaxPlayers+1];
    readonly double[] lastVoice=new double[MaxPlayers+1];
    internal bool VoiceAvailable { get; private set; }
    internal bool RetreatAvailable { get; private set; }
    internal int VoiceMode { get; private set; }
    internal int Listeners { get; private set; }
    int localBand;
    internal bool HasAudience => (Listeners & ~localBand)!=0;
    internal bool Speaking(int badge,double now) => lastVoice[badge]>0 && now-lastVoice[badge]<.16;

    internal void Listen(int mode) {
        if(!VoiceAvailable || mode==VoiceMode || mode<0 || mode>2 ||
            match==null || match.Finished || transport==null) return;
        if(!transport.Enqueue("{\"type\":\"listen\",\"mode\":"+mode+"}")) {
            if(mode<VoiceMode) Disconnect("队内通话未能关闭，已断开连接。");
            return;
        }
        if(mode==0) { CloseVoice(); return; }
        if(!receiver) receiver=StationVoiceOutput.Open();
        VoiceMode=mode;
    }

    internal bool Talk(float[] data) {
        if(VoiceMode!=2 || !HasAudience || match==null || match.Finished || !transport.CanTalk) return false;
        return transport.SendVoice(encoder.Encode(data),Time.realtimeSinceStartupAsDouble);
    }

    void Hear(byte[] data,double now) {
        int badge=data[4], seq=StationFrames.U16(data,5);
        if(VoiceMode==0 || badge<1 || badge>MaxPlayers || (Listeners&(1<<badge))==0 ||
            (localBand&(1<<badge))!=0 || match==null || match.Finished) return;
        if(lastVoice[badge]>0 && now-lastVoice[badge]<2 && !StationFrames.Newer(seq,heard[badge])) return;
        if(now-lastVoice[badge]>.24) receiver.Keep(~(1<<badge));
        if(receiver.Receive(badge,data)) { heard[badge]=seq; lastVoice[badge]=now; }
    }

    internal void EndUtterance() => encoder.Reset();

    void CloseVoice() {
        if(receiver) receiver.Close();
        receiver=null;
        VoiceMode=Listeners=0;
        Array.Clear(lastVoice,0,lastVoice.Length);
        EndUtterance();
    }

    internal StationSessionPhase Phase { get; private set; }
    internal string LocalId { get; private set; }
    internal string Endpoint { get; private set; }
    internal string Notice { get; private set; }
    internal StationPlayer[] Roster { get; private set; }=Array.Empty<StationPlayer>();
    internal StationLayout Layout { get; private set; }
    internal StationLayout Upcoming { get; private set; }
    internal StationMessage Match => match;
    internal StationMessage PreviousResult { get; private set; }
    internal bool CanStride { get; private set; }
    internal bool CanVolunteer { get; private set; }
    internal bool CanCaution { get; private set; }
    internal StationPlayer LocalPlayer => Array.Find(Roster,player=>player.id==LocalId);

    internal string TakeNotice() {
        string notice=Notice;
        Notice="";
        return notice;
    }

    internal void Join(string address,string portText,string name,double now) {
        if(Phase!=StationSessionPhase.Offline) return;
        if(!StationAddress.TryRead(address,portText,out var target,out var error)) {
            Notice=error;
            return;
        }
        requestedName=Clean(name,16,"巡检员");
        endpoint=target;
        Endpoint=endpoint.ToString();
        Notice="";
        deadline=now+8;
        Phase=StationSessionPhase.Connecting;
        transport=new StationTcpTransport();
        transport.Begin(target.Address,target.Port);
    }

    bool CanRecover=>!string.IsNullOrEmpty(ticket) && !string.IsNullOrEmpty(shift) &&
        (match!=null && !match.Finished || Restoring);

    void Retry(double now,string reason) {
        if(!CanRecover || transport?.InvalidFrame==true) { Disconnect(reason);return; }
        if(recoverUntil==0) {
            recoverUntil=now+20;
            Attempts=0;
            Interruptions++;
        }
        if(match!=null)HeldRecords=match.records;
        CloseVoice();
        transport?.Dispose();
        transport=null;
        if(Layout!=null)Upcoming=Layout;
        Layout=null;
        match=null;
        Roster=Array.Empty<StationPlayer>();
        Phase=StationSessionPhase.Redial;
        retryAt=now+(Attempts==0?.35:Math.Min(2,Attempts*.55));
    }

    internal void Tick(double now) {
        if(recoverUntil>0 && now>=recoverUntil) {
            Disconnect("未能恢复原班次，请重新加入房间。");
            return;
        }
        if(Phase==StationSessionPhase.Redial && now>=retryAt) {
            Attempts++;
            Phase=StationSessionPhase.Connecting;
            deadline=now+3;
            transport=new StationTcpTransport();
            transport.Begin(endpoint.Address,endpoint.Port);
        }
        var current=transport;
        if(current==null) return;
        current.Pump(now,frame=>Receive(frame,now),data=>Hear(data,now));
        if(transport!=current) return;
        if(current.Failure!=null) { Retry(now,current.Failure); return; }
        if(Phase==StationSessionPhase.Connecting && current.Connected) {
            Phase=StationSessionPhase.Handshake;
            deadline=now+(recoverUntil>0?4:8);
            Send(new StationMessage{type="hello",version=ProtocolVersion,name=requestedName,canResume=true,
                compact=true,datagrams=current.AllowUdp,access=current.Access,ticket=ticket,shift=shift});
        }
        if(Phase==StationSessionPhase.Connecting || Phase==StationSessionPhase.Handshake) {
            if(now>=deadline) Retry(now,Phase==StationSessionPhase.Connecting?"TCP 连接超时。":"服务器握手超时。");
            return;
        }
        if(now-lastIncoming>(CanRecover?10:22)) {
            Retry(now,"服务器长时间没有响应，已断开连接。");
        } else if(now>=nextPing) {
            nextPing=now+6;
            Send(new StationMessage{type="ping"});
        }
    }

    internal bool Pose(int tile,int x,int z,int yaw) => CanStride && transport!=null &&
        transport.Enqueue("{\"type\":\"pose\",\"tile\":"+tile+",\"ox\":"+x+",\"oz\":"+z+",\"yaw\":"+yaw+"}");

    internal bool Send(StationMessage packet) {
        if(transport==null) return false;
        // Never serialize a full response DTO for high-frequency input.
        string Flag(bool value)=>value?"true":"false";
        string text;
        switch(packet.type) {
            case "ping": case "pong": text="{\"type\":\""+packet.type+"\"}"; break;
            case "walk": text="{\"type\":\"walk\",\"fromTile\":"+packet.fromTile+",\"tile\":"+packet.tile+
                ",\"ox\":"+packet.ox+",\"oz\":"+packet.oz+",\"yaw\":"+packet.yaw+",\"run\":"+Flag(packet.run)+"}"; break;
            case "move": text="{\"type\":\"move\",\"fromTile\":"+packet.fromTile+",\"tile\":"+packet.tile+",\"run\":"+Flag(packet.run)+"}"; break;
            case "turn": text="{\"type\":\"turn\",\"heading\":"+packet.heading+"}"; break;
            case "equipment": text="{\"type\":\"equipment\",\"lamp\":"+Flag(packet.lamp)+",\"radio\":"+Flag(packet.radio)+"}"; break;
            case "speech": text="{\"type\":\"speech\",\"tile\":"+packet.tile+",\"level\":"+packet.level+"}"; break;
            case "probe": text="{\"type\":\"probe\",\"tile\":"+packet.tile+",\"heading\":"+packet.heading+"}"; break;
            default: text=JsonUtility.ToJson(packet); break;
        }
        return transport.Enqueue(text);
    }

    void Receive(string frame,double now) {
        StationMessage packet;
        try {
            packet=JsonUtility.FromJson<StationMessage>(frame);
        } catch(ArgumentException) {
            Disconnect("服务器发送了无效的协议消息。");
            return;
        }
        if(packet==null || string.IsNullOrEmpty(packet.type)) {
            Disconnect("服务器发送了无效的协议消息。");
            return;
        }
        lastIncoming=now;
        switch(packet.type) {
            case "welcome":
                if(Phase!=StationSessionPhase.Handshake || packet.version!=ProtocolVersion || !packet.compact ||
                    !ValidRoster(packet.players,packet.id) ||
                    (recoverUntil>0 && (packet.id!=LocalId || packet.ticket!=ticket))) {
                    Disconnect("服务器的版本或大厅信息与客户端不兼容。");
                    return;
                }
                transport.OpenUdp(packet.udp);
                LocalId=packet.id;
                ticket=packet.ticket?.Length==48?packet.ticket:null;
                Roster=packet.players;
                VoiceAvailable=packet.crewAudio;
                RetreatAvailable=packet.canRetreat;
                CanStride=packet.canStride;
                CanVolunteer=packet.canVolunteer;
                CanCaution=packet.canCaution;
                localBand=1<<LocalPlayer.badge;
                nextPing=now+6;
                Phase=StationSessionPhase.Lobby;
                break;
            case "hold":
                if((Phase!=StationSessionPhase.Playing && Phase!=StationSessionPhase.Waiting &&
                    !(Phase==StationSessionPhase.Lobby && recoverUntil>0)) ||
                    string.IsNullOrEmpty(ticket) || packet.shift!=shift || packet.seed==0 ||
                    packet.seconds<1 || packet.seconds>20 || packet.records<0 || packet.records>7) {
                    Disconnect("等待状态与当前班次不符。");
                    return;
                }
                if(Phase!=StationSessionPhase.Waiting) {
                    Interruptions++;
                    CloseVoice();
                    Upcoming=Layout??Upcoming;
                    Layout=null;
                    match=null;
                    Phase=StationSessionPhase.Waiting;
                    recoverUntil=0;
                }
                WaitingSeconds=packet.seconds;
                HeldRecords=packet.records;
                break;
            case "lobby":
                if(Phase!=StationSessionPhase.Lobby && Phase!=StationSessionPhase.Playing && Phase!=StationSessionPhase.Waiting) break;
                if(!ValidRoster(packet.players,LocalId)) {
                    Disconnect("服务器的玩家列表无效。");
                    return;
                }
                UpdateLobby(packet.players,packet.message,packet.nextSeed);
                break;
            case "start":
                if(Phase!=StationSessionPhase.Lobby && Phase!=StationSessionPhase.Waiting) break;
                if(!ValidRoster(packet.players,LocalId) || packet.players.Length<MinimumPlayers) {
                    Notice="至少两名玩家才能开始巡检。";
                    return;
                }
                if(packet.seed==0 || (Restoring && (packet.shift!=shift || Upcoming?.Seed!=packet.seed)) ||
                    !AcceptMatch(packet,Upcoming?.Seed==packet.seed?Upcoming:StationLayout.Generate(packet.seed))) {
                    Disconnect("服务器的开局数据无效。");
                    return;
                }
                Upcoming=null;
                shift=packet.shift;
                recoverUntil=0;
                WaitingSeconds=HeldRecords=0;
                Phase=StationSessionPhase.Playing;
                Notice="";
                break;
            case "state":
                if(Phase!=StationSessionPhase.Playing || packet.revision<=match.revision) break;
                if(!ValidRoster(packet.players,LocalId)) {
                    Disconnect("服务器的巡检状态无效。");
                    return;
                }
                if(packet.players.Length<MinimumPlayers) {
                    UpdateLobby(packet.players,"队伍人数不足，已返回大厅。");
                } else if(!AcceptMatch(packet,Layout)) {
                    Disconnect("服务器的巡检状态无效。");
                }
                break;
            case "listeners":
                if(VoiceMode!=0 && packet.listeners>=0 && packet.listeners<512) {
                    Listeners=packet.listeners;
                    receiver.Keep(Listeners);
                    for(int i=1;i<=MaxPlayers;i++) if((Listeners&(1<<i))==0) lastVoice[i]=0;
                }
                break;
            case "error":
                string reason=Clean(packet.message,90,"服务器拒绝了这次操作。");
                if(Phase==StationSessionPhase.Handshake || Phase==StationSessionPhase.Connecting)
                    Disconnect(reason);
                else Notice=reason;
                break;
            case "ping":
                Send(new StationMessage{type="pong"});
                break;
            case "pong":
                break;
            default:
                Disconnect("不支持该服务器的通信协议。");
                break;
        }
    }

    bool AcceptMatch(StationMessage packet,StationLayout layout) {
        const int validRecords=(1<<StationLayout.TaskCount)-1;
        if((packet.absent & ~510)!=0 || (match!=null && packet.shift!=shift))return false;
        if((packet.failed && packet.submitted) || packet.rescues<0 || packet.seconds<0 || packet.revision<0 || (packet.records&~validRecords)!=0 ||
            (packet.submitted && packet.records!=validRecords)) return false;
        foreach(var player in packet.players)
            if((packet.absent&(1<<player.badge))!=0 || player.heading<0 || player.heading>3 || !layout.Open(player.tile) ||
                (player.analog && (!StationLayout.ValidOffset(player.tile,player.ox,player.oz) || player.yaw<0 || player.yaw>=360)) ||
                player.signal<0 || player.signal>NightWatch.Proceed || (player.retreat && player.signal!=NightWatch.Wait) ||
                (player.signal==0 ? player.signalUntil!=0 :
                    packet.watch==null || StationLayout.IsShelter(player.tile) || player.signalUntil<=packet.watch.tick ||
                    player.signalUntil>packet.watch.tick+(player.signal==NightWatch.Call?NightWatch.CallTicks:NightWatch.CueTicks)) ||
                !StationCircuit.Valid(player.panel,player.reading) ||
                (player.panel!=0 && player.tile!=layout.Relays[player.panel-1]) ||
                player.link<0 || player.link>3 || (player.link!=0 && player.tile!=StationLayout.SecurityConsole) ||
                (player.condition!=null&&(player.condition.stamina<0 || player.condition.stamina>100 ||
                    player.condition.grace<0 || player.condition.grace>25 || (player.condition.grace>0 && player.condition.lost) ||
                    player.condition.aid<0 || player.condition.aid>100 || player.condition.san<0 || player.condition.san>100))) return false;
        if(packet.watch!=null && !packet.watch.Valid()) return false;
        if(packet.coverage<0 || packet.coverage>=(1<<StationLayout.Floors) ||
           (packet.coverage!=0 && packet.watch==null)) return false;
        if(packet.markUntil!=0 && (packet.watch==null || packet.markUntil<=packet.watch.tick ||
            packet.markUntil>packet.watch.tick+30 || !layout.Open(packet.markTile))) return false;
        if(packet.shadow!=null && !ValidShadow(packet.shadow,layout)) return false;
        if(packet.cautionUntil!=0 && (packet.watch==null || packet.cautionUntil<=packet.watch.tick ||
            packet.cautionUntil>packet.watch.tick+NightWatch.CautionTicks || !layout.Open(packet.cautionTile) ||
            StationLayout.IsShelter(packet.cautionTile)))return false;
        if(packet.ledger!=null && packet.ledger.Length>0 && !ValidLedger(packet))return false;
        Layout=layout;
        match=packet;
        PreviousResult=packet.Finished && packet.ledger?.Length>0 ? packet : null;
        if(packet.Finished) CloseVoice();
        Roster=packet.players;
        return true;
    }

    static bool ValidShadow(StationShadow shadow,StationLayout layout) {
        if(shadow.heading<0 || shadow.heading>3 || !(shadow.travelSeconds>=.25f && shadow.travelSeconds<=4f))
            return false;
        if(shadow.tile==-1) return shadow.fromTile==-1;
        if(!layout.Open(shadow.tile)) return false;
        if(shadow.fromTile==-1) return true;
        return layout.CanStep(shadow.fromTile,shadow.tile);
    }

    static bool ValidLedger(StationMessage packet) {
        if(!packet.Finished || packet.ledger.Length!=packet.shiftSize || packet.shiftSize>8)return false;
        int badges=0,home=0,boxes=0;
        for(int i=0;i<packet.ledger.Length;i++) {
            var row=packet.ledger[i];
            if(row==null || string.IsNullOrEmpty(row.id) || row.badge<1 || row.badge>8 ||
                (badges&(1<<row.badge))!=0 || row.level<1 || row.level>StationLayout.Floors ||
                (row.home && (row.lost || row.absent)) || row.assists<0 || row.assists>packet.rescues ||
                row.lastLoss< -1 || row.lastLoss>StationLayout.Floors ||
                (row.boxes&boxes)!=0 || ((row.boxes|row.bridges)&~packet.records)!=0 ||
                (row.watched&~127)!=0)return false;
            for(int j=0;j<i;j++) if(packet.ledger[j].id==row.id)return false;
            row.name=Clean(row.name,16,"巡检员");
            badges|=1<<row.badge;
            boxes|=row.boxes;
            if(row.home)home++;
        }
        return home==packet.checkedIn;
    }

    void UpdateLobby(StationPlayer[] players,string message,int seed=0) {
        CloseVoice();
        shift=null;
        recoverUntil=0;
        HeldRecords=WaitingSeconds=0;
        if(Upcoming?.Seed!=seed) Upcoming=seed==0?null:StationLayout.Generate(seed);
        Roster=players;
        Layout=null;
        match=null;
        Notice=Clean(message,90,"");
        Phase=StationSessionPhase.Lobby;
    }

    static bool ValidRoster(StationPlayer[] players,string self) {
        if(string.IsNullOrEmpty(self) || players==null || players.Length<1 || players.Length>MaxPlayers) return false;
        var ids=new HashSet<string>(StringComparer.Ordinal);
        foreach(var player in players) {
            if(player==null || player.badge<0 || player.badge>MaxPlayers || string.IsNullOrEmpty(player.id) || player.id.Length>64 || !ids.Add(player.id))
                return false;
            player.name=Clean(player.name,16,"巡检员");
        }
        return ids.Contains(self);
    }

    static string Clean(string text,int length,string fallback) {
        if(string.IsNullOrWhiteSpace(text)) return fallback;
        var valid=new System.Text.StringBuilder(length);
        foreach(char c in text.Trim()) {
            if(!char.IsControl(c)) valid.Append(c);
            if(valid.Length==length) break;
        }
        if(valid.Length>0 && char.IsHighSurrogate(valid[valid.Length-1])) valid.Length--;
        return valid.Length==0?fallback:valid.ToString();
    }

    internal void Disconnect(string notice="") {
        if(ticket!=null)transport?.Leave();
        ticket=shift=null;
        recoverUntil=0;
        HeldRecords=WaitingSeconds=Attempts=0;
        endpoint=null;
        CloseVoice();
        VoiceAvailable=false;
        RetreatAvailable=false;
        CanVolunteer=false;
        CanCaution=false;
        PreviousResult=null;
        transport?.Dispose();
        transport=null;
        Phase=StationSessionPhase.Offline;
        Upcoming=null;
        LocalId=null;
        Roster=Array.Empty<StationPlayer>();
        Layout=null;
        match=null;
        Notice=notice;
    }

    public void Dispose() => Disconnect();
}
}
