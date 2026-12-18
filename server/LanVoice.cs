using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using ShiftInspection;

namespace LastShift.Server;

// Trusted LAN only. No UDP socket is created by the TLS listener.
// Random per-connection route, exact TCP source IP, expiring return path.
// Ping/echo never amplifies packets. Server sends audio only after the
// client has echoed confirmation of a working downstream path.
internal sealed class LanVoice : IDisposable {
    readonly Socket socket;
    readonly ConcurrentDictionary<Guid,Route> routes=new();

    internal LanVoice(IPEndPoint endpoint) {
        socket=new Socket(endpoint.AddressFamily,SocketType.Dgram,ProtocolType.Udp);
        try {
            if(endpoint.Address.Equals(IPAddress.IPv6Any)) socket.DualMode=true;
            socket.Bind(endpoint);
            socket.Blocking=false;
        } catch { socket.Dispose(); throw; }
    }

    internal Route Register(Peer peer,StationRoom room,IPAddress address) {
        var id=new Guid(RandomNumberGenerator.GetBytes(16));
        return routes[id]=new Route(this,peer,room,address,id);
    }

    internal sealed class Route(LanVoice hub,Peer peer,StationRoom room,IPAddress address,Guid id) : IDisposable {
        internal string Key=>Convert.ToBase64String(id.ToByteArray());
        IPEndPoint? target;
        long expires;
        readonly byte[] outbound=new byte[16+7+StationFrames.MaxOpus];
        internal void Receive(IPEndPoint source,Span<byte> packet) {
            if(!address.Equals(source.Address)) return;
            if(packet.Length==17) {
                if(packet[16]==1) {
                    Volatile.Write(ref target,source);
                    Interlocked.Exchange(ref expires,Environment.TickCount64+3200);
                }
                hub.socket.SendTo(packet,SocketFlags.None,source);
            } else if(source.Equals(Volatile.Read(ref target)) && Environment.TickCount64<Interlocked.Read(ref expires) &&
                packet.Length>=24 && packet.Length<=23+StationFrames.MaxOpus &&
                packet[16]==StationFrames.Prefix && packet[19]==StationFrames.Voice &&
                (packet[17]|packet[18]<<8)==packet.Length-19)
                room.RelayVoice(peer,packet[16..].ToArray());
        }

        internal bool TrySend(byte[] frame) {
            var to=Volatile.Read(ref target);
            if(to==null || Environment.TickCount64>=Interlocked.Read(ref expires)) return false;
            id.TryWriteBytes(outbound);
            frame.CopyTo(outbound,16);
            try { hub.socket.SendTo(outbound,0,frame.Length+16,SocketFlags.None,to); return true; }
            catch(SocketException) { return false; }
        }
        public void Dispose()=>hub.routes.TryRemove(id,out _);
    }

    internal async Task Run(CancellationToken token) {
        byte[] buffer=new byte[512];
        EndPoint any=socket.AddressFamily==AddressFamily.InterNetwork?
            new IPEndPoint(IPAddress.Any,0):new IPEndPoint(IPAddress.IPv6Any,0);
        while(!token.IsCancellationRequested) {
            try {
                var packet=await socket.ReceiveFromAsync(buffer.AsMemory(),SocketFlags.None,any,token);
                if(packet.ReceivedBytes>=17 && routes.TryGetValue(new Guid(buffer.AsSpan(0,16)),out var route))
                    route.Receive((IPEndPoint)packet.RemoteEndPoint,buffer.AsSpan(0,packet.ReceivedBytes));
            } catch(SocketException) { /* Datagram loss is allowed. */ }
            catch(OperationCanceledException) when(token.IsCancellationRequested) { return; }
        }
    }
    public void Dispose()=>socket.Dispose();
}
