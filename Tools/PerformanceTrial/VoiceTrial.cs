// Two real StationSessions, one Unity mixer, one local TCP server. No microphone.
using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using Unity.Collections;
namespace ShiftInspection {
public class VoiceTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod] static void Boot()=>new GameObject("Voice rehearsal").AddComponent<VoiceTrial>();
    readonly StationSession a=new StationSession(),b=new StationSession();
    static double Now=>Time.realtimeSinceStartupAsDouble;
    void Check(bool value,string label) {
        if(value)return;
        Debug.LogError("Voice check failed "+label);
        Application.Quit(4);
        throw new Exception(label);
    }
    void Pump() {
        a.Tick(Now); b.Tick(Now);
        Check(a.Phase!=StationSessionPhase.Offline && b.Phase!=StationSessionPhase.Offline,a.Notice+" / "+b.Notice);
    }
    IEnumerator Start() {
        string Arg(string key)=>Environment.GetCommandLineArgs().SkipWhile(x=>x!=key).Skip(1).First();
        string log=Arg("-logFile");
        string port=Arg("-tcp");
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=25;
        Time.captureFramerate=25;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        a.Join("127.0.0.1",port,"source",Now);
        b.Join("127.0.0.1",port,"listener",Now);
        double deadline=Now+18;
        while(a.Roster.Length<2 || b.Roster.Length<2) {
            Pump();Check(Now<deadline,"lobby");yield return null;
        }
        Check(a.VoiceAvailable && b.VoiceAvailable,"missing capability");
        a.Send(new StationMessage{type="ready",ready=true});
        b.Send(new StationMessage{type="ready",ready=true});
        while(a.Match==null || b.Match==null) { Pump();Check(Now<deadline,"start");yield return null; }
        Check(!a.Talk(new float[640]),"default closed");
        a.Listen(2);b.Listen(1);
        while(!a.HasAudience || !b.HasAudience) { Pump();Check(Now<deadline,"subscription");yield return null; }
        var speech=new StationSpeech();
        var mono=new float[CrewAudio.Samples];
        var stereo=new float[mono.Length*6];
        var source=AudioClip.Create("Synthetic microphone",48000,2,48000,false);
        int position=0;
        var codec=new CrewAudio();
        float[] test=new float[mono.Length];
        double energy=0,noise=0;
        for(int i=0;i<80;i++){
            for(int j=0;j<mono.Length;j++)mono[j]=.22f*Mathf.Sin((i*mono.Length+j)*.135f);
            Check(codec.Decode(codec.Encode(mono),test),"codec");
            for(int j=0;j<mono.Length;j++){energy+=mono[j]*mono[j];noise+=test[j]*test[j];}
        }
        Debug.Log($"OPUS 40ms RMS gain={10*Math.Log10(noise/energy):F2} dB");
        Check(noise/energy>.1 && noise/energy<2 && !codec.Decode(new byte[7],test),"Opus gain and framing");
        Check(AudioRenderer.Start(),"audio capture");
        yield return null;
        int rate=AudioSettings.outputSampleRate;
        int seen=-1,total=0,blocks=0,triggered=0;
        Debug.Log($"STREAM rate={rate} channels={AudioSettings.speakerMode}");
        using(var raw=new BinaryWriter(File.Create(Path.ChangeExtension(log,"pcm")))) {
            for(int f=0;f<290;f+=2) {
                if(f==216) b.Listen(0);
                if(f<250) {
                    int m=(f-30)/2;
                    for(int j=0;j<mono.Length;j++) {
                        float t=(m*640+j)/16000f;
                        float f0=m<0 || (f>=180 && f<=196) || f>=240?950:m<30?220:m<60?330:m<90?440:550;
                        float x=.28f*Mathf.Sin(2*Mathf.PI*f0*t);
                        for(int k=0;k<6;k++)stereo[j*6+k]=x;
                    }
                    Check(source.SetData(stereo,position),"synthetic data");
                    position=(position+stereo.Length/2)%source.samples;
                    bool held=(f>=28 && f<180) || (f>=196 && f<240);
                    int level=speech.Capture(source,position,Now,m>=60 || m<0,held?a:null);
                    if(m>=0 && m<60)Check(level==0,"monitor triggered");
                    if(m>=60 && held && level>0)triggered++;
                    Check(speech.Transmitting==held,"push to talk edge");
                    blocks++;
                }
                Pump();
                if(seen<0 && b.Speaking(a.LocalPlayer.badge,Now))seen=f;
                int n=AudioRenderer.GetSampleCountForCaptureFrame();
                if(n>0) {
                    using var buf=new NativeArray<float>(2*n,Allocator.Temp);
                    Check(AudioRenderer.Render(buf),"capture");
                    for(int j=0;j<buf.Length;j++)raw.Write(buf[j]);
                    total+=n;
                }
                yield return null;
            }
        }
        AudioRenderer.Stop();
        speech.Stop();
        Destroy(source);
        Debug.Log($"VOICE MIX samples={total} blocks={blocks} first={seen} localLevels={triggered}");
        Check(total>rate*5 && seen>=30 && seen<45 && triggered>0 && !a.HasAudience && b.VoiceMode==0,"delivery");
        b.Dispose();
        while(a.Phase!=StationSessionPhase.Lobby){ a.Tick(Now); Check(Now<deadline,"reset"); yield return null; }
        Check(a.VoiceMode==0 && a.Listeners==0,"voice not closed");
        a.Dispose();
        yield return null;
        Check(!FindAnyObjectByType<StationVoiceOutput>(),"receiver leak");
        Debug.Log("VOICE PASS");
        Application.Quit();
    }
}
}

