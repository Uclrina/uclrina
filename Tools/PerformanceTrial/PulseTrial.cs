using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Unity.Collections;
using UnityEngine;

namespace ShiftInspection {
// Isolated player. Capture Unity's mixer with controlled snapshots.
public class PulseTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Radio check").AddComponent<PulseTrial>();
    static T Read<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
    IEnumerator Start(){
        Time.captureFramerate=30;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=30;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        var args=Environment.GetCommandLineArgs();
        string stem=Path.ChangeExtension(args[Array.IndexOf(args,"-logFile")+1],null);
        if(!AudioRenderer.Start())throw new Exception("Audio renderer unavailable");
        using var view=new Station3D(StationLayout.Generate(317493));
        var f=new StationPlayer{id="f",badge=1,tile=16,condition=new StationCondition{san=96}};
        var d=new StationPlayer{id="d",badge=2,tile=40,condition=new StationCondition{san=100}};
        var team=new[]{f,d};
        var pulse=Read<AudioSource>(view,"heartbeat");
        var reply=Read<AudioSource[]>(view,"hardwareVoices")[1];
        var beds=Read<AudioSource[]>(view,"beds");
        using var pcm=new BinaryWriter(File.Create(stem+".pcm"));
        using var table=new StreamWriter(stem+".csv");
        int cursor=0;
        for(int frame=0;frame<480;frame++){
            if(frame==0 || frame==120)foreach(var bed in beds)bed.mute=frame==0;
            f.signal=(frame==10 || frame==85 || frame==332)?NightWatch.Wait:frame==47?NightWatch.Proceed:0;
            f.retreat=frame==85 || frame==332;
            f.condition.straining=frame>=158 && frame<380;
            f.condition.san=frame>=380?16+(frame-380)/5:Mathf.Clamp(100-(frame-158)/2,16,100);
            view.SetPeers(team,f.id);
            if(frame==280)Read<AudioSource>(view,"annunciator").Play();
            view.Explore(f.tile,0,false,false,true,false,f.condition.san);
            view.AnimatePeers(1f/30);
            if(f.retreat && reply.clip?.name!="FoleyRetreat")throw new Exception("Retreat routed as stop");
            if(frame==283 && pulse.volume>.065f)throw new Exception("Alert masked by pulse");
            if(frame==337 && pulse.volume>.07f)throw new Exception("Retreat masked by pulse");
            if(frame==252 && pulse.volume<.105f)throw new Exception("No heartbeat");
            if(frame==389 && pulse.volume>.001f)throw new Exception("Stale pulse");
            int n=AudioRenderer.GetSampleCountForCaptureFrame();
            table.WriteLine(FormattableString.Invariant($"{frame},{cursor},{pulse.volume:F5},{pulse.pitch:F5},{reply.volume:F5}"));
            if(n>0) {
                using var data=new NativeArray<float>(2*n,Allocator.Temp);
                if(!AudioRenderer.Render(data))throw new Exception("Audio render failed");
                for(int j=0;j<data.Length;j++)pcm.Write(data[j]);
                cursor+=n;
            }
            yield return null;
        }
        AudioRenderer.Stop();
        table.Flush();pcm.Flush();
        Debug.Log($"PULSE PASS samples={cursor} rate={AudioSettings.outputSampleRate}");
        Application.Quit();
    }
}
}
