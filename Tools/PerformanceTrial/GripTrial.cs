using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace ShiftInspection {
public class GripTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Glove test").AddComponent<GripTrial>();
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static T Read<T>(object owner,string name)=>(T)owner.GetType().GetField(name,Flags).GetValue(owner);
    static void Save(Camera eye,string name){
        eye.Render();
        var previous=RenderTexture.active;
        var rt=RenderTexture.active=eye.targetTexture;
        var img=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);img.Apply();
        File.WriteAllBytes(Path.Combine(Application.dataPath,"../"+name+".jpg"),img.EncodeToJPG(96));
        RenderTexture.active=previous;
        Destroy(img);
    }
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
        yield return null;
        var view=new Station3D(StationLayout.Generate(317493));
        var eye=Read<Camera>(view,"eye");
        view.ConfigureView(new StationPreferences());
        view.SetWatch(new StationWatch{tick=8,voices=new int[7],beams=new int[7]});
        view.SetFacing(2);
        view.Explore(StationLayout.Exit,0,false,false,true);
        var rig=Read<InspectorFieldRig>(view,"fieldRig");
        var transforms=rig.Model.GetComponentsInChildren<Transform>(true);
        var skin=rig.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(t=>t.sharedMesh.blendShapeCount==8);
        var housing=transforms.Single(t=>t.name=="Main housing").GetComponent<MeshFilter>();
        var button=transforms.Single(t=>t.name=="PushToTalk").GetComponent<MeshFilter>();
        var temp=new Mesh();
        float Gap(MeshFilter part) {
            var bounds=part.sharedMesh.bounds;
            // BakeMesh vertices already include the imported FBX scale in this rig.
            var m=part.transform.worldToLocalMatrix*Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
            float gap=100;
            foreach(var v in temp.vertices){
                var d=m.MultiplyPoint3x4(v)-bounds.center;
                d=new Vector3(Mathf.Abs(d.x),Mathf.Abs(d.y),Mathf.Abs(d.z))-bounds.extents;
                d=Vector3.Scale(d,part.transform.lossyScale);
                gap=Mathf.Min(gap,Mathf.Max(d.x,Mathf.Max(d.y,d.z)));
            }
            return gap*1000;
        }
        // Sample ten substeps per source frame, including the boundary to the
        // next action. A 30 Hz sampling pass misses overshoot at the last key.
        bool failed=false;
        void Measure(bool transmit,float rate){
            float shell=float.MaxValue,pad=float.MaxValue;
            int count=0,pressed=0;
            for(int j=0;j<=470;j++){
                rig.Advance(1f/(300*rate),Vector3.zero,transmit,true,false);
                if(!rig.RadioHeld)continue;
                skin.BakeMesh(temp);
                shell=Mathf.Min(shell,Gap(housing));
                pad=Mathf.Min(pad,Gap(button));
                count++;
                if(rig.RadioPressed)pressed++;
            }
            // Contact with the flexible button is intentional. Box distance
            // measures vertex clearance only, not full triangle intersection.
            Debug.Log($"GRIP transmit={transmit} visible={count} pressed={pressed} shellMinMm={shell:F3} padMinMm={pad:F3}");
            failed|=count<330 || pressed==0 || !float.IsFinite(shell) || !float.IsFinite(pad)
                || shell<0 || shell>2 || pad < -1 || pad>2;
        }
        Measure(true,1.85f);
        foreach(var pitch in new[]{0f,22f,65f}){
            // Unity reuses the skinned vertex buffer across draws in one frame.
            // Advance the player loop between camera poses, as in normal play.
            yield return null;
            typeof(Station3D).GetField("pitch",Flags).SetValue(view,pitch);
            view.Explore(StationLayout.Exit,0,false,true,true);
            yield return null;
            view.Explore(StationLayout.Exit,0,false,true,true);
            Save(eye,"eye"+pitch);
        }
        Measure(false,2.45f);
        view.Dispose();
        Destroy(temp);
        Debug.Log(failed?"GRIP FAILED":"GRIP COMPLETE");
        Application.Quit(failed?3:0);
    }
}
}
