using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ShiftInspection {
// All stream I/O (including TLS) is off the Unity thread. Only Pump calls
// game code. There is one writer, so a partial write never splices frames.
internal sealed class StationTcpTransport : IDisposable {
    internal const int MaxFrameBytes=StationFrames.Limit;
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    readonly ConcurrentQueue<byte[]> outbound=new ConcurrentQueue<byte[]>();
    readonly ConcurrentQueue<object> inbound=new ConcurrentQueue<object>();
    readonly SemaphoreSlim wake=new SemaphoreSlim(0);
    readonly SnapshotReader snapshots=new SnapshotReader();
    readonly string pin=(Environment.GetEnvironmentVariable("LASTSHIFT_PIN")??"").Trim().Replace(":","");
    internal string Access=>pin.Length==0?null:Environment.GetEnvironmentVariable("LASTSHIFT_ACCESS");
    internal bool AllowUdp=>pin.Length==0 && Environment.GetEnvironmentVariable("LASTSHIFT_TCP_ONLY")!="1";
    TcpClient client;
    IPEndPoint endpoint;
    Socket udp;
    byte[] token;
    readonly byte[] datagram=new byte[512];
    double pingAt,receivedAt=-10;
    int sequence;
    byte[] exitFrame;
    volatile bool connected,closed,leaving,invalid;
    volatile string failure;
    internal bool Connected=>connected && !closed;
    internal bool CanTalk=>Connected && outbound.Count<3;
    internal string Failure=>failure;
    internal bool InvalidFrame=>invalid;

    internal void Begin(IPAddress address,int port) {
        endpoint=new IPEndPoint(address,port);
        if((!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LASTSHIFT_ACCESS")) && pin.Length==0) ||
            (pin.Length!=0 && (pin.Length!=64 || string.IsNullOrEmpty(Access)))) {
            failure="加密连接需要完整的证书 SHA256 指纹和访问码。";
            return;
        }
        client=new TcpClient(address.AddressFamily){NoDelay=true};
        _=Task.Run(Run);
    }

    async Task Run() {
        try {
            await client.ConnectAsync(endpoint.Address,endpoint.Port).ConfigureAwait(false);
            Stream stream=client.GetStream();
            if(pin.Length!=0) {
                var tls=new SslStream(stream,false,(_,cert,chain,errors)=>{
                    if(cert==null) return false;
                    using(var hash=SHA256.Create()) {
                        string found=BitConverter.ToString(hash.ComputeHash(cert.GetRawCertData())).Replace("-","");
                        using(var x=new System.Security.Cryptography.X509Certificates.X509Certificate2(cert)) {
                            return DateTime.Now>=x.NotBefore && DateTime.Now<=x.NotAfter &&
                                string.Equals(found,pin,StringComparison.OrdinalIgnoreCase);
                        }
                    }
                });
                stream=tls;
                await tls.AuthenticateAsClientAsync(endpoint.Address.ToString()).ConfigureAwait(false);
            }
            using(stream) {
                connected=true;
                var read=Read(stream);
                var write=Write(stream);
                var ended=await Task.WhenAny(read,write).ConfigureAwait(false);
                try { await ended.ConfigureAwait(false); }
                finally {
                    client.Close();
                    wake.Release();
                    var other=ended==read?write:read;
                    _=other.ContinueWith(t=>{_=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
                }
            }
        } catch(Exception ex) {
            invalid=ex is InvalidDataException || ex is DecoderFallbackException || ex is AuthenticationException;
            failure=invalid?"证书校验或网络数据验证失败。":connected?"与服务器的连接已中断。":"连接失败，请检查地址、端口和加密配置。";
        } finally {
            connected=false;
            client.Close();
            wake.Release();
            if(failure==null) failure="服务器已断开连接。";
        }
    }

    async Task Write(Stream stream) {
        while(!closed && connected) {
            await wake.WaitAsync().ConfigureAwait(false);
            if(!outbound.TryDequeue(out var frame)) continue;
            await stream.WriteAsync(frame,0,frame.Length).ConfigureAwait(false);
            if(frame==exitFrame) return;
        }
    }

    async Task Read(Stream stream) {
        var buffer=new byte[8192];
        var frame=new byte[MaxFrameBytes];
        int used=0,expected=0;
        while(!closed) {
            int count=await stream.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false);
            if(count==0) return;
            for(int i=0;i<count;i++) {
                if(used>=frame.Length) throw new InvalidDataException();
                frame[used++]=buffer[i];
                object item;
                if(frame[0]==StationFrames.Prefix) {
                    if(used==3) {
                        expected=3+StationFrames.U16(frame,1);
                        if(expected<6 || expected>frame.Length) throw new InvalidDataException();
                    }
                    if(used!=expected) continue;
                    if(frame[3]==StationFrames.Voice) {
                        if(used<8 || used>7+StationFrames.MaxOpus) throw new InvalidDataException();
                        byte[] sound=new byte[used];
                        Buffer.BlockCopy(frame,0,sound,0,used);
                        item=sound;
                    } else {
                        var state=snapshots.Read(frame,used);
                        item=Utf8.GetString(state.Array,0,state.Count);
                    }
                } else {
                    if(buffer[i]!=10) continue;
                    if(used==1) { used=0; continue; }
                    item=Utf8.GetString(frame,0,used-1);
                }
                used=expected=0;
                int waiting=inbound.Count;
                if(waiting>256) throw new InvalidDataException();
                if(waiting<64 || !(item is byte[])) inbound.Enqueue(item);
            }
        }
    }

    bool Queue(byte[] frame) {
        if(!Connected || leaving || outbound.Count>=32 || frame.Length>MaxFrameBytes) return false;
        outbound.Enqueue(frame);
        wake.Release();
        return true;
    }
    internal bool Enqueue(string message)=>Queue(Utf8.GetBytes(message+"\n"));

    internal void OpenUdp(string key) {
        if(!AllowUdp || string.IsNullOrEmpty(key)) return;
        try {
            token=Convert.FromBase64String(key);
            if(token.Length!=16) return;
            udp=new Socket(endpoint.AddressFamily,SocketType.Dgram,ProtocolType.Udp);
            udp.Connect(endpoint);
            udp.Blocking=false;
        } catch(FormatException) { token=null; }
        catch(SocketException) { udp?.Close(); udp=null; }
    }

    bool Datagram(byte[] frame,int size) {
        try { return udp.Send(frame,0,size,SocketFlags.None)==size; }
        catch(SocketException) { return false; }
    }

    internal bool SendVoice(byte[] data,double now) {
        StationFrames.Put(data,5,++sequence);
        if(udp!=null && now-receivedAt<2.5) {
            Buffer.BlockCopy(token,0,datagram,0,16);
            Buffer.BlockCopy(data,0,datagram,16,data.Length);
            if(Datagram(datagram,data.Length+16)) return true;
        }
        return Queue(data);
    }

    internal void Pump(double now,Action<string> control,Action<byte[]> sound) {
        for(int i=0;!closed && !leaving && i<256 && inbound.TryDequeue(out var item);i++) {
            if(item is string text) control(text);
            else sound((byte[])item);
        }
        if(udp==null || closed || leaving) return;
        if(now>=pingAt) {
            Buffer.BlockCopy(token,0,datagram,0,16);
            datagram[16]=(byte)(now-receivedAt<2.5?1:0);
            Datagram(datagram,17);
            pingAt=now+1;
        }
        try {
            for(int i=0;i<64 && udp.Poll(0,SelectMode.SelectRead);i++) {
                int n=udp.Receive(datagram);
                if(n<17) continue;
                bool authenticated=true;
                for(int j=0;j<16;j++) authenticated &= token[j]==datagram[j];
                if(!authenticated) continue;
                if(n==17) {
                    if(datagram[16]==0) {
                        datagram[16]=1;
                        Datagram(datagram,17);
                    }
                    receivedAt=now;
                } else if(n>=24 && n<=23+StationFrames.MaxOpus && datagram[16]==StationFrames.Prefix &&
                    datagram[19]==StationFrames.Voice && StationFrames.U16(datagram,17)==n-19) {
                    byte[] data=new byte[n-16];
                    Buffer.BlockCopy(datagram,16,data,0,data.Length);
                    sound(data);
                }
            }
        } catch(SocketException) { receivedAt=-10; }
    }

    internal void Leave() {
        if(!Connected) return;
        while(outbound.TryDequeue(out _)) {}
        leaving=true;
        exitFrame=Utf8.GetBytes("{\"type\":\"leave\"}\n");
        outbound.Enqueue(exitFrame);
        wake.Release();
    }

    public void Dispose() {
        udp?.Close(); udp=null;
        if(leaving) {
            // Give the ordered leave a short chance to flush before aborting.
            _=Task.Delay(500).ContinueWith(_=>{closed=true;client?.Close();wake.Release();});
        } else {
            closed=true;
            client?.Close();
            wake.Release();
        }
    }
}
}
