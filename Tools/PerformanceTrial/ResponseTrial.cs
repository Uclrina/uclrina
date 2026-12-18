// Standalone camera rehearsal. Copy into the staging project only.
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
namespace ShiftInspection {
public class ResponseTrial : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod] static void Boot()=>new GameObject("Camera rehearsal").AddComponent<ResponseTrial>();
    const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Get<T>(object src,string key)=>(T)src.GetType().GetField(key,priv).GetValue(src);
    IEnumerator Start() {
        Time.captureFramerate=24;
        yield return null;
        var station=new Station3D(StationLayout.Generate(317493));
        var state=new StationWatch{voices=new int[7],beams=new int[7]};
        var camera=Get<Camera>(station,"cctv");
        var models=Get<GameObject[]>(station,"figures");
        var clips=Get<AnimationClip[]>(station,"movements");
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
        Directory.CreateDirectory(path);
        var video=station.SecurityVideo;
        var frame=new Texture2D(video.width,video.height,TextureFormat.RGB24,false);
        for(int i=4;i<=5;i++) {
            var bones=models[i].GetComponentInChildren<SkinnedMeshRenderer>(true).bones;
            var arm=bones.Single(t=>t.name==(i==4?"SleeveL":"ReachR"));
            var anchor=bones.Single(t=>t.name=="Anchor");
            clips[i].SampleAnimation(models[i],5);
            var peak=arm.localRotation;
            var start=anchor.position;
            float light=0,alarm=0,recover=0,voice=0;
            for(int f=0;f<240;f++) {
                // 1 s idle, 2 s beam, 1 s break, 2 s threat, 1 s break, 2 s voice, 1 s recovery.
                int tick=f*5/24;
                state.tick=tick;
                state.alerts=(tick>=20 && tick<30 || i==4 && tick>=35 && tick<45)?1<<i:0;
                state.beams[i]=tick<5?0:i==4 && tick>=20?30:15;
                state.repeatUntil=i==4 && tick>=20?30:0;
                state.voices[i]=tick>=35?45:0;
                station.SetWatch(state,1<<i);
                station.Explore(40,i+3,true,false,false);
                camera.Render();
                var previous=RenderTexture.active;
                RenderTexture.active=video;
                frame.ReadPixels(new Rect(0,0,video.width,video.height),0,0);
                RenderTexture.active=previous;
                File.WriteAllBytes(Path.Combine(path,$"{i+1}_{f:D3}.jpg"),frame.EncodeToJPG(95));
                if(f==0) start=anchor.position;
                if(Vector3.Distance(anchor.position,start)>.001f) throw new System.Exception("Root moved");
                var delta=Quaternion.Angle(peak,arm.localRotation);
                if(f==64) light=delta;
                if(f==136) alarm=delta;
                if(f==208) voice=delta;
                if(f==239) recover=delta;
                yield return null;
            }
            Debug.Log($"REACTION {i+1} delta from peak degrees light={light:F2} alarm={alarm:F2} speech={voice:F2} recovery={recover:F2}");
            if(alarm>1 || light<3 || recover<12 || (i==4?voice>1:voice<3))
                throw new System.Exception("Unexpected reaction");
        }
        station.Dispose();
        Destroy(frame);
        Debug.Log("REACTION PASS");
        Application.Quit();
    }
}
}
