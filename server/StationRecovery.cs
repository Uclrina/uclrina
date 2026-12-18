namespace LastShift.Server;

internal sealed partial class StationRoom {
    const int Grace=20;
    sealed record Seat(Player Player,double Until);
    readonly Dictionary<string,Seat> away=new(StringComparer.Ordinal);

    // All operations share the room lock. Only the owning socket ever
    // receives its ticket. Neither nicknames nor badge numbers reclaim seats.
    void Welcome(Peer peer,Player player) =>
        peer.Send(Wire.Encode(new {type="welcome",version=Wire.Version,canStride=true,compact=peer.Compact,udp=peer.Route?.Key,crewAudio=true,canRetreat=true,canVolunteer=true,canCaution=true,
            id=player.Id,ticket=player.Ticket,players=Roster()}));

    static void ReleaseControls(Round current,Player p) {
        current.Watch.Leave(p);
        p.Comms=p.Panel=p.Reading=p.Link=p.Signal=p.SignalUntil=0;
        p.Radio=false;
        if(p.Condition.Lost)p.Condition.Support(false,0,Now);
    }

    int AbsentMask() {
        int mask=0;
        foreach(var seat in away.Values)mask|=1<<seat.Player.Badge;
        return mask;
    }

    bool CanWait()=>away.Count+members.Count>=MinPlayers && members.Values.All(p=>p.Ticket!=null);

    bool ExpireSeats() {
        if(away.Count==0)return false;
        double now=Now;
        int original=away.Count;
        foreach(var pair in away)if(pair.Value.Until<=now)away.Remove(pair.Key);
        if(original==away.Count)return false;
        if(round?.WaitingSince!=null && !CanWait())
            ReturnToLobby("等候超时，队伍人数不足。已返回大厅。");
        return true;
    }

    void Hold(Round current,bool force=false) {
        int seconds=(int)Math.Ceiling(away.Values.Max(a=>a.Until)-Now);
        seconds=Math.Clamp(seconds,1,Grace);
        if(!force && seconds==current.LastCountdown)return;
        current.LastCountdown=seconds;
        Broadcast(Wire.Encode(new {type="hold",seconds,seed=current.Layout.Seed,shift=current.Shift,
            records=current.Records,absent=AbsentMask()}));
    }

    bool Resume(Peer peer,string? ticket,string? shift) {
        Player? player=null;
        if(round!=null && !round.Finished && shift==round.Shift && ticket?.Length==48) {
            if(away.Remove(ticket,out var seat))player=seat.Player;
            else {
                // A broken path may still look connected to the server.
                // Detach it first so its eventual Leave cannot evict the new link.
                var old=members.FirstOrDefault(kv=>kv.Value.Ticket==ticket);
                if(old.Key!=null) {
                    members.Remove(old.Key);
                    old.Key.Retire();
                    player=old.Value;
                    ReleaseControls(round,player);
                    PublishListeners();
                }
            }
        }
        if(player==null || round==null) {
            peer.Error("原班次已经结束或席位已释放，请重新加入。");
            return false;
        }
        members.Add(peer,player);
        round.Frames.Reset();
        Welcome(peer,player);
        if(round.WaitingSince is double began) {
            if(members.Count<MinPlayers) {
                Hold(round,true);
                return true;
            }
            double pause=Now-began;
            round.Paused+=pause;
            foreach(var p in members.Values)p.Condition.DelayClocks(pause);
            foreach(var reserved in away.Values)reserved.Player.Condition.DelayClocks(pause);
            round.WaitingSince=null;
            round.LastCountdown=-1;
            Broadcast(Snapshot("start",round));
        } else peer.Send(Snapshot("start",round));
        PublishState(round);
        return true;
    }
}
