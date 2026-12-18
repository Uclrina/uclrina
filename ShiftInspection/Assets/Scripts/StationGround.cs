using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    Mesh disc;
    Material contact;
    Shader groundShader;
    // Share one plane and one contact material across the patrol.
    Transform Ground(Transform parent,float width,float depth,Material custom=null) {
        if(!disc) {
            groundShader=Resources.Load<Shader>("StationFootprint");
            if(!groundShader) return null;
            disc=new Mesh { name="Soft ground footprint",
                vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)},
                triangles=new[]{0,1,2,0,2,3} };
            disc.RecalculateBounds();
            meshes.Add(disc);
            contact=new Material(groundShader){color=new Color(0,0,0,.63f)};
            previewMaterials.Add(contact);
        }
        var go=new GameObject("Ground contact");
        go.transform.SetParent(parent,false);
        go.transform.localPosition=Vector3.up*.022f;
        go.transform.localScale=new Vector3(width,1,depth);
        go.AddComponent<MeshFilter>().sharedMesh=disc;
        go.AddComponent<MeshRenderer>().sharedMaterial=custom?custom:contact;
        return go.transform;
    }

    // Reserve layers 16–22 only on generated building meshes in the player.
    // Retain adjacent floors for stair openings. Never filter editor overview cameras.
    const int StoryLayer=16;
    int visibleFloor=-1,filteredChannel=-1;
    void AssignStories() {
        for(int i=0;i<stories.Length;i++)
            foreach(var part in stories[i].GetComponentsInChildren<Renderer>(true))
                if(part.gameObject.layer==0) part.gameObject.layer=StoryLayer+i;
    }
    void SelectView(int tile,int channel,bool monitor) {
        int level=monitor?(channel<3?StationLayout.Floor(layout.Relays[channel]):channel-3):StationLayout.Floor(tile);
        if(level==visibleFloor) return;
        visibleFloor=level;
        filteredChannel=-1;
        int mask=~0;
        for(int i=0;i<stories.Length;i++)
            if(Mathf.Abs(i-level)>1) mask&=~(1<<(StoryLayer+i));
        cctv.cullingMask=mask&~(1<<TrailLayer);
        eye.cullingMask=mask&~(1<<SecurityOnlyLayer);
    }

    // The two stairwells are the only openings between interior storeys.
    // A fixed camera can skip adjacent storeys only if both apertures are
    // behind it or fully hidden by a continuous partition. Leave the open
    // terrace, wide equipment views, moving camera and editor overview alone.
    bool floorFeed;
    void FilterMonitor(int channel) {
        if(filteredChannel==channel) return;
        filteredChannel=channel;
        int mask=(eye.cullingMask|(1<<SecurityOnlyLayer))&~(1<<TrailLayer);
        floorFeed=channel>=StationLayout.TaskCount;
        if(floorFeed && visibleFloor<StationLayout.Floors-1) {
            var position=cctv.transform.position;
            var facing=cctv.transform.forward;
            var origin=new Vector2(position.x,-position.z)/Cell;
            var axis=new Vector2(facing.x,-facing.z);
            bool open=false;
            foreach(int column in StationLayout.StairColumns)
                if(MaySeeStairs(origin,axis,column)) { open=true; break; }
            if(!open) {
                const int all=((1<<StationLayout.Floors)-1)<<StoryLayer;
                mask=(mask&~all)|(1<<(StoryLayer+visibleFloor));
            }
        }
        cctv.cullingMask=mask;
    }

    bool MaySeeStairs(Vector2 from,Vector2 axis,int column) {
        const float radius=.57f; // include the rail ends and allow for wall thickness
        var offset=new Vector2(column,4)-from;
        // All lenses have a vertical FOV <= 76 degrees. Even the steepest
        // corner ray points forward in plan when the pitch is below 50 degrees.
        if(axis.sqrMagnitude>.42f && Vector2.Dot(offset,axis) <
            -radius*(Mathf.Abs(axis.x)+Mathf.Abs(axis.y)))return false;
        float span=Mathf.Abs(offset.x),sign=Mathf.Sign(offset.x);
        for(int x=2;x<StationLayout.W-2;x++) {
            float along=(x-from.x)*sign;
            if(along<=0 || along>=span-radius)continue;
            // Project the entire enlarged aperture onto this column. One
            // continuous band of solid cells must cover the full interval.
            float near=along/(span+radius),far=along/(span-radius);
            float low=from.y+Mathf.Min(near*(offset.y-radius),far*(offset.y-radius));
            float high=from.y+Mathf.Max(near*(offset.y+radius),far*(offset.y+radius));
            int first=Mathf.FloorToInt(low+.49f),last=Mathf.FloorToInt(high+.51f);
            bool solid=true;
            for(int y=first;y<=last;y++)
                if(layout.Open(x,y,visibleFloor)) { solid=false; break; }
            if(solid)return false;
        }
        return true;
    }
}
}
