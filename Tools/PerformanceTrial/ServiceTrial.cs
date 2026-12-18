using UnityEngine;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ShiftInspection {
public class ServiceTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Reach check").AddComponent<ServiceTrial>();
    const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static T Get<T>(object owner,string field)=>(T)owner.GetType().GetField(field,flags).GetValue(owner);
    static void Check(bool ok,string why) {if(!ok) throw new System.Exception("SERVICE "+why);}
    static readonly string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
    Texture2D frame;
    void Grab(Camera lens,string key) {
        lens.Render();
        var prior=RenderTexture.active;
        var rt=RenderTexture.active=lens.targetTexture;
        if(!frame)frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        frame.Apply();
        File.WriteAllBytes(Path.Combine(path,"work-"+key+".jpg"),frame.EncodeToJPG(95));
        RenderTexture.active=prior;
    }
    IEnumerator Start(){
        Application.targetFrameRate=-1;
        QualitySettings.vSyncCount=0;
        Time.captureFramerate=30;
        yield return null;
        var plan=StationLayout.Generate(317493);
        var s=new Station3D(plan);
        s.SetWatch(new StationWatch{voices=new int[7],beams=new int[7]});
        var lens=Get<Camera>(s,"cctv");
        var controls=Get<Transform[]>(s,"switches");
        var bays=Get<Transform[]>(s,"cabinets");
        var crew=Get<IDictionary>(s,"peers");
        var mesh=new Mesh();
        var desk=new StationPlayer{id="desk",name="Desk",badge=2,tile=40,condition=new StationCondition{san=100}};
        bool ok=true;
        for(int i=0;i<3;i++) {
            var p=new StationPlayer{id="field",name="Field",badge=1,condition=new StationCondition{san=100}};
            var players=new[]{p,desk};
            p.tile=plan.Relays[i];
            p.heading=(i+1)%4;
            p.panel=p.reading=desk.link=0;
            p.lamp=i!=0;
            s.SetPeers(players,desk.id);
            var rig=Get<InspectorFieldRig>(crew[p.id],"Rig");
            var skin=rig.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(t=>t.name=="Inspector_Arms");
            var transforms=rig.Model.GetComponentsInChildren<Transform>(true);
            var foot=transforms.Single(t=>t.name=="Foot.R");
            var wrist=transforms.Single(t=>t.name=="Hand.R");
            var palm=controls[i];
            var origin=palm.position;
            var normal=bays[i].forward;
            float Gap() {
                skin.BakeMesh(mesh);
                var matrix=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                float min=100;
                foreach(var v in mesh.vertices) {
                    var d=matrix.MultiplyPoint3x4(v)-palm.position;
                    float z=Vector3.Dot(d,normal);
                    if((d-normal*z).sqrMagnitude<.044f*.044f)min=Mathf.Min(min,z);
                }
                return min*1000;
            }
            s.SnapPlayerPosition();
            Quaternion rest=Quaternion.identity;
            Vector3 stance=Vector3.zero;
            float drift=0,bend=0,min=100,hi=0;
            for(int k=-30;k<96;k++) {
                if(k==0){p.panel=i+1;p.reading=new[]{0,26,2}[i];desk.link=p.panel;}
                if(k==54)p.reading=new[]{1,33,30}[i];
                if(k==72){p.panel=p.reading=desk.link=0;}
                if(k==0 || k==54 || k==72)s.SetPeers(players,desk.id);
                s.Explore(40,i,true,false,false);
                s.AnimatePeers(1f/30);
                yield return null;
                if(k==-1)rest=wrist.localRotation;
                if(k==45)stance=foot.position;
                if(k>=45 && k<72) {
                    float gap=Gap();
                    min=Mathf.Min(min,gap);hi=Mathf.Max(hi,gap);
                    bend=Mathf.Max(bend,Quaternion.Angle(rest,wrist.localRotation));
                    drift=Mathf.Max(drift,Vector3.Distance(stance,foot.position));
                    if(k==50 || k==58)Debug.Log($"KEY {i} frame={k} mm={gap:F3} travel={1000*Vector3.Distance(palm.position,origin):F3} contact={rig.AtSwitch} lamp={rig.LampHeld}");
                    ok&=rig.AtSwitch && rig.LampHeld==p.lamp;
                    if(k==58)ok&=Mathf.Abs(Vector3.Distance(palm.position,origin)-.021f)<.0005f;
                }
                if(k>=-1)Grab(lens,$"{i}-{k+1:000}");
            }
            Debug.Log($"CONTACT {i} mm={min:F3}..{hi:F3} wrist={bend:F3} feet={drift:F5}");
            ok&=min>=-3 && hi<=5 && drift<.001f && bend<.15f && !rig.AtSwitch && Vector3.Distance(palm.position,origin)<.001f;
            p.radio=true;
            s.SetPeers(players,desk.id);
            for(int k=0;k<35;k++)s.AnimatePeers(1f/30);
            ok&=rig.RadioHeld;
            p.radio=false;
        }
        Destroy(mesh);
        s.Dispose();
        if(!ok){Debug.LogError("SERVICE contact or recovery out of tolerance");Application.Quit(3);yield break;}
        Debug.Log("SERVICE PASS");
        Application.Quit();
    }
}
}
