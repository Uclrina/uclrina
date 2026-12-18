using UnityEngine;
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Diagnostics;
using Debug=UnityEngine.Debug;
namespace ShiftInspection {
public class PacingTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod]static void Boot()=>new GameObject("Patrol cadence").AddComponent<PacingTrial>();
    Camera eye,desk;
    int firstPerson,security;
    void Count(Camera camera) {
        if(camera==eye)firstPerson++;
        if(camera==desk)security++;
    }
    static T Field<T>(object owner,string name)=>(T)owner.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(owner);
    void OnDestroy(){Camera.onPostRender-=Count;}
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        yield return null;
        var plan=StationLayout.Generate(317493);
        var station=new Station3D(plan);
        eye=Field<Camera>(station,"eye");
        desk=Field<Camera>(station,"cctv");
        Camera.onPostRender+=Count;
        var prefs=new StationPreferences();
        prefs.Set(StationPreferences.Setting.Detail,3,false);
        station.ConfigureView(prefs);
        if(station.EyeVideo.width!=1920 || station.EyeVideo.height!=1080)throw new Exception("wrong target");
        var w=new StationWatch{voices=new int[7],beams=new int[7]};
        const int warm=45,record=150;
        var data=new double[7*2*record];
        int cursor=0;
        bool reverse=Environment.GetCommandLineArgs().Contains("-roofFirst");
        Debug.Log("PACING order="+(reverse?"7-1":"1-7"));
        for(int index=0;index<7;index++){
            int floor=reverse?6-index:index;
            var (tile,stand)=NightWatch.Site(plan,floor);
            var players=Enumerable.Range(1,7).Select(i=>new StationPlayer{
                id="p"+i,name="Lin"+i,badge=i,heading=2,lamp=true,
                tile=i==1?tile:StationLayout.Id(1,1,(floor+i-1)%7),condition=new StationCondition{san=100}
            }).ToArray();
            station.SetPeers(players,"me");
            station.SetFacing(0);
            station.LookStep(StationLayout.X(tile)-StationLayout.X(stand),StationLayout.Y(tile)-StationLayout.Y(stand));
            station.LookBy(0,8);
            for(int view=0;view<2;view++){
                bool monitor=view==1;
                station.SnapPlayerPosition();
                var rig=Field<InspectorFieldRig>(station,"fieldRig");
                for(int j=0;j<21;j++)rig.Advance(1f/30,Vector3.zero,false,!monitor && floor!=5);
                for(int i=0;i<warm+record;i++){
                    long start=Stopwatch.GetTimestamp();
                    w.tick=(floor==6?13:5)+i/39;
                    w.voices[2]=w.tick+4;
                    station.SetWatch(w);
                    station.Explore(monitor?40:stand,3+floor,monitor,false,!monitor && floor!=5,floor==4);
                    station.AnimatePeers(1f/60);
                    if(Application.isBatchMode)(monitor?desk:eye).Render();
                    yield return null;
                    if(i>=warm)data[cursor++]=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
                }
            }
        }
        station.Dispose();
        yield return null;yield return null;
        Debug.Log($"PACING eye={firstPerson} monitor={security} samples={cursor} batch={Application.isBatchMode} focused={Application.isFocused}");
        if(firstPerson!=7*(warm+record) || security!=firstPerson)throw new Exception("capture count mismatch");
        string log=Environment.GetCommandLineArgs().SkipWhile(x=>x!="-logFile").Skip(1).First();
        File.WriteAllLines(Path.ChangeExtension(log,"csv"),data.Select((ms,i)=>FormattableString.Invariant($"{(reverse?7-i/(record*2):1+i/(record*2))},{(i/record)%2},{ms:F5}")));
        Debug.Log("PACING DONE");
        Application.Quit();
    }
}
}
