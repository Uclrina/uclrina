using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using UnityEngine;

namespace ShiftInspection {
// Only a user-initiated host owns this process. Dedicated servers use StationSession directly.
internal sealed class StationHost : IDisposable {
    static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath),"Server");
    static string Runtime => Path.Combine(Folder,"Runtime","dotnet.exe");
    static string Server => Path.Combine(Folder,"LastShift.Server.dll");
    internal bool Available => File.Exists(Runtime) && File.Exists(Server);
    internal bool Starting => handshake!=null;
    internal bool Active => process!=null;
    Process process;
    Task<string> handshake;
    double deadline;
    string host,port,name;

    internal void Start(StationSession session,string address,string portText,string callSign,double now) {
        if(Active || !Available || session.Phase!=StationSessionPhase.Offline) return;
        if(address.Contains(":") || !StationAddress.TryRead(address,portText,out var target,out _) ||
           target.Address.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork) {
            session.Disconnect("建房请填写本机 IPv4 和有效端口。");
            return;
        }
        host=target.Address.ToString();
        port=target.Port.ToString();
        name=callSign;
        try {
            process=Process.Start(new ProcessStartInfo {
                FileName=Runtime,WorkingDirectory=Folder,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                Arguments="LastShift.Server.dll --bind "+host+" --port "+port+" --owner stdin"
            });
            process.BeginErrorReadLine();
            handshake=process.StandardOutput.ReadLineAsync();
            deadline=now+12;
        } catch(Exception) {
            Dispose();
            session.Disconnect("未能启动房间，请检查 Server 文件夹。");
        }
    }

    internal void Tick(StationSession session,double now) {
        if(process==null) return;
        if(Starting) {
            if(!handshake.IsCompleted && now<deadline) return;
            if(handshake.Status!=TaskStatus.RanToCompletion || handshake.Result!="LISTENING "+host+":"+port) {
                Dispose();
                session.Disconnect("开房失败，请检查本机 IP 或更换端口。");
                return;
            }
            handshake=null;
            // Drain the server log while the owner is playing.
            _=Drain(process.StandardOutput);
            session.Join(host,port,name,now);
        }
        if(session.Phase==StationSessionPhase.Offline) Dispose();
    }

    static async Task Drain(StreamReader log) {
        try { while(await log.ReadLineAsync().ConfigureAwait(false)!=null) {} }
        catch(IOException) {} catch(ObjectDisposedException) {}
    }

    public void Dispose() {
        handshake=null;
        var running=process;
        process=null;
        if(running==null) return;
        try {
            running.StandardInput.Close();
            if(!running.WaitForExit(800)) running.Kill();
        } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
        finally { running.Dispose(); }
    }
}
}
