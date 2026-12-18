using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ShiftInspection {
public class CameraTrial : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]
    static void Boot()=>new GameObject("Ceiling camera proof").AddComponent<CameraTrial>();
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Read<T>(object owner,string field)=>(T)owner.GetType().GetField(field,Flags).GetValue(owner);
    static readonly string Dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
    static void Check(bool ok,string why) { if(!ok)throw new System.Exception(why); }

    static Color32[] Shot(Camera cam,string file) {
        cam.Render();
        var tex=cam.targetTexture;
        var last=RenderTexture.active;
        RenderTexture.active=tex;
        var frame=new Texture2D(tex.width,tex.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
        frame.Apply();
        if(file!=null)File.WriteAllBytes(Path.Combine(Dir,file+".jpg"),frame.EncodeToJPG(96));
        var pixels=frame.GetPixels32();
        Destroy(frame);
        RenderTexture.active=last;
        return pixels;
    }

    IEnumerator Start() {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=60;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        Directory.CreateDirectory(Dir);
        yield return null;
        var plan=StationLayout.Generate(317493);
        var s=new Station3D(plan);
        var eye=Read<Camera>(s,"eye");
        var desk=Read<Camera>(s,"cctv");
        var feed=new StationWatch{tick=45};
        var pilot=Read<Renderer[]>(s,"pilots");
        var bar=Read<Renderer[]>(s,"tallies");
        var servo=Read<AudioSource>(s,"servo");
        var method=typeof(Station3D).GetMethod("UpdateBayReadings",Flags);
        s.SetWatch(feed);
        foreach(var key in new[]{"takeFeed","dropFeed"}) {
            var clip=Read<AudioClip>(s,key);
            float[] data=new float[clip.samples];
            Check(clip.GetData(data,0),"missing relay audio");
            using var f=new BinaryWriter(File.Create(Path.Combine(Dir,key+".pcm")));
            foreach(float v in data)f.Write((short)(v*32767));
        }
        for(int n=0;n<10;n++) {
            Check(pilot[n] && bar[n],"missing model components "+n);
            int i=n-3;
            int tile=i<0?plan.Relays[n]:NightWatch.Site(plan,i).tile;
            var mount=pilot[n].transform.parent;
            var dir=mount.position-new Vector3(StationLayout.X(tile)*StationLayout.TileMeters,
                StationLayout.Floor(tile)*StationLayout.FloorHeight+1.57f,-StationLayout.Y(tile)*StationLayout.TileMeters);
            s.SnapPlayerPosition();
            s.SetFacing(0);
            s.LookBy(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,-Mathf.Atan2(dir.y,Mathf.Sqrt(dir.x*dir.x+dir.z*dir.z))*Mathf.Rad2Deg);
            // Let the action and the skinned glove both reach their pose.
            // A second manual render in one frame can reuse the old skin.
            float settle=Time.realtimeSinceStartup+.65f;
            do {
                s.Explore(tile,n,false,false,true);
                yield return null;
            } while(Time.realtimeSinceStartup<settle);
            Shot(eye,"idle"+n);
            Check(bar[n].sharedMaterial==Read<Material>(s,"idleGlass"),"started live");
            void Live(bool active) {
                if(i<0)method.Invoke(s,new object[]{new[]{new StationPlayer{link=active?n+1:0}}});
                else s.SetWatch(feed,active?1<<i:0);
            }
            typeof(Station3D).GetField("quietUntil",Flags).SetValue(s,0f);
            servo.clip=null;
            Live(true);
            Check(servo.clip==Read<AudioClip>(s,"takeFeed"),"local cue missing "+n);
            float gain=servo.volume;
            var before=Read<float>(s,"quietUntil");
            Live(true);
            Check(Read<float>(s,"quietUntil")==before,"repeated relay");
            s.Explore(tile,n,false,false,true);
            yield return null;
            Shot(eye,"live"+n);
            if(i>=0) {
                var reflection=Read<GameObject[]>(s,"reflectedLight")[i];
                Check(reflection.activeInHierarchy,"no reflected light");
                s.LookBy(0,29);
                settle=Time.realtimeSinceStartup+.65f;
                do {
                    s.Explore(tile,n,false,false,false);
                    yield return null;
                } while(Time.realtimeSinceStartup<settle);
                Shot(eye,"pool"+n);
            }
            for(int j=0;j<bar.Length;j++)Check((bar[j].sharedMaterial==Read<Material>(s,"liveGlass"))==(j==n),"wrong channel");
            typeof(Station3D).GetField("quietUntil",Flags).SetValue(s,0f);
            Live(false);
            Check(servo.clip==Read<AudioClip>(s,"dropFeed"),"release missing");
            if(i>=0) {
                Check(!Read<GameObject[]>(s,"reflectedLight")[i].activeSelf,"lingering reflection");
                s.Explore(tile,n,false,false,false);
                yield return null;
                Shot(eye,"dark"+n);
            }
            s.Explore(StationLayout.SecurityConsole,n,true,false,false);
            yield return null;
            servo.clip=null;
            typeof(Station3D).GetField("quietUntil",Flags).SetValue(s,0f);
            Live(true);
            Check(!servo.clip,"mechanism leaking into feed");
            var a=Shot(desk,"desk"+n);
            mount.gameObject.SetActive(false);
            var b=Shot(desk,null);
            mount.gameObject.SetActive(true);
            Live(false);
            int diff=0;
            for(int j=0;j<a.Length;j++)if(!a[j].Equals(b[j]))diff++;
            Debug.Log($"TALLY {n} position={mount.position} size={bar[n].bounds.size} gain={gain:F4} self={diff}");
            Check(diff==0,"camera self occlusion "+n);
            yield return null;
        }
        s.Dispose();
        Debug.Log("CAMERAS PASS");
        Application.Quit();
    }
}
}
