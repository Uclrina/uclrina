using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;

namespace ShiftInspection {
public class MonitorTrial:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod] static void Boot()=>new GameObject("Monitor test").AddComponent<MonitorTrial>();
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static void Check(bool ok,string reason){ if(!ok)throw new Exception(reason); }
    Texture2D shot;
    byte[] Read(Camera camera,string save=null) {
        var was=RenderTexture.active;
        camera.Render();
        var rt=camera.targetTexture;
        RenderTexture.active=rt;
        if(!shot) shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
        if(save!=null)File.WriteAllBytes(save,shot.EncodeToPNG());
        RenderTexture.active=was;
        return shot.GetRawTextureData();
    }
    IEnumerator Start() {
        yield return null;
        string log=Environment.GetCommandLineArgs().SkipWhile(x=>x!="-logFile").Skip(1).First();
        string dir=Path.GetDirectoryName(log);
        int filtered=0,total=0,different=0;
        for(int step=0;step<32;step++) {
            int seed=step==0?317493:step==1?int.MaxValue:step==2?int.MinValue:unchecked(step*130536401);
            var plan=StationLayout.Generate(seed);
            using(var s=new Station3D(plan)){
                var camera=Field<Camera>(s,"cctv");
                var root=Field<GameObject>(s,"root");
                var people=Enumerable.Range(0,7).Select(i=>new StationPlayer{
                    name="Seat"+i,id="p"+i,badge=i+2,lamp=true,heading=2,
                    tile=NightWatch.Site(plan,i).tile,condition=new StationCondition{san=100}
                }).ToArray();
                var watch=new StationWatch{tick=5,voices=new int[7],beams=new int[7]};
                for(int f=0;f<7;f++){
                    watch.alerts=1<<f;
                    s.SetWatch(watch,0,people);
                    Check(s.SuggestedChannel(0)==f+3 && s.NearbyBands(f)==(1<<(f+2)),"Priority or badge");
                }
                watch.alerts=0;
                int saved=people[1].tile;
                people[1].tile=people[0].tile;
                people[2].condition.lost=true;
                s.SetWatch(watch,0,people);
                Check(s.NearbyBands(0)==12 && !s.CrewNear(1) && !s.CrewNear(2),"Overlap or lost");
                people[1].tile=saved;
                people[2].condition.lost=false;
                s.SetWatch(watch,0,new[]{people[1],people[5]});
                Check(s.SuggestedChannel(8)==8,"Tie");
                s.SetWatch(watch,1<<5,new[]{people[1],people[5]});
                Check(s.SuggestedChannel(8)==4,"Uncovered crew");
                s.SetWatch(watch);
                Check(s.SuggestedChannel(0)==-1,"Stale suggestion");
                s.SetWatch(watch,0,people);
                s.SetPeers(people,"local");
                var all=root.transform.Cast<Transform>().Where(t=>t.name.Contains("Seat"))
                    .SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
                Check(all.Length>100,"Missing actors");
                foreach(int channel in new[]{3,4,5,6,1,7,0,8,9,2}){
                    int level=channel>=3?channel-3:StationLayout.Floor(plan.Relays[channel]);
                    int reference=~(1<<26);
                    for(int i=0;i<7;i++)if(Math.Abs(i-level)>1)reference&=~(1<<(16+i));
                    for(int zoom=0;zoom<(channel<3?1:2);zoom++){
                        s.AdjustLens(zoom==1?NightWatch.Zoom:0);
                        s.Explore(StationLayout.SecurityConsole,channel,true,false,false);
                        s.AnimatePeers(1f/30);
                        yield return null;
                        int active=camera.cullingMask;
                        Check((active&(1<<(16+level)))!=0 && (active&~reference)==0 && (active&(1<<29))!=0,"Bad mask");
                        if(active!=reference)filtered++;
                        var hidden=all.Where(r=>r.forceRenderingOff).ToArray();
                        if(channel<3)Check(hidden.Length==0 && active==reference,"Panel camera changed");
                        if(step==0 && channel==8)Check(active!=reference && hidden.Length>0,"Sixth floor regression");
                        string path=step==0 && zoom==0?Path.Combine(dir,"cam"+channel):null;
                        var after=Read(camera,path==null?null:path+"-new.png");
                        camera.cullingMask=reference;
                        foreach(var r in hidden)r.forceRenderingOff=false;
                        var before=Read(camera,path==null?null:path+"-old.png");
                        foreach(var r in hidden)r.forceRenderingOff=true;
                        camera.cullingMask=active;
                        int diff=0,peak=0;
                        for(int i=0;i<before.Length;i++){
                            int delta=Math.Abs(after[i]-before[i]);
                            if(delta>0)diff++;
                            if(delta>peak)peak=delta;
                        }
                        if(diff>0)different++;
                        total++;
                        Debug.Log($"PAIR seed={seed} channel={channel} zoom={zoom} narrow={active!=reference} hidden={hidden.Length} diff={diff} peak={peak}");
                    }
                }
            }
            yield return null;
        }
        Debug.Log($"MONITOR DONE total={total} narrow={filtered} different={different}");
        Application.Quit(filtered>0 && filtered<total && different==0?0:1);
    }
}
}
