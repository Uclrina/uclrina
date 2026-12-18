using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Debug=UnityEngine.Debug;
namespace ShiftInspection {
public class Bench:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Bench").AddComponent<Bench>();
    static int Count<T>() where T:UnityEngine.Object =>Resources.FindObjectsOfTypeAll<T>().Length;
    static long Ms()=>Stopwatch.GetTimestamp();
    static double TimeMs(long t)=>1000.0*(Ms()-t)/Stopwatch.Frequency;
    IEnumerator Start(){
        QualitySettings.vSyncCount=0; Application.targetFrameRate=-1;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        for(int lap=0;lap<24;lap++){
            var l=StationLayout.Generate(317493+lap%3);
            long t=Ms();
            var s=new Station3D(l);
            var group=Enumerable.Range(1,7).Select(i=>new StationPlayer{id="p"+i,name="T"+i,tile=StationLayout.Exit,badge=i,condition=new StationCondition{san=100}}).ToArray();
            s.SetPeers(group,"self");
            var build=TimeMs(t);
            var mask=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            Camera eye=(Camera)typeof(Station3D).GetField("eye",mask).GetValue(s);
            Camera cctv=(Camera)typeof(Station3D).GetField("cctv",mask).GetValue(s);
            var w=new StationWatch{tick=8,voices=new int[7],beams=new int[7],alerts=127};
            yield return null;
            int num=Count<Renderer>();
            var frame=new List<double>();
            for(int f=0;f<7;f++){
                s.SnapPlayerPosition();
                var (tile,camera)=NightWatch.Site(l,f);
                s.LookStep(StationLayout.X(tile)-StationLayout.X(camera),StationLayout.Y(tile)-StationLayout.Y(camera));
                int n=lap%6==0?48:4;
                for(int j=0;j<n;j++){
                    w.tick=f==6?14:8;w.voices[2]=w.tick+4;
                    s.SetWatch(w);
                    bool monitor=j>=n/2;
                    t=Ms();
                    s.Explore(monitor?40:camera,3+f,monitor,false,f!=5,f==4);
                    s.AnimatePeers(.033333f);
                    (monitor?cctv:eye).Render();
                    frame.Add(TimeMs(t));
                    yield return null;
                }
            }
            frame.Sort();
            Debug.Log($"BENCH lap={lap} setup={build:F1} renderers={num} used={Profiler.GetTotalAllocatedMemoryLong()} frames={frame.Count} median={frame[frame.Count/2]:F2} p95={frame[frame.Count*95/100]:F2}");
            t=Ms();
            s.Dispose();s=null;eye=cctv=null;
            yield return null;yield return null;yield return null;
            double dispose=TimeMs(t);
            long pre=Profiler.GetTotalAllocatedMemoryLong();
            if(lap%6==5){GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();}
            Debug.Log($"RELEASED {lap} time={dispose:F2} before={pre} bytes={Profiler.GetTotalAllocatedMemoryLong()} mono={Profiler.GetMonoUsedSizeLong()} go={Count<GameObject>()} material={Count<Material>()} mesh={Count<Mesh>()} texture={Count<Texture2D>()} clips={Count<AudioClip>()} audios={Count<AudioSource>()} targets={Count<RenderTexture>()}");
        }
        Debug.Log("BENCH DONE");Application.Quit();
    }
}
}
