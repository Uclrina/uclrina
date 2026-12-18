using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using LastShift.Server;

const string usage="用法: dotnet run --project server -- [--bind IP] [--port 7777] [--seed 非零整数] [--rooms 1..32] [--tls 证书.pfx] [--udp on|off]";
if(args.Length==1 && args[0] is "--help" or "-h") {
    Console.WriteLine(usage);
    return 0;
}

var address=IPAddress.Loopback;
int port=7777;
int? fixedSeed=null;
bool owned=false, udp=true;
int rooms=1;
string? tls=null;
for(int i=0;i<args.Length;i+=2) {
    if(i+1==args.Length) return InvalidArguments();
    string value=args[i+1];
    switch(args[i]) {
        case "--bind" when IPAddress.TryParse(value,out var parsed):
            address=parsed;
            break;
        case "--port" when int.TryParse(value,out int parsedPort) && parsedPort is >=0 and <=65535:
            port=parsedPort;
            break;
        case "--rooms" when int.TryParse(value,out int count) && count is >=1 and <=32:
            rooms=count;
            break;
        case "--tls":
            tls=value;
            break;
        case "--udp" when value is "on" or "off":
            udp=value=="on";
            break;
        case "--owner" when value=="stdin" && Console.IsInputRedirected:
            owned=true;
            break;
        case "--seed" when int.TryParse(value,out int parsedSeed) && parsedSeed!=0:
            fixedSeed=parsedSeed;
            break;
        default:
            return InvalidArguments();
    }
}

if(rooms>1 && (port==0 || port+rooms-1>65535)) return InvalidArguments();
string? access=Environment.GetEnvironmentVariable("LASTSHIFT_ACCESS");
if(tls==null && !string.IsNullOrEmpty(access)) {
    Console.Error.WriteLine("已配置访问码，请同时提供 --tls 证书。");
    return 2;
}
if(tls!=null && (access==null || access.Length<16 || access.Length>128)) {
    Console.Error.WriteLine("TLS 模式需要 16–128 字符的 LASTSHIFT_ACCESS。");
    return 2;
}
using var stopping=new CancellationTokenSource();
// The owner closes this pipe on exit. EOF also handles an unexpected game shutdown.
if(owned) _=Task.Run(()=>{
    try { Console.ReadLine(); } catch(IOException) {}
    try { stopping.Cancel(); } catch(ObjectDisposedException) {}
});
Console.CancelKeyPress+=(_,eventArgs)=>{
    eventArgs.Cancel=true;
    stopping.Cancel();
};
using var termination=OperatingSystem.IsWindows()?null:PosixSignalRegistration.Create(PosixSignal.SIGTERM,context=>{
    context.Cancel=true;
    stopping.Cancel();
});

try {
    using var certificate=tls==null?null:X509CertificateLoader.LoadPkcs12FromFile(tls,
        Environment.GetEnvironmentVariable("LASTSHIFT_PFX_PASSWORD"),OperatingSystem.IsWindows()?X509KeyStorageFlags.DefaultKeySet:X509KeyStorageFlags.EphemeralKeySet);
    if(certificate!=null) {
        if(!certificate.HasPrivateKey || certificate.NotAfter<=DateTime.Now || certificate.NotBefore>DateTime.Now)
            throw new CryptographicException("证书无效。");
        Console.WriteLine($"TLS SHA256 {certificate.GetCertHashString(HashAlgorithmName.SHA256)}");
    }
    async Task Listen(int offset) {
        try {
            await new StationServer(fixedSeed,stopping.Token,certificate,tls==null?null:access,udp && tls==null)
                .RunAsync(address,port+offset);
        } finally { stopping.Cancel(); }
    }
    await Task.WhenAll(Enumerable.Range(0,rooms).Select(Listen));
    return 0;
} catch(Exception e) when(e is CryptographicException or IOException or UnauthorizedAccessException) {
    Console.Error.WriteLine("无法加载有效的 TLS 证书及私钥。");
    return 1;
} catch(SocketException exception) {
    Console.Error.WriteLine($"无法监听 {new IPEndPoint(address,port)} ({exception.SocketErrorCode})");
    return 1;
}

int InvalidArguments() {
    Console.Error.WriteLine(usage);
    return 2;
}
