using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Reflection;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace ShiftInspection {
public class GrainTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod] static void Boot()=>new GameObject("Grain QA").AddComponent<GrainTrial>();
    const string Key="RESIDENCE_GRAIN";
    Material[] surfaces;
    static T Field<T>(object owner,string name)=>(T)owner.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(owner);

    void Select(bool lookup) {
        foreach(var mat in surfaces) {
            if(lookup) mat.EnableKeyword(Key);
            else mat.DisableKeyword(Key);
        }
    }
    byte[] Read(Camera camera,string path) {
        var previous=RenderTexture.active;
        camera.Render();
        var rt=camera.targetTexture;
        RenderTexture.active=rt;
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        var rgb=image.GetRawTextureData();
        File.WriteAllBytes(path,image.EncodeToPNG());
        Destroy(image);
        RenderTexture.active=previous;
        return rgb;
    }
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        yield return null;
        var log=Environment.GetCommandLineArgs().SkipWhile(x=>x!="-logFile").Skip(1).First();
        var directory=Path.Combine(Path.GetDirectoryName(log),"Frames");
        using var samples=new StreamWriter(Path.ChangeExtension(log,"csv"));
        var plan=StationLayout.Generate(317493);
        using var station=new Station3D(plan);
        var prefs=new StationPreferences();
        prefs.Set(StationPreferences.Setting.Detail,3,false);
        station.ConfigureView(prefs);
        var texture=Field<Texture3D>(station,"grain");
        var shader=Resources.Load<Shader>("StationIndustrial");
        var cloth=Field<Material>(station,"inspectorSurface");
        surfaces=Resources.FindObjectsOfTypeAll<Material>().Where(m=>m.shader==shader && m.IsKeywordEnabled(Key)).ToArray();
        if(!texture || texture.isReadable || texture.format!=TextureFormat.R8 || texture.mipmapCount!=1 ||
            texture.wrapMode!=TextureWrapMode.Repeat || texture.filterMode!=FilterMode.Bilinear || surfaces.Length<50 ||
            surfaces.Any(mat=>mat.GetTexture("_Grain")!=texture) || !cloth.IsKeywordEnabled("INSPECTOR_CLOTH") || cloth.IsKeywordEnabled(Key))
            throw new Exception("Grain variant or texture missing");
        Debug.Log($"LATTICE {texture.width}x{texture.height}x{texture.depth} materials={surfaces.Length}");
        var watch=new StationWatch{voices=new int[7],beams=new int[7]};
        for(int floor=0;floor<7;floor++) {
            var (tile,stand)=NightWatch.Site(plan,floor);
            station.SetFacing(0);
            station.LookStep(StationLayout.X(tile)-StationLayout.X(stand),StationLayout.Y(tile)-StationLayout.Y(stand));
            station.LookBy(0,floor==3?13:8);
            for(int view=0;view<2;view++){
                bool monitor=view==1;
                var camera=Field<Camera>(station,monitor?"cctv":"eye");
                station.SnapPlayerPosition();
                watch.tick=floor==6?13:5;
                watch.voices[2]=watch.tick+4;
                station.SetWatch(watch);
                var rig=Field<InspectorFieldRig>(station,"fieldRig");
                for(int j=0;j<24;j++)rig.Advance(1f/30,Vector3.zero,false,!monitor && floor!=5);
                station.Explore(monitor?40:stand,3+floor,monitor,false,!monitor && floor!=5);
                yield return null;
                var prefix=Path.Combine(directory,(floor+1)+(monitor?"desk":"eye"));
                Select(false);
                var before=Read(camera,prefix+"-before.png");
                Select(true);
                var after=Read(camera,prefix+"-after.png");
                if(before.Length!=after.Length)throw new Exception("Resolution mismatch");
                long total=0,tail=0;
                for(int i=0;i<after.Length;i++){
                    int delta=Math.Abs(before[i]-after[i]);
                    total+=delta;
                    if(delta>32)tail++;
                }
                float gap=total/(float)after.Length,risk=tail/(float)after.Length;
                Debug.Log(FormattableString.Invariant($"RESIDUAL {floor+1} {view} mean={gap:F4} tail={risk:F6}"));
                if(gap>4 || risk>.01f)throw new Exception("Large material difference");
                // Same still pose, alternating order. Readback never occurs in a timed block.
                for(int pass=0;pass<4;pass++){
                    int mode=pass==1 || pass==2?1:0;
                    Select(mode==1);
                    var durations=new double[80];
                    for(int i=0;i<100;i++){
                        long start=Stopwatch.GetTimestamp();
                        camera.Render();
                        yield return null;
                        if(i>=20)durations[i-20]=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
                    }
                    foreach(double ms in durations)samples.WriteLine(FormattableString.Invariant($"{floor+1},{view},{pass},{mode},{ms:F6}"));
                }
            }
        }
        Debug.Log("GRAIN DONE");
        Application.Quit();
    }
}
}
