using UnityEngine;
using System.IO;
using System.Collections;
using System.Reflection;
namespace ShiftInspection {
public class BayTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Bay checks").AddComponent<BayTrial>();
    static readonly string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"))+Path.DirectorySeparatorChar;
    const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic;
    T Get<T>(object value,string key)=>(T)value.GetType().GetField(key,priv).GetValue(value);
    Texture2D frame;
    void Shot(RenderTexture rt,string name){
        RenderTexture.active=rt;
        if(!frame || frame.width!=rt.width){if(frame)Destroy(frame);frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);}
        frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        frame.Apply();
        File.WriteAllBytes(dir+name+".jpg",frame.EncodeToJPG(96));
        RenderTexture.active=null;
    }
    IEnumerator Start(){
        Time.captureFramerate=24;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        yield return null;
        var plan=StationLayout.Generate(317493);
        var s=new Station3D(plan);
        var me=new StationPlayer{id="tech",condition=new StationCondition{san=100,stamina=100}};
        var roster=new[]{me};
        var rig=Get<InspectorFieldRig>(s,"fieldRig");
        var boxes=Get<Transform[]>(s,"boxes");
        var receipts=Get<GameObject[]>(s,"receipts");
        var lamps=Get<Renderer[,]>(s,"approach");
        var link=Get<Material>(s,"bridge");
        var levers=Get<Renderer[]>(s,"levers");
        var rest=Get<Vector3[]>(s,"leverZero");
        var needle=Get<Transform>(s,"needle");
        var zero=Get<Quaternion>(s,"zero");
        var axis=Get<Vector3>(s,"dialAxis");
        var bulbs=Get<Renderer[]>(s,"bulbs");
        void Require(bool ok,string message){if(!ok)throw new System.Exception("Bay failure "+message);}
        s.SetWatch(new StationWatch{beams=new int[7],voices=new int[7]});
        IEnumerator See(string file,int tile,int heading,int channel=-1,int pitch=0,bool lamp=true) {
            bool monitor=channel>=0;
            s.SnapPlayerPosition();s.SetFacing(heading);
            if(heading<0){var wall=plan.BackWall(tile);s.LookStep(wall.x,wall.y);}
            s.LookBy(0,pitch);
            me.tile=tile;
            s.SetPeers(roster,me.id);
            for(int step=0;step<26;step++)rig.Advance(1f/30,Vector3.zero,false,lamp);
            for(int j=0;j<20;j++) {
                s.Explore(tile,Mathf.Max(channel,0),monitor,false,lamp);
                yield return null;
            }
            Get<Camera>(s,monitor?"cctv":"eye").Render();
            Shot(monitor?s.SecurityVideo:s.EyeVideo,"bay-"+file);
            Debug.Log("VIEW "+file);
        }
        int desk=StationLayout.SecurityConsole;
        yield return See("entry",StationLayout.Exit,1,-1,0,false);
        yield return See("turn",StationLayout.Exit,2,-1,10,false);
        yield return See("hall",StationLayout.Id(1,2,0),2,-1,5,false);
        yield return See("desk",desk,3,-1,12,false);
        for(int i=0;i<3;i++) {
            string prefix=((char)('A'+i)).ToString();
            me.panel=0;
            yield return See(prefix+"-idle",desk,2,i);
            me.panel=i+1;
            me.reading=new[]{2+7*5+49*4+343,62,1+24*3}[i];
            yield return See(prefix+"-active",desk,2,i);
            Require(boxes[i].gameObject.activeSelf && !receipts[i].activeSelf,prefix+" case");
            Require(lamps[i,0].sharedMaterial!=link,prefix+" disconnected");
            if(i==0)for(int j=0;j<3;j++)
                Require(Vector3.Distance(levers[j].transform.localPosition,rest[j]+Vector3.up*(.099f*new[]{2,5,4}[j]))<.001f,"throw");
            if(i==1)Require(Quaternion.Angle(needle.rotation,Quaternion.AngleAxis(28.8f,axis)*zero)<.1f,"pressure");
            if(i==2)for(int j=0;j<4;j++){
                var tint=new MaterialPropertyBlock();
                bulbs[j].GetPropertyBlock(tint);
                Require((tint.GetColor("_Tint").r>.6f)==(j==2),"lamp "+j);
            }
            me.link=i+1;
            yield return See(prefix+"-close",plan.Relays[i],-1,-1,12);
            Require(lamps[i,1].sharedMaterial==link,prefix+" connected");
            me.link=0;
            if(i==2){me.reading=3;yield return See(prefix+"-fault",desk,2,i);}
            s.SetRecordBoxVisible(i,false);
            me.panel=0;
            yield return See(prefix+"-taken",desk,2,i);
            Require(!boxes[i].gameObject.activeSelf && receipts[i].activeSelf && lamps[i,1].sharedMaterial!=link,prefix+" recovered");
            s.SetRecordBoxVisible(i,true);
        }
        s.Dispose();
        Debug.Log("BAYS PASS");
        Application.Quit();
    }
}
}

