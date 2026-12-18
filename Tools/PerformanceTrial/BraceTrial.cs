using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Unity.Collections;

namespace ShiftInspection {
public class BraceTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Brace").AddComponent<BraceTrial>();
    static T Field<T>(object obj,string n)=>(T)obj.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static void Check(bool test,string why){if(!test)throw new Exception(why);}
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=30;
        Time.captureFramerate=30;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        string log=Environment.GetCommandLineArgs().SkipWhile(x=>x!="-logFile").Skip(1).First();
        string dir=Path.Combine(Path.GetDirectoryName(log),"Frames");
        Directory.CreateDirectory(dir);
        Check(AudioRenderer.Start(),"capture");
        using var scene=new Station3D(StationLayout.Generate(317493));
        var eye=Field<Camera>(scene,"eye");
        var rig=Field<InspectorFieldRig>(scene,"fieldRig");
        var player=new StationPlayer{id="A",tile=14,lamp=true,badge=1,condition=new StationCondition()};
        var state=new StationMessage{players=new[]{player}};
        var lane=Field<AudioSource[]>(scene,"hardwareVoices")[6];
        using var raw=new BinaryWriter(File.Create(Path.ChangeExtension(log,"pcm")));
        float peak=0;
        float height=0;
        float elapsed=0;
        for(int i=0;i<210;i++){
            bool lost=i>=30 && i<120;
            player.condition.lost=lost;
            player.condition.aid=lost?Math.Max(0,(i-48)*100/72):0;
            state.rescues=i<120?0:1;
            scene.SetDistress(state,player);
            scene.Explore(14,0,false,false,!lost,false,lost?0:55,false,lost);
            eye.Render();
            if(i>=30)elapsed+=Time.unscaledDeltaTime;
            if(i%10==0)Debug.Log($"BRACE frame={i} elapsed={elapsed:F3} drop={rig.HeadDrop:F4} y={eye.transform.position.y:F4}");
            if(i==29)height=eye.transform.position.y;
            if(i==30 || i==120)Check(lane.clip.name==(lost?"FoleyBrace":"FoleyRise"),"wrong wearer cue");
            if(i==100){
                Check(elapsed>2,"not enough real time for holster and descent");
                Check(Math.Abs(height-eye.transform.position.y-rig.HeadDrop)<.002f && rig.HeadDrop>.32f,"camera mismatch");
                Check(!rig.BeamVisible,"light on");
            }
            if(i==180)Check(Math.Abs(eye.transform.position.y-height)<.002f && rig.BeamVisible,"not upright");
            if(i%3==0) {
                RenderTexture.active=eye.targetTexture;
                var tex=new Texture2D(eye.targetTexture.width,eye.targetTexture.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
                File.WriteAllBytes(Path.Combine(dir,$"brace-{i:000}.jpg"),tex.EncodeToJPG(92));
                Destroy(tex);
                RenderTexture.active=null;
            }
            int n=AudioRenderer.GetSampleCountForCaptureFrame();
            if(n>0){
                using var buffer=new NativeArray<float>(n*2,Allocator.Temp);
                Check(AudioRenderer.Render(buffer),"render failed");
                for(int k=0;k<buffer.Length;k++){raw.Write(buffer[k]);peak=Mathf.Max(peak,Mathf.Abs(buffer[k]));}
            }
            yield return null;
        }
        AudioRenderer.Stop();
        Check(peak>.001f && peak<1,"audio peak "+peak);
        for(int view=0;view<2;view++){
            for(int i=0;i<180;i++){
                bool down=i<90;
                player.condition.lost=down;
                var velocity=down?Vector3.zero:Vector3.forward*4;
                if(view==0)rig.AdvanceField(1f/30,velocity,false,true,!down,0,down);
                else rig.AdvancePeer(1f/30,velocity,player);
                if(i==89)Check(rig.HeadDrop>.32f,"brace");
                if(i>146)Check(rig.HeadDrop==0 && rig.BeamVisible,"tools stuck in run");
            }
        }
        Debug.Log($"BRACE PASS local and peer rate={AudioSettings.outputSampleRate} peak={peak}");
        Application.Quit();
    }
}
}
