using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Unity.Collections;
using UnityEngine;
namespace ShiftInspection {
public class FoleyTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Field recorder").AddComponent<FoleyTrial>();
    static T Get<T>(object target,string key)=>(T)target.GetType().GetField(key,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    IEnumerator Start(){
        Time.captureFramerate=30;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        var args=Environment.GetCommandLineArgs();
        string stem=Path.ChangeExtension(args[Array.IndexOf(args,"-logFile")+1],null);
        if(!AudioRenderer.Start())throw new Exception("Audio renderer unavailable");
        var plan=StationLayout.Generate(317493);
        using var s=new Station3D(plan);
        var local=new StationPlayer{id="field",badge=1,condition=new StationCondition{san=100}};
        var desk=new StationPlayer{id="desk",badge=2,tile=StationLayout.SecurityConsole,condition=new StationCondition{san=100}};
        var crew=new[]{local,desk};
        var sounds=Get<AudioSource[]>(s,"hardwareVoices");
        using var pcm=new BinaryWriter(File.Create(stem+".pcm"));
        using var csv=new StreamWriter(stem+".csv");
        int written=0;
        bool ok=true;
        Debug.Log($"FOLEY START {AudioSettings.outputSampleRate} {AudioSettings.speakerMode}");
        var music=Get<AudioSource[]>(s,"beds");
        for(int i=0;i<10;i++){
            int bay=i>=4 && i<=6?i-4:i==7?1:-1;
            bool monitor=i==1 || i==7;
            local.signal=local.panel=local.reading=0;
            local.tile=bay<0?15:plan.Relays[bay];
            string id=monitor?desk.id:local.id;
            foreach(var bed in music)bed.mute=i<9;
            s.SetPeers(crew,id);
            s.SnapPlayerPosition();
            int begin=written;
            float level=0;
            var ch=Get<AudioSource>(s,"annunciator");
            ch.mute=i==8;
            for(int k=0;k<31;k++) {
                if(k==5) {
                    if(i==0)s.BoostLamp();
                    else if(bay>=0){local.panel=bay+1;local.reading=bay==2?2:0;}
                    else if(i==8 || i==9){ch.Play();local.signal=NightWatch.Wait;}
                    else local.signal=i;
                    s.SetPeers(crew,id);
                }
                if(k==10 && bay>=0) {
                    local.reading=bay==2?30:8;
                    s.SetPeers(crew,id);
                }
                s.Explore(monitor?desk.tile:local.tile,Mathf.Max(0,bay),monitor,false,false);
                s.AnimatePeers(1f/30);
                if(k==6)level=Get<float>(s,"contactMix");
                int n=AudioRenderer.GetSampleCountForCaptureFrame();
                if(n>0) {
                    using var buffer=new NativeArray<float>(n*2,Allocator.Temp);
                    if(!AudioRenderer.Render(buffer))throw new Exception("Audio render failed");
                    for(int j=0;j<buffer.Length;j++)pcm.Write(buffer[j]);
                    written+=n;
                }
                yield return null;
            }
            var clip=sounds[i==0?0:bay>=0?2:1].clip;
            if(i<7)ok&=clip && clip.name=="Foley"+new[]{"Snap","Desk","Wait","Go","Throw","Valve","Latch"}[i];
            if(i==8)ok&=level<.25f;
            csv.WriteLine($"{i},{begin},{written}");
            Debug.Log($"Foley {i} {clip?.name} mix={level:F2} n={written-begin}");
            pcm.Flush();csv.Flush();
        }
        AudioRenderer.Stop();
        Debug.Log(ok?"FOLEY PASS":"FOLEY FAILED");
        Application.Quit(ok?0:3);
    }
}
}
