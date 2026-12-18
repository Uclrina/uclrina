// Only for isolated Windows test builds. Feed the same 60 Hz sequence to all eight rigs.
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace ShiftInspection {
public class MotionTrial : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod] static void Boot()=>new GameObject("Motion audit").AddComponent<MotionTrial>();
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Read<T>(object o,string name)=>(T)o.GetType().GetField(name,Hidden).GetValue(o);
    const float Dt=1f/60;
    const int Frames=150;
    readonly string[] phases={"idle","look","walk","run","radio","stow","distress","recover","watch","mixed","rest"};
    string folder;
    static double Ms(long t)=>1000.0*(Stopwatch.GetTimestamp()-t)/Stopwatch.Frequency;
    static double Quantile(double[] data,float p)=>data[Mathf.CeilToInt(data.Length*p)-1];

    static void Sample(BinaryWriter w,Transform[] nodes,SkinnedMeshRenderer[] skins){
        foreach(var bone in nodes){
            var p=bone.position;
            var q=bone.rotation;
            w.Write(p.x);w.Write(p.y);w.Write(p.z);
            w.Write(q.x);w.Write(q.y);w.Write(q.z);w.Write(q.w);
            w.Write(bone.gameObject.activeInHierarchy?1f:0f);
        }
        foreach(var skin in skins)
            for(int i=0;i<skin.sharedMesh.blendShapeCount;i++)w.Write(skin.GetBlendShapeWeight(i));
    }
    IEnumerator Start(){
        Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
        yield return null;
        folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Frames"));
        Directory.CreateDirectory(folder);
        var plan=StationLayout.Generate(317493);
        var station=new Station3D(plan);
        var players=Enumerable.Range(1,7).Select(i=>new StationPlayer{
            id="p"+i,name="peer"+i,tile=StationLayout.Exit,badge=i,lamp=true,condition=new StationCondition{san=100}
        }).ToArray();
        station.SetPeers(players,"local");
        var rigs=new List<InspectorFieldRig>{Read<InspectorFieldRig>(station,"fieldRig")};
        foreach(DictionaryEntry entry in Read<IDictionary>(station,"peers"))
            rigs.Add(Read<InspectorFieldRig>(entry.Value,"Rig"));
        if(rigs.Count!=8 || rigs.Any(x=>x==null))throw new Exception("Failed to load patrol");
        var nodes=rigs.SelectMany(r=>r.Model.GetComponentsInChildren<Transform>(true)).ToArray();
        var skins=rigs.SelectMany(r=>r.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
        var state=new StationWatch{tick=8,voices=new int[7],beams=new int[7]};
        station.SetWatch(state);
        station.SetFacing(2);
        station.Explore(StationLayout.Exit,0,false,false,true);
        station.AnimatePeers(Dt);
        Debug.Log($"PATROL rigs={rigs.Count} transforms={nodes.Length} skins={skins.Length} shapes={skins.Sum(s=>s.sharedMesh.blendShapeCount)}");
        yield return null;
        using(var w=new BinaryWriter(File.Create(Path.Combine(folder,"poses.bin")))){
            for(int cycle=0;cycle<3;cycle++)foreach(var phase in phases){
                var cpu=new double[Frames];
                long alloc=0;
                for(int t=0;t<Frames;t++){
                    bool run=phase=="run", moving=run||phase=="walk";
                    bool radio=phase=="radio"||phase=="watch";
                    bool torch=phase!="stow" && phase!="distress";
                    bool look=phase=="look" || phase=="radio";
                    float pitch=look?Mathf.Sin(t*.055f)*55:0;
                    var owner=rigs[0].Model.transform.parent;
                    owner.rotation=Quaternion.Euler(0,look?t*2:180,0);
                    var right=owner.right;
                    var v=moving?new Vector3(0,0,run?7:4.4f):Vector3.zero;
                    long before=GC.GetAllocatedBytesForCurrentThread();
                    var start=Stopwatch.GetTimestamp();
                    rigs[0].Advance(Dt,v,radio,torch,run);
                    rigs[0].AimHeldEquipment(pitch,right);
                    for(int j=0;j<7;j++){
                        var p=players[j];
                        bool movingPeer=phase=="mixed" && j<2;
                        p.condition.lost=phase=="distress";
                        p.condition.running=run;
                        p.radio=radio;p.lamp=torch;
                        rigs[j+1].AdvancePeer(Dt,movingPeer?Vector3.left*4.4f:v,p);
                    }
                    cpu[t]=Ms(start);
                    alloc+=GC.GetAllocatedBytesForCurrentThread()-before;
                    if(cycle==0 && (t%5==0||t==Frames-1))Sample(w,nodes,skins);
                    if(t%12==0) yield return null;
                }
                Array.Sort(cpu);
                Debug.Log($"COST {cycle} {phase} median={Quantile(cpu,.5f):F5} p95={Quantile(cpu,.95f):F5} alloc={alloc}");
            }
        }
        station.Dispose();
        yield return null;
        Debug.Log("MOTION COMPLETE");Application.Quit();
    }
}
}
