using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Unity.Collections;

namespace ShiftInspection {
public class BootTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Soles").AddComponent<BootTrial>();
    static T Field<T>(object obj,string n)=>(T)obj.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static int emitted;
    static void Check(bool test,string why){if(!test)throw new Exception(why);}
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=30;
        Time.captureFramerate=30;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        string log=Environment.GetCommandLineArgs().SkipWhile(x=>x!="-logFile").Skip(1).First();
        bool recording=AudioRenderer.Start();
        Debug.Log($"RECORD started={recording} rate={AudioSettings.outputSampleRate} mode={AudioSettings.speakerMode} volume={AudioListener.volume}");
        var layout=StationLayout.Generate(317493);
        using var scene=new Station3D(layout);
        var feet=Field<AudioSource[]>(scene,"steps");
        var beds=Field<AudioSource[]>(scene,"beds");
        var eye=Field<Camera>(scene,"eye");
        var cctv=Field<Camera>(scene,"cctv");
        var rig=Field<InspectorFieldRig>(scene,"fieldRig");
        Check(Field<AudioClip[]>(scene,"soles").All(c=>c && c.samples==7680),"foot samples");
        foreach(var bed in beds)bed.mute=true;
        using var raw=new BinaryWriter(File.Create(Path.ChangeExtension(log,"pcm")));
        using var data=new StreamWriter(Path.ChangeExtension(log,"csv"));
        // A walk, a run across boards, wet tiles, carpet, concrete, stairs, spatial
        // left/right, silent CCTV, then a live warning with normal ambience.
        int[] levels={0,2,3,4,6,0,0,0,0,0};
        int previousLocal=0,previousOther=0;
        for(int test=0;test<levels.Length;test++) {
            int floor=levels[test];
            int a=StationLayout.Id(1,1,floor),b=StationLayout.Id(2,1,floor);
            if(!layout.Open(a) || !layout.Open(b)) {
                a=Enumerable.Range(floor*StationLayout.FloorArea,StationLayout.FloorArea)
                    .First(t=>layout.Open(t) && layout.Step(t,1,0)>=0 && StationLayout.StairDestination(t)<0);
                b=a+1;
            }
            if(test==5){a=StationLayout.Id(1,3,0);b=StationLayout.StairDestination(a);}
            if(test==9){
                (b,a)=NightWatch.Site(layout,0);
                foreach(var bed in beds)bed.mute=false;
                scene.SetWatch(new StationWatch{tick=4,voices=new int[7],beams=new int[7],alerts=1});
            }
            bool other=test>=6 && test<=8;
            bool monitor=test==8;
            bool run=test==1;
            if(other){a=StationLayout.Id(1,1,0);b=a+1;}
            scene.SnapPlayerPosition();
            scene.SetFacing(test==6?2:0);
            if(!other)scene.LookStep(StationLayout.X(b)-StationLayout.X(a),StationLayout.Y(b)-StationLayout.Y(a));
            scene.LookBy(0,test==9?9:34);
            var mate=new StationPlayer{id="peer",badge=2,name="Bo",heading=1,tile=b,condition=new StationCondition{san=100}};
            int count=0;
            for(int frame=0;frame<90;frame++){
                bool outgoing=frame>=9 && (test==5 || frame<44);
                if(other && (frame==0 || frame==9 || frame==44)) {
                    mate=new StationPlayer{id="peer",badge=2,name="Bo",heading=1,tile=outgoing?b+1:b,condition=new StationCondition{san=100}};
                    scene.SetPeers(new[]{mate},"me");
                }
                if(!other && frame==0)scene.SetPeers(Array.Empty<StationPlayer>(),"me");
                scene.Explore(other||!outgoing?a:b,3,monitor,false,true,run);
                scene.AnimatePeers(Time.unscaledDeltaTime);
                int local=Field<int>(scene,"localStep"),remote=Field<int>(scene,"crewStep");
                if(frame<9)Check(local==previousLocal && remote==previousOther,"phantom step on spawn");
                if(local!=previousLocal || remote!=previousOther){
                    Check(!monitor && other==(remote!=previousOther),"wrong listener");
                    int slot=other?2+((remote-1)&1):(local-1)&1;
                    var voice=feet[slot];
                    data.WriteLine(FormattableString.Invariant($"{test},{frame},{voice.clip.name},{voice.volume:F5},{voice.panStereo:F4},{voice.pitch:F4},{rig.BootContact},{Time.unscaledDeltaTime:F6}"));
                    if(!other)Check(voice.clip.name.StartsWith("Boot"+new[]{"Tile","Boards","Water","Felt","Concrete","Concrete","Tile","Tile","Tile","Tile"}[test]),"wrong ground");
                    if(other)Check(test==6?voice.panStereo<-.5f:voice.panStereo>.5f,"wrong side");
                    count++;
                    previousLocal=local;
                    previousOther=remote;
                }
                var camera=monitor?cctv:eye;
                if(Application.isBatchMode)camera.Render();
                if(frame==20 || frame==32 || frame==49) {
                    var target=camera.targetTexture;
                    RenderTexture.active=target;
                    var picture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    picture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                    File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(log),"Frames",test+"-"+frame+".jpg"),picture.EncodeToJPG(94));
                    Destroy(picture);
                    RenderTexture.active=null;
                }
                if(recording){
                    int n=AudioRenderer.GetSampleCountForCaptureFrame();
                    if(n>0){
                        using var buffer=new NativeArray<float>(n*2,Allocator.Temp);
                        Check(AudioRenderer.Render(buffer),"render failed");
                        for(int k=0;k<buffer.Length;k++)raw.Write(buffer[k]);
                        emitted+=n;
                    }
                }
                yield return null;
            }
            data.Flush();raw.Flush();
            Debug.Log($"BOOTS {test} n={count} samples={emitted} dt={Time.unscaledDeltaTime:F4}");
            Check(monitor?count==0:count>=2 && count<=14,"step count "+test);
        }
        if(recording) AudioRenderer.Stop();
        Debug.Log("BOOTS DONE");
        Application.Quit();
    }
}
}
