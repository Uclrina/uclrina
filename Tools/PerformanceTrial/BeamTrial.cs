using UnityEngine;
using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Isolated Windows harness. All gameplay inputs and views come from Station3D.
namespace ShiftInspection {
public class BeamTrial:MonoBehaviour {
    const BindingFlags Internal=BindingFlags.NonPublic|BindingFlags.Instance;
    static T Read<T>(object o,string key)=>(T)o.GetType().GetField(key,Internal).GetValue(o);
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Beam verification").AddComponent<BeamTrial>();
    static readonly string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
    Texture2D image;
    Camera eye,desk;
    StationBeam projector;
    int depths=>projector.Draws;

    void Capture(Camera c,string name){
        var last=RenderTexture.active;
        c.Render();
        var target=RenderTexture.active=c.targetTexture;
        if(!image || image.width!=target.width){
            if(image)Destroy(image);
            image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        }
        image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
        RenderTexture.active=last;
    }
    static int DepthTextures()=>Resources.FindObjectsOfTypeAll<RenderTexture>().Count(rt=>rt.name=="Inspection depth" || rt.name=="Patrol depth");
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;
        Time.captureFramerate=30;
        yield return null;
        Directory.CreateDirectory(folder);

        var plan=StationLayout.Generate(317493);
        var station=new Station3D(plan);
        eye=Read<Camera>(station,"eye");
        projector=eye.GetComponent<StationBeam>();
        desk=Read<Camera>(station,"cctv");
        var state=new StationWatch{voices=new int[7],beams=new int[7]};
        var residents=Read<GameObject[]>(station,"figures");
        for(int i=0;i<7;i++){
            var (tile,stand)=NightWatch.Site(plan,i);
            state.tick=i==6?14:i==0?6:3;
            state.voices[2]=6;
            state.alerts=1<<i;
            station.SetWatch(state);
            station.SnapPlayerPosition();
            station.SetFacing(0);
            station.LookStep(StationLayout.X(tile)-StationLayout.X(stand),StationLayout.Y(tile)-StationLayout.Y(stand));
            station.LookBy(0,i==3?13:8);
            var rig=Read<InspectorFieldRig>(station,"fieldRig");
            for(int j=0;j<22;j++)rig.Advance(1f/30,Vector3.zero,false,i!=5);
            for(int j=0;j<12;j++){
                typeof(Station3D).GetField("clockTicks",Internal).SetValue(station,state.tick+.18f-5*Time.unscaledDeltaTime);
                station.SetWatch(state);
                station.Explore(stand,i+3,false,false,i!=5,i==4);
                yield return null;
            }
            string id=(i+1).ToString();
            if(!residents[i].activeInHierarchy)throw new Exception("Inactive model "+id);
            if((eye.cullingMask & (1<<29))!=0 || (desk.cullingMask & (1<<29))==0)throw new Exception("Layer leakage");
            Capture(eye,id+"field");
            float power=Shader.GetGlobalFloat("_StationFlashlight");
            if((power>0)==(i==5))throw new Exception("Unexpected lamp state");
            Debug.Log($"FLOOR {id} site={tile} camera={stand} power={power} lamp={Shader.GetGlobalVector("_StationForward")} depth={depths}");
            // Keep the pose and material reply identical for these light-only comparisons.
            Shader.SetGlobalFloat("_StationFlashlight",0);
            Capture(eye,id+"dark");
            Shader.SetGlobalFloat("_StationFlashlight",power*2.65f);
            Capture(eye,id+"boost");
            Shader.SetGlobalFloat("_StationFlashlight",power);
            int before=depths;
            station.SnapPlayerPosition();
            station.Explore(StationLayout.SecurityConsole,i+3,true,false,false);
            yield return null;
            Capture(desk,id+"feed");
            if(depths!=before)throw new Exception("Desk requested a depth pass");
        }
        station.SetFacing(2);
        station.SnapPlayerPosition();
        for(int j=0;j<31;j++)Read<InspectorFieldRig>(station,"fieldRig").Advance(1f/30,Vector3.zero,true,true);
        for(int j=0;j<8;j++){station.Explore(StationLayout.Exit,0,false,true,true);yield return null;}
        Capture(eye,"lobby");
        Debug.Log($"DEPTH maps={DepthTextures()} renders={depths}");
        var partner=new StationPlayer{id="p2",name="Lin",badge=2,lamp=true,tile=27,heading=2,condition=new StationCondition{san=100}};
        station.SetPeers(new[]{partner},"p1");
        var monitorLight=desk.GetComponent<StationBeam>();
        for(int k=0;k<2;k++){
            bool monitor=k==1;
            int entrance=StationLayout.Exit;
            if(monitor) {
                partner=new StationPlayer{id="p2",name="Lin",badge=2,lamp=true,tile=179,heading=2,condition=new StationCondition{san=100}};
                station.SetPeers(new[]{partner},"p1");
                entrance=StationLayout.SecurityConsole;
            }
            station.SnapPlayerPosition();
            var lighting=monitor?monitorLight:projector;
            var cam=monitor?desk:eye;
            var rig=Read<InspectorFieldRig>(station,"fieldRig");
            for(int j=0;j<21;j++)rig.Advance(1f/30,Vector3.zero,false,false);
            for(int j=0;j<28;j++){
                station.Explore(entrance,4,monitor,false,false);
                station.AnimatePeers(1f/30);
                yield return null;
            }
            if(lighting.Partner==null || !lighting.Partner.BeamVisible)throw new Exception("Missing partner lamp");
            int count=lighting.CrewDraws;
            Capture(cam,monitor?"partnerMonitor":"partnerField");
            if(lighting.CrewDraws!=count+1 || Shader.GetGlobalFloat("_StationFlashlight")>0)throw new Exception("Unexpected light count");
            lighting.Follow(null,0);
            Capture(cam,monitor?"soloMonitor":"soloField");
            if(lighting.CrewDraws!=count+1)throw new Exception("Stale light");
            partner.condition.lost=true;
            station.AnimatePeers(1f/30);
            if(lighting.Partner!=null)throw new Exception("Lost player still shining");
        }
        station.SetPeers(Array.Empty<StationPlayer>(),"p1");
        station.SnapPlayerPosition();
        station.Explore(StationLayout.Exit,0,false,false,false);
        station.AnimatePeers(1f/30);
        Debug.Log($"PARTNER field={projector.CrewDraws} monitor={monitorLight.CrewDraws}");
        // A controlled receiver above the roof. The observer is offset so the
        // blocker and its projected shadow are both separately visible.
        var origin=new Vector3(0,44,0);
        var material=Read<Material>(station,"concrete");
        GameObject Box(string label,Vector3 offset,Vector3 dimensions){
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name=label;
            cube.transform.position=origin+offset;
            cube.transform.localScale=dimensions;
            cube.GetComponent<MeshRenderer>().sharedMaterial=material;
            return cube;
        }
        var wall=Box("Receiver",new Vector3(0,0,4.05f),new Vector3(10,8,.1f));
        var post=Box("Occluder",new Vector3(0,.22f,2),new Vector3(.33f,.63f,.1f));
        eye.transform.SetPositionAndRotation(origin+Vector3.right*1.2f,Quaternion.identity);
        Shader.SetGlobalVector("_StationEye",origin);
        Shader.SetGlobalVector("_StationForward",Vector3.forward);
        Shader.SetGlobalFloat("_StationPower",1);
        Shader.SetGlobalFloat("_StationFlashlight",1);
        post.SetActive(false);
        yield return null;
        Capture(eye,"clear");
        post.SetActive(true);
        post.layer=29;
        yield return null;
        Capture(eye,"hidden");
        post.layer=0;
        yield return null;
        Capture(eye,"blocked");
        post.transform.position+=Vector3.right*.5f;
        yield return null;
        Capture(eye,"moved");
        Shader.SetGlobalFloat("_StationFlashlight",0);
        post.SetActive(false);
        int inactive=depths;
        yield return null;
        Capture(eye,"unlit");
        if(depths!=inactive)throw new Exception("Disabled beam rendered");
        foreach(var p in new[]{new Vector3(0,.42f,4),new Vector3(1,.42f,4),new Vector3(0,-.6f,4)})
            Debug.Log("PROBE "+eye.WorldToScreenPoint(origin+p));
        Destroy(post);Destroy(wall);Destroy(image);
        int total=depths;
        station.Dispose();
        yield return null;yield return null;
        Debug.Log($"BEAM COMPLETE maps={DepthTextures()} renders={total}");
        Application.Quit();
    }
}
}



