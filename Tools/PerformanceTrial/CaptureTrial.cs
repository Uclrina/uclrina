using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
namespace ShiftInspection {
public class CaptureTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Reel").AddComponent<CaptureTrial>();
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
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wallSweep")>=0) {
            for(int step=0;step<32;step++) {
                int seed=step==0?317493:step==1?int.MaxValue:step==2?int.MinValue:unchecked(step*130536401);
                var next=StationLayout.Generate(seed);
                var building=new Station3D(next);
                var texture=Get<Texture2D>(building,"wallEdges");
                int total=0;
                for(int i=0;i<7;i++) {
                    var wall=Get<Transform[]>(building,"stories")[i].GetComponentsInChildren<Transform>(true)
                        .Single(t=>t.name=="Reveal"+(i+1)+"(Clone)");
                    var bay=wall.parent;
                    var p=bay.position+bay.forward*1.81f;
                    int x=Mathf.RoundToInt(p.x/3.5f),y=Mathf.RoundToInt(-p.z/3.5f);
                    int tile=StationLayout.Id(x,y,i);
                    int u=x-Mathf.RoundToInt(bay.forward.x),v=y+Mathf.RoundToInt(bay.forward.z);
                    if(!next.Open(tile)||next.Open(u,v,i)||StationLayout.IsShaft(u,v)||
                        StationLayout.IsShelter(tile)||StationLayout.StairDestination(tile)>=0||
                        next.Relays.Contains(tile)||bay.Find("Panel"+(i+1)+"(Clone)"))
                        throw new System.Exception("Wall overlap "+seed+" "+i+" "+tile);
                    var bounds=wall.GetComponentInChildren<Renderer>(true).bounds;
                    bounds.Expand(.64f);
                    for(int ch=0;ch<10;ch++) {
                        if((ch<3?StationLayout.Floor(next.Relays[ch]):ch-3)!=i)continue;
                        building.Explore(StationLayout.SecurityConsole,ch,true,false,false);
                        var view=Get<Camera>(building,"cctv").transform;
                        var start=view.position;
                        float end=ch<3?Vector3.Distance(start,Get<Vector3[]>(building,"targets")[ch]):
                            3.24f/Vector3.ProjectOnPlane(view.forward,Vector3.up).magnitude;
                        if(bounds.IntersectRay(new Ray(start,view.forward),out float hit) && hit<=end)
                            throw new System.Exception("Obscured CCTV "+seed+" "+ch);
                    }
                    total++;
                }
                building.Dispose();
                yield return null;yield return null;
                if(texture || Resources.FindObjectsOfTypeAll<Texture2D>().Any(t=>t.name=="Residence wall edges"))
                    throw new System.Exception("Retained layout texture "+seed);
                Debug.Log("WALL PASS "+seed+" "+total+" cameras=10");
            }
            Debug.Log("SWEEP DONE");
            Application.Quit();
            yield break;
        }
        var l=StationLayout.Generate(317493);
        var s=new Station3D(l);
        var poses=Get<AnimationClip[]>(s,"movements");
        var models=Get<GameObject[]>(s,"figures");
        // Leave enough time for the veil to turn on its own, without a beam override.
        int[] starts={0,0,0,7,0,0,7};
        int[] expect={1,2,9,8,9,9,1};
        var sounds=Get<AudioClip[]>(s,"encounters");
        var speaker=Get<AudioSource>(s,"encounter");
        var ticks=new StationWatch{beams=new int[7],voices=new int[7]};
        for(int i=0;i<7;i++) {
            int hit=-1;
            var model=models[i];
            var anim=poses[i];
            var skin=model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Debug.Log($"SKIN {i+1} {anim.name} length={anim.length} bones={skin.bones.Length} vertices={skin.sharedMesh.vertexCount}");
            float[] maxDelta=new float[skin.bones.Length];
            Quaternion[] start=skin.bones.Select(b=>b.localRotation).ToArray();
            bool planted=i==4 || i==5;
            var foot=planted?skin.bones.Single(b=>b.name=="Anchor"):null;
            var torso=planted?skin.bones.Single(b=>b.name==(i==4?"Doublet":"Withers")):null;
            var origin=Vector3.zero;
            var facing=Quaternion.identity;
            var peak=Quaternion.identity;
            float drift=0,turn=0,miss=180;
            if(planted) {
                anim.SampleAnimation(model,5);
                peak=torso.localRotation;
                anim.SampleAnimation(model,0);
            }
            var (tile,camera)=NightWatch.Site(l,i);
            s.SnapPlayerPosition();
            s.SetFacing(0);
            s.LookStep(StationLayout.X(tile)-StationLayout.X(camera),StationLayout.Y(tile)-StationLayout.Y(camera));
            s.LookBy(0,i==3?13:8);
            // The player uses unscaled time for its arms. In batch capture
            // 16 menu frames may elapse before a full draw/stow can finish.
            var rig=Get<InspectorFieldRig>(s,"fieldRig");
            for(int step=0;step<24;step++)rig.Advance(1f/30,Vector3.zero,false,i!=5);
            int count=i==3?120:96;
            for(int j=0;j<count;j++){
                int n=j-16;
                ticks.tick=starts[i]+Mathf.Max(0,n)*5/24;
                ticks.alerts=planted && n<0?0:1<<i;
                bool monitor=n<0 || i==6 && n<37 || i==2 && n>=50;
                if(i==2)ticks.voices[2]=9;
                s.SetWatch(ticks);
                if(j==16 || (i==6 && j==53))s.SnapPlayerPosition();
                s.Explore(monitor?40:camera,i+3,monitor,false,i!=5,i==4);
                if(!monitor && (Shader.GetGlobalFloat("_StationFlashlight")>0)==(i==5))
                    throw new System.Exception("Wrong field lamp state on floor "+(i+1));
                yield return null;
                if(speaker.clip==sounds[i] && hit<0) hit=j;
                if(planted && n>=0) {
                    if(n==0) { origin=foot.position; facing=foot.rotation; }
                    drift=Mathf.Max(drift,Vector3.Distance(origin,foot.position));
                    turn=Mathf.Max(turn,Quaternion.Angle(facing,foot.rotation));
                    miss=Mathf.Min(miss,Quaternion.Angle(peak,torso.localRotation));
                }
                for(int k=0;k<skin.bones.Length;k++)
                    maxDelta[k]=Mathf.Max(maxDelta[k],Quaternion.Angle(start[k],skin.bones[k].localRotation));
                Get<Camera>(s,monitor?"cctv":"eye").Render();
                if(j==12)Shot(s.SecurityVideo,(i+1)+"feed");
                if(j==(i==6?76:i==3?91:i==2?39:47))Shot(s.EyeVideo,(i+1)+"eye");
                Shot(monitor?s.SecurityVideo:s.EyeVideo,(i+1)+"_"+j.ToString("000"));
                // Isolated art review only. Capture after the unaltered gameplay
                // frame, then restore the lens before the next simulation step.
                if(j==(i==6?76:i==3?91:i==2?39:47)) {
                    var lens=Get<Camera>(s,"eye");
                    var previous=lens.transform.rotation;
                    var fov=lens.fieldOfView;
                    var subject=model.transform.parent;
                    float height=new[]{1.575f,1.765f,1.553f,.701f,1.657f,1.661f,1.483f}[i];
                    float depth=i==3?.48f:i==5?.18f:.07f;
                    var aim=subject.TransformPoint(new Vector3(0,height,depth));
                    try {
                        lens.transform.LookAt(aim);
                        lens.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan2(.418f,Vector3.Distance(aim,lens.transform.position));
                        lens.Render();
                        Shot(s.EyeVideo,(i+1)+"portrait");
                    } finally {
                        lens.transform.rotation=previous;
                        lens.fieldOfView=fov;
                    }
                }
            }
            int moving=maxDelta.Count(v=>v>.4f);
            Debug.Log($"CHECK {i+1} moving={moving}/{expect[i]} soundFrame={hit} degrees="+string.Join(",",maxDelta.Select(v=>v.ToString("F1"))));
            if(moving!=expect[i])Debug.LogError("MOTION MISMATCH "+i);
            if(planted) {
                Debug.Log($"PLANTED {i+1} drift={drift:F6} turn={turn:F3} peakError={miss:F3}");
                if(drift>.001f || turn>.1f || miss>1f) Debug.LogError("POSE MISMATCH "+i);
            }
            var clip=sounds[i];
            float[] samples=new float[clip.samples*clip.channels];
            if(!clip.GetData(samples,0))Debug.LogError("no audio "+i);
            using(var file=new BinaryWriter(File.Create(dir+(i+1)+".pcm")))
                foreach(float sample in samples)file.Write((short)(sample*32767));
            Debug.Log("SOUND "+i+" peak="+samples.Max(x=>Mathf.Abs(x))+" rate="+clip.frequency);
        }
        var stories=Get<Transform[]>(s,"stories");
        var sidePath=Path.Combine(dir,"sites.csv");
        var sites=new List<string>();
        for(int i=0;i<7;i++) {
            var piece=stories[i].GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Reveal"+(i+1)+"(Clone)");
            var bay=piece.parent;
            var observer=bay.position+bay.forward*1.81f;
            int x=Mathf.RoundToInt(observer.x/3.5f),y=Mathf.RoundToInt(-observer.z/3.5f);
            int tile=StationLayout.Id(x,y,i);
            int dx=Mathf.RoundToInt(-bay.forward.x),dy=Mathf.RoundToInt(bay.forward.z);
            var mesh=piece.GetComponentInChildren<MeshRenderer>(true);
            var bounds=mesh.bounds;
            var offset=bounds.center-bay.position;
            var distances=new Vector3(Vector3.Dot(offset,bay.right),offset.y,Vector3.Dot(offset,bay.forward));
            float front=distances.z+Mathf.Abs(Vector3.Dot(bounds.extents,bay.forward));
            if(!l.Open(tile) || l.Open(x+dx,y+dy,i) || l.Relays.Contains(tile) ||
                StationLayout.IsShelter(tile) || StationLayout.StairDestination(tile)>=0 ||
                front>.40f || front<.1f || distances.y<0 || distances.y>2.2f)throw new System.Exception("Misplaced relief "+i+" "+distances+" "+bounds);
            Debug.Log($"WALL {i+1} tile={tile} normal={bay.forward} bounds={bounds} depth={front} verts={mesh.GetComponent<MeshFilter>().sharedMesh.vertexCount}");
            sites.Add($"{tile},{dx},{dy}");
        }
        File.WriteAllLines(sidePath,sites);
        for(int i=0;i<7;i++){
            var parts=sites[i].Split(',').Select(int.Parse).ToArray();
            int cell=parts[0];
            int step=parts[1]+StationLayout.W*parts[2];
            int startTile=l.Open(cell-step) && StationLayout.Floor(cell-step)==i?cell-step:cell;
            for(int k=0;k<2;k++) {
                s.SnapPlayerPosition();
                s.SetFacing(0);
                s.LookStep(parts[1],parts[2]);
                s.LookBy(0,(i==6?21:6)*(k==1?1:.47f));
                int place=k==0?startTile:cell;
                for(int settle=0;settle<6;settle++){
                    s.Explore(place,i+3,false,false,true);
                    yield return null;
                }
                Get<Camera>(s,"eye").Render();
                Shot(s.EyeVideo,(i+1)+(k==0?"hall":"detail"));
            }
        }
        var tex=Get<Texture2D>(s,"wallEdges");

        if(frame)Destroy(frame);
        s.Dispose();yield return null;yield return null;
        if(tex)throw new System.Exception("Wall texture leaked");
        Debug.Log("REEL DONE");
        Application.Quit();
    }
}

}

