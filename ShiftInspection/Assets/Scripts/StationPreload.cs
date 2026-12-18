using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ShiftInspection {
public sealed partial class ArtWalkthrough {
    Station3D pending;
    StationLayout pendingPlan;

    void DropPreparation() {
        pending?.Dispose();
        pending=null;
        pendingPlan=null;
    }

    // Only publish a complete scene. The session keeps pumping TCP while this
    // runs, including when a late join has no advance notice of the layout.
    void PrepareScene() {
        var next=session.Layout??session.Upcoming;
        if(next==layout) next=null;
        if(pendingPlan!=next) {
            DropPreparation();
            pendingPlan=next;
            // Let the first lobby repaint finish before creating scene objects.
            if(session.Match==null)return;
        }
        if(next==null || pending?.Prepared==true) return;
        double until=Time.realtimeSinceStartupAsDouble+(session.Match==null?.004:.016);
        if(pending==null) {
            pending=new Station3D(next,staged:true);
        }
        pending.AdvanceConstruction(until);
    }

    // Warm shared assets before a seed arrives. Don't start another load batch
    // once the real scene is under construction.
    IEnumerator Start() {
        yield return null;
        hud.Prepare();
        var batch=new List<ResourceRequest>(4);
        foreach(var request in LobbyAssets()){
            batch.Add(request);
            if(batch.Count<4)continue;
            foreach(var load in batch){
                if(!load.isDone)yield return load;
                if(station!=null || pending!=null)yield break;
            }
            batch.Clear();
            yield return null;
            if(station!=null || pending!=null)yield break;
        }
    }

    static IEnumerable<ResourceRequest> LobbyAssets(){
        yield return Resources.LoadAsync<GameObject>("B2Preview/Inspector-FieldRig");
        yield return Resources.LoadAsync<Texture2D>("B2Preview/Inspector-BaseColor");
        yield return Resources.LoadAsync<Texture2D>("B2Preview/texture_pbr_20260108_normal");
        yield return Resources.LoadAsync<Texture2D>("B2Preview/texture_pbr_20260108_roughness");
        yield return Resources.LoadAsync<TextAsset>("B2Preview/Inspector-FieldMotion");
        yield return Resources.LoadAsync<GameObject>("B2Preview/Corridor-Silhouette");
        yield return Resources.LoadAsync<GameObject>("Folklore/FieldPack");
        yield return Resources.LoadAsync<GameObject>("Folklore/PanelDuty");
        foreach(string track in new[]{"Return","Strain","Motor","ReturnPipe","Gust","Monitor","FoleyBrace","FoleyRise"})
            yield return Resources.LoadAsync<AudioClip>("NightAudio/"+track);
        for(int i=0;i<StationLayout.Floors;i++){
            int floor=i+1;
            yield return Resources.LoadAsync<AudioClip>("NightAudio/Encounter"+floor);
            yield return Resources.LoadAsync<GameObject>("Folklore/"+Station3D.ResidentNames[i]);
            yield return Resources.LoadAsync<GameObject>("Folklore/Gate"+floor);
            yield return Resources.LoadAsync<GameObject>("Folklore/Panel"+floor);
            if(floor<StationLayout.Floors){
                yield return Resources.LoadAsync<GameObject>("Folklore/Landing"+floor+(floor+1));
                yield return Resources.LoadAsync<GameObject>("Folklore/Landing"+(floor+1)+floor);
            }
        }
    }
}
}
