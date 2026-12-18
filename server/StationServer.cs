using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Net.Sockets;
using System.Text.Json;

namespace LastShift.Server;

internal sealed class StationServer(int? fixedSeed,CancellationToken stopping,X509Certificate2? certificate,string? access,bool udp) {
    const int MaxConnections=32;

    internal async Task RunAsync(IPAddress address,int port) {
        using var shutdown=CancellationTokenSource.CreateLinkedTokenSource(stopping);
        var room=new StationRoom(fixedSeed,shutdown.Token);
        var listener=new TcpListener(address,port);
        if(address.Equals(IPAddress.IPv6Any)) listener.Server.DualMode=true;
        var connections=new List<Task>();
        listener.Start(MaxConnections);
        using var lan=udp?OpenLan((IPEndPoint)listener.LocalEndpoint):null;
        var receiving=lan?.Run(shutdown.Token)??Task.CompletedTask;
        Console.WriteLine($"LISTENING {listener.LocalEndpoint}");
        try {
            while(!stopping.IsCancellationRequested) {
                var client=await listener.AcceptTcpClientAsync(stopping);
                connections.RemoveAll(task=>task.IsCompleted);
                if(connections.Count>=MaxConnections) {
                    client.Dispose();
                    continue;
                }
                connections.Add(ServeAsync(client,room,lan,shutdown.Token));
            }
        } catch(OperationCanceledException) when(stopping.IsCancellationRequested) {
        } finally {
            listener.Stop();
            shutdown.Cancel();
            await Task.WhenAll(connections.Append(receiving));
        }
    }

    static LanVoice? OpenLan(IPEndPoint endpoint) {
        try { return new LanVoice(endpoint); }
        catch(SocketException) { Console.Error.WriteLine("UDP 不可用，语音使用 TCP。"); return null; }
    }

    async Task ServeAsync(TcpClient client,StationRoom room,LanVoice? lan,CancellationToken stopping) {
        using(client) {
            try {
                Stream stream=client.GetStream();
                using var tls=certificate==null?null:new SslStream(stream,false);
                if(tls!=null) {
                    using var limit=CancellationTokenSource.CreateLinkedTokenSource(stopping);
                    limit.CancelAfter(TimeSpan.FromSeconds(8));
                    await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions {
                        ServerCertificate=certificate,
                        EnabledSslProtocols=SslProtocols.Tls12|SslProtocols.Tls13
                    },limit.Token);
                    stream=tls;
                }
                using var peer=new Peer(client,stream,stopping);
                var writer=peer.WriteAsync();
                try {
                    var reader=new FrameReader(peer.Stream);
                    using(var hello=await ReadWithin(reader,peer.Cancellation,8,"服务器等待握手超时。")) {
                        if(hello==null) return;
                        var request=hello.RootElement;
                        if(Wire.Text(request,"type")!="hello" || !Wire.Integer(request,"version",out int version) ||
                            version!=Wire.Version) {
                            peer.Error("客户端协议版本不兼容。");
                            return;
                        }
                        if(access!=null && !CryptographicOperations.FixedTimeEquals(
                            Encoding.UTF8.GetBytes(access),Encoding.UTF8.GetBytes(Wire.Text(request,"access")??""))) {
                            peer.Error("房间访问码不正确。");
                            return;
                        }
                        peer.Compact=Wire.Boolean(request,"compact",out bool compact) && compact;
                        if(lan!=null && Wire.Boolean(request,"datagrams",out bool wanted) && wanted)
                            peer.Route=lan.Register(peer,room,((IPEndPoint)client.Client.RemoteEndPoint!).Address);
                        if(!room.Enter(peer,Wire.Text(request,"name"),
                            Wire.Boolean(request,"canResume",out var resume) && resume,
                            Wire.Text(request,"ticket"),Wire.Text(request,"shift"))) return;
                    }

                    long window=Environment.TickCount64;
                    int count=0;
                    while(!peer.Cancellation.IsCancellationRequested) {
                        using var message=await ReadWithin(reader,peer.Cancellation,30,"连接长时间无消息。");
                        if(Environment.TickCount64-window>=1000) { window=Environment.TickCount64; count=0; }
                        if(++count>120) throw new ProtocolException("请求过于频繁。");
                        if(reader.Sound is {} sound) { room.RelayVoice(peer,sound); continue; }
                        if(message==null) break;
                        if(Wire.Text(message.RootElement,"type")=="leave") {
                            room.Leave(peer,true);
                            break;
                        }
                        room.Handle(peer,message.RootElement);
                    }
                } catch(ProtocolException ex) {
                    peer.Error(ex.Message);
                } finally {
                    room.Leave(peer);
                    peer.Complete();
                    await writer;
                }
            } catch(Exception ex) when(ex is AuthenticationException or IOException or SocketException or OperationCanceledException) {
                // The connection ended. The room already removed its player.
            } catch(Exception ex) {
                Console.Error.WriteLine($"客户端连接处理失败 ({ex.GetType().Name})");
            }
        }
    }

    static async ValueTask<JsonDocument?> ReadWithin(FrameReader reader,CancellationToken stopped,int seconds,string reason) {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stopped);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        try {
            return await reader.ReadAsync(timeout.Token);
        } catch(OperationCanceledException) when(!stopped.IsCancellationRequested) {
            throw new ProtocolException(reason);
        }
    }
}
