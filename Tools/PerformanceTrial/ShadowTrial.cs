using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ShiftInspection {
public sealed class ShadowTrial : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]
    static void Boot()=>new GameObject("Patrol listening test").AddComponent<ShadowTrial>();
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Read<T>(object obj,string name)=>(T)obj.GetType().GetField(name,Flags).GetValue(obj);
    static readonly string Dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
    static void Check(bool pass,string why) { if(!pass)throw new System.Exception(why); }
    static void Grab(BinaryWriter output) {
        int count=AudioRenderer.GetSampleCountForCaptureFrame();
        if(count<=0)return;
        using var data=new Unity.Collections.NativeArray<float>(count*2,Unity.Collections.Allocator.Temp);
        Check(AudioRenderer.Render(data),"audio capture failed");
        for(int j=0;j<data.Length;j++)output.Write(data[j]);
    }
    static Color32[] Frame(Camera eye,string name) {
        eye.Render();
        var rt=eye.targetTexture;
        var old=RenderTexture.active;
        RenderTexture.active=rt;
        var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);frame.Apply();
        if(name!=null)File.WriteAllBytes(Path.Combine(Dir,name+".jpg"),frame.EncodeToJPG(96));
        var result=frame.GetPixels32();
        Destroy(frame);
        RenderTexture.active=old;
        return result;
    }
    IEnumerator Start() {
        Directory.CreateDirectory(Dir);
        Time.captureFramerate=30;
        Application.targetFrameRate=30;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        Check(AudioRenderer.Start(),"no mixer");
        var plan=StationLayout.Generate(317493);
        var s=new Station3D(plan);
        var eye=Read<Camera>(s,"eye");
        var cctv=Read<Camera>(s,"cctv");
        var voice=Read<AudioSource>(s,"shadowSpeaker");
        var filter=Read<AudioLowPassFilter>(s,"shadowFilter");
        var shadow=Read<Transform>(s,"shadow");
        var beds=Read<AudioSource[]>(s,"beds");
        Debug.Log("AUDIO rate="+AudioSettings.outputSampleRate+" mode="+AudioSettings.speakerMode);
        StationShadow State(int dest,int from=-1)=>new StationShadow{tile=dest,fromTile=from,travelSeconds=1.2f};
        var rows=new[]{
            ("wall",18,20,-1,1,0),("cornerR",18,32,-1,1,1),("cornerL",18,32,-1,3,-1),
            ("stairs",75,167,-1,0,1),("origin",18,33,32,1,1),("behind",18,31,-1,0,0),
            ("front",18,31,-1,2,0),("safe",14,15,-1,0,0),("turn",18,31,-1,1,1),
            ("hall",75,167,-1,0,1)
        };
        foreach(var (name,p,to,from,heading,side) in rows) {
            Check(plan.Open(p)&&plan.Open(to)&&(from<0 || plan.CanStep(from,to)),name+" setup");
            foreach(var bed in beds)bed.mute=name!="hall";
            s.SetShadow(State(-1));
            s.SnapPlayerPosition();
            s.SetFacing(heading);
            using var writer=new BinaryWriter(File.Create(Path.Combine(Dir,name+".pcm")));
            bool audible=name!="wall" && name!="safe";
            for(int f=0;f<66;f++) {
                if(f==9)s.SetShadow(State(to,from));
                if(name=="turn" && f>=13 && f<=19)s.Turn(180f/7);
                s.Explore(p,3,false,false,true);
                yield return new WaitForEndOfFrame();
                Grab(writer);
                if(f==9 || f==25 || f==61) {
                    float pan=voice.panStereo;
                    bool near=Read<bool>(s,"shadowNearby");
                    Debug.Log($"HEAR {name} f={f} near={near} pan={pan:F3} hz={filter.cutoffFrequency:F0} gain={voice.volume:F3} power={Shader.GetGlobalFloat("_StationPower"):F3}");
                    Check(near==audible,name+" exposure");
                    if(f==9 && side!=0)Check(pan*side>.7f,name+" wrong side");
                    if(f==9 && audible)Check((voice.clip==Read<AudioClip>(s,"shadowStairs"))==(name=="stairs" || name=="hall"),name+" wrong sound");
                    if(f==25 && name=="turn")Check(pan<-.65f,"stale bearing");
                    if(f==61)Check(Read<float>(s,"cueTime")==0,name+" repeated while stationary");
                }
                if(f==13 || name=="hall")Frame(eye,name=="hall"?"hall"+f.ToString("000"):name);
            }
            Check(writer.BaseStream.Length>0,"empty audio");
        }
        var site=NightWatch.Site(plan,0);
        s.SetShadow(State(site.tile));
        s.SnapPlayerPosition();
        s.SetFacing(0);
        s.LookStep(StationLayout.X(site.tile)-StationLayout.X(site.camera),StationLayout.Y(site.tile)-StationLayout.Y(site.camera));
        foreach(bool monitor in new[]{false,true}) {
            s.Explore(monitor?StationLayout.SecurityConsole:site.camera,3,monitor,false,true);
            yield return new WaitForEndOfFrame();
            var cam=monitor?cctv:eye;
            var a=Frame(cam,monitor?"desk":"field");
            shadow.gameObject.SetActive(false);
            var b=Frame(cam,null);
            shadow.gameObject.SetActive(true);
            int diff=0;
            for(int j=0;j<a.Length;j++)if(!a[j].Equals(b[j]))diff++;
            Debug.Log($"VISIBILITY monitor={monitor} diff={diff}");
            Check(monitor?diff>500:diff==0,"shadow visibility");
            if(monitor)Check(!Read<bool>(s,"shadowNearby") && !voice.isPlaying,"patrol audio in feed");
        }
        AudioRenderer.Stop();
        s.Dispose();
        Debug.Log("ACOUSTICS PASS");
        Application.Quit();
    }
}
}
