using UnityEngine;
using static ShiftInspection.StationLayout;

namespace ShiftInspection {
public sealed partial class ArtWalkthrough {
    bool deskPlan;
    static readonly Color CautionInk=new Color32(255,95,50,255);
    StationLayout deskLayout;
    int deskFloor=-1;
    (int tile,int camera) deskSite;

    static void CrossOut(float x,float y,float size) {
        var prior=GUI.matrix;
        GUI.matrix=prior*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),new Vector3(size,size,1));
        Fill(new Rect(-11,-2.5f,22,5),Panel);
        Fill(new Rect(-2.5f,-11,5,22),Panel);
        Fill(new Rect(-10,-1.5f,20,3),CautionInk);
        Fill(new Rect(-1.5f,-10,3,20),CautionInk);
        GUI.matrix=prior;
    }

    void WarningTime(float x,float y) {
        var state=session.Match;
        int ticks=state.cautionUntil-state.watch.tick;
        Fill(new Rect(x,y,125,30),Panel);
        CrossOut(x+15,y+15,.86f);
        for(int n=0;n<8;n++)
            Fill(new Rect(x+31+11*n,y+10,8,10),ticks*8>n*NightWatch.CautionTicks?CautionInk:Color.gray);
    }

    // This is the operator's judgement, never a sensor. Only draw the camera
    // axis, permanent fixtures and information already on the crew's paper map.
    void DrawDeskPlan(Rect viewport) {
        if(channel<3)return;
        int floor=channel-3,marked=session.Match.Caution;
        float x=viewport.xMin+24,y=viewport.yMin+24;
        var switcher=new Rect(x,y,48,48);
        Fill(switcher,Panel);
        for(int i=0;i<9;i++)Fill(new Rect(x+9+i%3*11,y+9+i/3*11,8,8),deskPlan?Mint:TextColor);
        CrossOut(x+33,y+33,.85f);
        if(GUI.Button(switcher,GUIContent.none,GUIStyle.none))deskPlan=!deskPlan;
        if(marked>=0) {
            WarningTime(x+56,y);
            for(int n=0;n<Floors;n++)Fill(new Rect(x+58+n*18,y+35,13,4),n==Floor(marked)?CautionInk:Panel);
        }
        if(!deskPlan)return;
        if(deskLayout!=layout || deskFloor!=floor) {
            deskFloor=floor;
            deskLayout=layout;
            deskSite=NightWatch.Site(layout,floor);
        }
        const int step=24;
        x+=108;y+=64;
        Fill(new Rect(x-10,y-10,step*W+18,step*H+18),Panel);
        for(int row=0;row<H;row++)for(int col=0;col<W;col++) {
            int tile=Id(col,row,floor);
            var cell=new Rect(x+col*step,y+row*step,22,22);
            if(!layout.Open(tile)) {
                Fill(cell,new Color32(14,24,26,255));
                continue;
            }
            bool allow=!IsShelter(tile) && (marked<0 || tile==marked);
            int taskIndex=System.Array.IndexOf(layout.Relays,tile);
            Color ink=taskIndex>=0?Station3D.LandmarkColors[taskIndex]:
                IsShelter(tile)?new Color32(57,96,121,255):new Color32(62,84,83,255);
            Fill(cell,allow && cell.Contains(Event.current.mousePosition)?Color.Lerp(ink,CautionInk,.54f):ink);
            int landing=StairDestination(tile);
            if(landing>=0)hud.DrawStairMarker(cell,landing>tile,TextColor);
            else if(taskIndex>=0)hud.DrawMapMarker(cell,taskIndex,Panel);
            if(tile==deskSite.camera) {
                hud.DrawMapMarker(cell,-1,Mint);
                int dx=X(deskSite.tile)-col,dy=Y(deskSite.tile)-row;
                for(int j=0;j<4;j++) {
                    int w=dx==0?10-j*2:2,h=dy==0?10-j*2:2;
                    Fill(new Rect(cell.center.x+dx*(11+j*2)-w/2,cell.center.y+dy*(11+j*2)-h/2,w,h),Mint);
                }
            }
            if(session.Match.markUntil>0 && session.Match.markTile==tile)hud.Mark(cell,true);
            if(marked==tile)CrossOut(cell.center.x,cell.center.y,1.35f);
            if(allow && GUI.Button(cell,GUIContent.none,GUIStyle.none))
                session.Send(new StationMessage{type="caution",channel=channel,tile=tile,cautionUntil=session.Match.cautionUntil});
        }
        foreach(var player in session.Roster) {
            int tile=player.tile;
            if(Floor(tile)!=floor)continue;
            float u=x+X(tile)*step+11,v=y+Y(tile)*step+11;
            int slot=StationCrew.Index(player,session.Roster,out int group);
            if(group>1) {
                float angle=slot*2*Mathf.PI/group;
                u+=Mathf.Cos(angle)*8;v+=Mathf.Sin(angle)*8;
            }
            Fill(new Rect(u-5,v-5,10,10),Panel);
            Fill(new Rect(u-3,v-3,6,6),StationCrew.Ink(player));
            if(player.condition?.lost==true)hud.DistressMarker(new Rect(u-7,v-7,14,14));
        }
    }
}

internal sealed partial class Station3D {
    MeshRenderer cautionLight;
    internal void ShowCaution(int tile,int position,bool visible) {
        if(!visible || tile<0 || Floor(tile)!=Floor(position)) {
            if(cautionLight)cautionLight.enabled=false;
            return;
        }
        if(!cautionLight) {
            var shader=Resources.Load<Shader>("StationTrail");
            if(!shader)return;
            var holder=new GameObject("Operator crossing");
            holder.transform.SetParent(root.transform,false);
            holder.layer=TrailLayer;
            trackCorners.Clear();tracking.Clear();trackIndices.Clear();
            for(int s=-1;s<=1;s+=2) {
                Patch(Vector3.zero,new Vector3(-s*.068f,0,.068f),new Vector3(.56f,0,s*.56f),0);
                for(int t=-1;t<=1;t+=2) {
                    Patch(new Vector3(s*.73f,0,t*.53f),Vector3.right*.032f,Vector3.forward*.22f,.3f);
                    Patch(new Vector3(s*.53f,0,t*.73f),Vector3.forward*.032f,Vector3.right*.22f,.3f);
                }
            }
            var symbol=new Mesh{name="Operator warning"};
            symbol.SetVertices(trackCorners);symbol.SetUVs(0,tracking);symbol.SetTriangles(trackIndices,0);
            meshes.Add(symbol);
            holder.AddComponent<MeshFilter>().sharedMesh=symbol;
            var ink=new Material(shader){color=new Color32(255,76,29,255)};
            previewMaterials.Add(ink);
            cautionLight=holder.AddComponent<MeshRenderer>();
            cautionLight.sharedMaterial=ink;
        }
        cautionLight.transform.position=Tile(tile,.053f);
        cautionLight.enabled=true;
    }
}
}
