using UnityEngine;
using System.Collections.Generic;

namespace ShiftInspection {
internal sealed partial class Station3D {
    // One small local mesh covering at most three graph edges. No world-space
    // overlay through walls, no shadow data and no marker in either CCTV feed.
    const int TrailLayer=26;
    Mesh trail;
    MeshRenderer trailRenderer;
    Material trailInk;
    int firstStep=-1,secondStep=-1,thirdStep=-1,lastStep=-1,flight=-1;
    readonly List<Vector3> trackCorners=new List<Vector3>(160);
    readonly List<Vector2> tracking=new List<Vector2>(160);
    readonly List<int> trackIndices=new List<int>(240);

    void Patch(Vector3 p,Vector3 side,Vector3 along,float phase) {
        int n=trackCorners.Count;
        trackCorners.Add(p-side-along);trackCorners.Add(p-side+along);
        trackCorners.Add(p+side+along);trackCorners.Add(p+side-along);
        tracking.Add(new Vector2(-1,phase));tracking.Add(new Vector2(-1,phase));
        tracking.Add(new Vector2(1,phase));tracking.Add(new Vector2(1,phase));
        trackIndices.Add(n);trackIndices.Add(n+1);trackIndices.Add(n+2);
        trackIndices.Add(n+2);trackIndices.Add(n+3);trackIndices.Add(n);
    }
    void Chevron(Vector3 p,Vector3 ahead,float phase) {
        Vector3 right=Vector3.Cross(Vector3.up,ahead);
        for(int s=-1;s<=1;s+=2) {
            Vector3 edge=right*(s*.113f)-ahead*.091f;
            Patch(p+edge,edge,Vector3.Cross(edge,Vector3.up)*.27f,phase);
        }
    }
    void Segment(int a,int b,float phase) {
        Vector3 p=Tile(a,.042f),q=Tile(b,.042f);
        Vector3 ahead=Vector3.ProjectOnPlane(q-p,Vector3.up).normalized;
        if(StationLayout.Floor(a)==StationLayout.Floor(b)){
            Chevron(p+ahead*.61f,ahead,phase);
            Chevron(p+ahead*2.33f,ahead,phase+.52f);
            return;
        }
        // Trace the flat top of every third tread, not the interpolated walking ramp.
        bool climb=q.y>p.y;
        Vector3 side=Vector3.Cross(Vector3.up,ahead);
        const int steps=18;
        Chevron(p+ahead*1.22f,ahead,phase);
        for(int j=1;j<steps;j+=3) {
            Vector3 at=p+ahead*(StationLayout.LandingRun+StationLayout.StairRun*(j+.5f)/steps);
            at.y=Mathf.Lerp(p.y,q.y,(climb?j+1:j)/(float)steps);
            for(int s=-1;s<=1;s+=2)
                Patch(at+side*(s*.51f),side*.118f,ahead*.033f,phase+.14f+j*.04f);
            if(climb) {
                var riser=at-ahead*.112f-Vector3.up*.124f;
                for(int s=-1;s<=1;s+=2)
                    Patch(riser+side*(s*.51f),side*.118f,Vector3.up*.027f,phase+.14f+j*.04f);
            }
        }
        Chevron(q-ahead*1.17f,ahead,phase+.93f);
    }

    internal void ShowTrail(StationRoute route,bool enabled) {
        int crossing=stairFrom>=0 && !HasArrived(previous)?stairFrom:-1;
        if(!enabled || route.Count==0 || (route.Count==1 && crossing<0)) {
            if(trailRenderer)trailRenderer.enabled=false;
            return;
        }
        if(!trailRenderer) {
            var ink=Resources.Load<Shader>("StationTrail");
            if(!ink)return;
            var holder=new GameObject("Floor wayfinding lights");
            holder.transform.SetParent(root.transform,false);
            holder.layer=TrailLayer;
            trail=new Mesh{name="Visible route segment"};
            trail.MarkDynamic();meshes.Add(trail);
            holder.AddComponent<MeshFilter>().sharedMesh=trail;
            trailRenderer=holder.AddComponent<MeshRenderer>();
            trailInk=new Material(ink);
            trailRenderer.sharedMaterial=trailInk;
            previewMaterials.Add(trailInk);
        }
        trailRenderer.enabled=true;
        trailInk.color=route.Rescue?new Color32(255,84,48,255):route.Backtracking?StationHud.RetreatLight:route.Personal?
            new Color32(87,225,213,255):new Color32(255,178,61,255);
        int a=route[0],b=route.Count>1?route[1]:-1,c=route.Count>2?route[2]:-1,d=route.Count>3?route[3]:-1;
        if(a==firstStep && b==secondStep && c==thirdStep && d==lastStep && crossing==flight)return;
        firstStep=a;secondStep=b;thirdStep=c;lastStep=d;flight=crossing;
        trackCorners.Clear();tracking.Clear();trackIndices.Clear();
        if(crossing>=0)Segment(crossing,a,-1);
        for(int n=0;n<3 && n+1<route.Count;n++) {
            Segment(route[n],route[n+1],n);
            if(StationLayout.Floor(route[n])!=StationLayout.Floor(route[n+1]))break;
        }
        trail.Clear();
        trail.SetVertices(trackCorners);trail.SetUVs(0,tracking);
        trail.SetTriangles(trackIndices,0);
    }
}
}
