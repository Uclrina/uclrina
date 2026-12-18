// Build in a private staging copy. Start a fresh process for each cold measurement.
using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using UnityEngine.Profiling;
using Debug=UnityEngine.Debug;

namespace ShiftInspection {
public class EntryTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Entry trial").AddComponent<EntryTrial>();
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=60;
        yield return null;
        var arguments=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(arguments,"-menuFrames");
        int count=index<0?150:int.Parse(arguments[index+1]);
        double longest=0;
        for(int i=0;i<count;i++){
            yield return null;
            longest=Math.Max(longest,Time.unscaledDeltaTime*1000);
        }
        long lobby=Profiler.GetTotalAllocatedMemoryLong();
        var clock=Stopwatch.StartNew();
        var plan=StationLayout.Generate(317493);
        var view=new Station3D(plan);
        var built=clock.Elapsed.TotalMilliseconds;
        view.SetPeers(new[]{new StationPlayer{id="p2",name="peer",tile=27,badge=2,lamp=true,condition=new StationCondition{san=100}}},"p1");
        view.SetWatch(new StationWatch{tick=8,voices=new int[7],beams=new int[7]});
        view.SetFacing(2);
        view.Explore(StationLayout.Exit,0,false,false,true);
        view.AnimatePeers(.016f);
        var eye=(Camera)typeof(Station3D).GetField("eye",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(view);
        eye.Render();
        var total=clock.Elapsed.TotalMilliseconds;
        var allocated=Profiler.GetTotalAllocatedMemoryLong();
        Debug.Log($"ENTRY wait={count} menuMax={longest:F2} lobby={lobby} build={built:F2} draw={total:F2} loaded={allocated}");
        var target=RenderTexture.active;
        RenderTexture.active=view.EyeVideo;
        var image=new Texture2D(view.EyeVideo.width,view.EyeVideo.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();
        RenderTexture.active=target;
        string file=System.IO.Path.Combine(Application.dataPath,"../entry"+count+".jpg");
        System.IO.File.WriteAllBytes(file,image.EncodeToJPG(95));
        Destroy(image);
        view.Dispose();
        yield return null;
        Debug.Log("ENTRY DONE");
        Application.Quit();
    }
}
}
