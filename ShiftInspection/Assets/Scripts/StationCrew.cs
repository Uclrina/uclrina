using UnityEngine;

namespace ShiftInspection {
internal static class StationCrew {
    static readonly Color32[] bands={
        new(255,255,255,255),new(255,196,70,255),new(74,222,248,255),new(255,122,66,255),
        new(173,140,255,255),new(140,237,102,255),new(255,126,198,255),new(100,150,255,255),new(240,243,224,255)
    };
    internal static Color Ink(int badge) => bands[Mathf.Clamp(badge,0,8)];
    internal static Color Ink(StationPlayer player) => Ink(player.badge);
    internal static bool Home(StationPlayer p)=>StationLayout.IsShelter(p.tile) && p.condition?.lost!=true;
    internal static bool AllHome(StationPlayer[] team) {
        foreach(var p in team) if(!Home(p))return false;
        return team.Length>0;
    }

    // Keep positions stable under roster reordering, including legacy servers without badges.
    internal static int Index(StationPlayer member,StationPlayer[] roster,out int count) {
        count=0;
        int index=0;
        foreach(var p in roster) {
            if(p.tile!=member.tile) continue;
            count++;
            if(p.badge<member.badge || (p.badge==member.badge && string.CompareOrdinal(p.id,member.id)<0)) index++;
        }
        return index;
    }

    internal static bool InContact(StationPlayer local,StationPlayer casualty,StationLayout layout) {
        if(local.id==casualty.id)return true;
        return local.condition?.lost!=true && StationLayout.Floor(casualty.tile)==StationLayout.Floor(local.tile)
            && (casualty.tile==local.tile || layout.CanStep(local.tile,casualty.tile));
    }

    internal static int LocalAid(StationPlayer[] roster,string localId,StationLayout layout) {
        foreach(var local in roster) {
            if(local.id!=localId) continue;
            if(local.condition?.lost==true) return local.condition.aid;
            int progress=0;
            foreach(var p in roster) {
                if(p.condition?.lost==true && InContact(local,p,layout)) progress=Mathf.Max(progress,p.condition.aid);
            }
            return progress;
        }
        return 0;
    }

    // Turning away stops only the beckoning pose. Server contact is positional.
    internal static int FacingAid(StationPlayer helper,StationPlayer[] roster,StationLayout layout) {
        if(helper.condition?.lost==true || helper.radio || helper.panel>0)return 0;
        int aid=0;
        foreach(var p in roster) {
            if(p.condition?.lost!=true || p.condition.aid<=0 || p.tile==helper.tile || !InContact(helper,p,layout))continue;
            int dx=StationLayout.X(p.tile)-StationLayout.X(helper.tile);
            int dy=StationLayout.Y(p.tile)-StationLayout.Y(helper.tile);
            int toward=dx>0?1:dx<0?3:dy>0?2:0;
            if(helper.heading==toward)aid=Mathf.Max(aid,p.condition.aid);
        }
        return aid;
    }
}

internal sealed partial class Station3D {
    // Model space offsets only. Movement, contact and route tests all use the server cell.
    Vector3 CrewOffset(StationPlayer member,StationPlayer[] roster,out Vector3 lamp) {
        int index=StationCrew.Index(member,roster,out int count);
        int tile=member.tile,floor=StationLayout.Floor(tile);
        bool occupied=residents[floor] && (Tile(tile,0)-haunts[floor]).sqrMagnitude<.01f;
        Vector3 forward=occupied?sightLines[floor]:Vector3.forward;
        Vector3 side=Vector3.Cross(Vector3.up,forward);
        if(count==1 && !occupied) {
            int task=System.Array.IndexOf(layout.Relays,tile);
            lamp=task>=0?Vector3.Cross(Vector3.up,Vector3.ProjectOnPlane(mounts[task]-Tile(tile,0),Vector3.up).normalized)*.68f:
                Quaternion.Euler(0,member.heading*90,0)*Vector3.right*.61f;
            return Vector3.zero;
        }
        // Keep the resident's centreline open for the camera, even when the team crowds the cell.
        int pair=index/2;
        float x=(index%2==0?1:-1)*(occupied?(pair<2?.84f:1.22f):(pair<2?.64f:1.16f));
        float z=occupied?pair switch {0=>1.08f,1=>-.82f,2=>.12f,_=>-1.25f}:
            pair switch {0=>.18f,1=>-.79f,2=>1.04f,_=>-.27f};
        if(count>=7) {
            x=(index%2==0?1:-1)*(pair%2==0?.57f:1.28f);
            z=pair switch {0=>1.09f,1=>.55f,2=>-1.09f,_=>-.53f};
        }
        lamp=side*(Mathf.Sign(x)*(Mathf.Abs(x)>1?-.38f:.42f))+forward*.23f;
        return side*x+forward*z;
    }
}
}
