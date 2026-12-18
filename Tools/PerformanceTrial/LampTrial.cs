using System;
using System.IO;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ShiftInspection {
// Render a close inspection of the actual FBX and material. Replay packet
// ordering separately from the real TCP interrupted rescue in ShiftRun.
public class LampTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Lamp check").AddComponent<LampTrial>();
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Get<T>(object o,string key)=>(T)o.GetType().GetField(key,Flags).GetValue(o);
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    IEnumerator Start(){
        yield return null;
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
        var plan=StationLayout.Generate(317493);
        using var view=new Station3D(plan);
        var helper=new StationPlayer{id="helper",badge=1,heading=1,tile=14,condition=new StationCondition{san=85}};
        var casualty=new StationPlayer{id="one",badge=2,tile=15,condition=new StationCondition{lost=true}};
        var other=new StationPlayer{id="two",badge=3,tile=17,condition=new StationCondition{lost=true}};
        var message=new StationMessage{watch=new StationWatch(),players=new[]{helper,casualty}};
        var lamps=Get<IDictionary>(view,"signals");
        var eye=Get<Camera>(view,"eye");
        var lane=Get<AudioSource[]>(view,"hardwareVoices")[4];
        void Apply(int aid){
            casualty.condition.aid=aid;
            view.SetDistress(message,helper);
            view.Explore(helper.tile,0,false,false,false);
        }
        view.SetPeers(message.players,helper.id);
        Apply(0);
        var lantern=Get<GameObject>(lamps["one"],"object3D");
        var material=Get<Material>(lamps["one"],"finish");
        var height=lantern.GetComponentInChildren<Renderer>().bounds.size.y;
        Require(height>.59f && height<.63f,"Unexpected lantern scale");
        var previous=eye.targetTexture;
        var target=new RenderTexture(672,720,24);
        var still=new Texture2D(672,720,TextureFormat.RGB24,false);
        void Capture(string name){
            var pos=lantern.transform.position;
            eye.targetTexture=target;
            eye.fieldOfView=36;
            eye.transform.position=pos+new Vector3(1.08f,.60f,.36f);
            eye.transform.LookAt(pos+Vector3.up*.304f);
            eye.Render();
            var last=RenderTexture.active;
            RenderTexture.active=target;
            still.ReadPixels(new Rect(0,0,672,720),0,0);
            RenderTexture.active=last;
            File.WriteAllBytes(Path.Combine(dir,name+".png"),still.EncodeToPNG());
            eye.targetTexture=previous;
        }
        Capture("waiting");
        foreach(var aid in new[]{8,41,74,99}){
            Apply(aid);
            Require(material.GetFloat("_Aid")<1 && lane.clip.name=="FoleyTooth"+(aid*3/100),"False completion");
            Capture("progress"+aid);
        }
        Require(StationCrew.FacingAid(helper,message.players,plan)==99,"No gesture");
        helper.radio=true;
        Require(StationCrew.FacingAid(helper,message.players,plan)==0,"Radio blocked");
        helper.radio=false;
        helper.heading=3;
        Require(StationCrew.FacingAid(helper,message.players,plan)==0,"Beckoning away from partner");
        helper.tile=27;
        message.watch.tick++;
        Apply(99);
        message.watch.tick++;
        Apply(0);
        Require(lane.clip.name=="FoleySpring","Missing spring on late reset");
        message.players=new[]{helper,casualty,other};
        other.condition.aid=91;
        Apply(70);
        Require(lane.clip.name=="FoleySpring" && lamps.Count==2,"Sound at a distance");
        other.condition.lost=false;
        other.condition.aid=0;
        message.rescues++;
        Apply(75);
        Require(material.GetFloat("_Aid")<1 && Get<Material>(lamps["two"],"finish").GetFloat("_Aid")==1,
            "Rescued the wrong casualty");
        casualty.condition.lost=false;
        message.rescues++;
        Apply(0);
        Require(material.GetFloat("_Aid")==1,"No confirmed rescue");
        Capture("saved");
        yield return new WaitForSecondsRealtime(1.35f);
        Apply(0);
        Require(lamps.Count==0,"Expired lamp retained");
        casualty.condition.lost=true;
        Apply(0);
        message.players=new[]{helper};
        Apply(0);
        Require(lamps.Count==0,"Disconnected player confirmed");
        message.players=new[]{helper,casualty};
        Apply(0);
        message.failed=true;
        Apply(0);
        Require(lamps.Count==0,"Lamp at settlement");
        target.Release();Destroy(target);Destroy(still);
        Debug.Log("LAMP TRIAL PASS");
        Application.Quit();
    }
}
}
