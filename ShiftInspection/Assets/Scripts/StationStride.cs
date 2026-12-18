using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    const float Half=Cell*.5f, Radius=.52f, Rail=.88f;
    Vector3 velocity,footing;
    bool steering,fastStride;
    float roll,pace,blockedUntil;
    // World position is integrated every frame. Region changes are a journal
    // for the server, never destinations for the camera or the motor.
    struct Passage {
        internal int target;
        internal bool run;
        internal Vector3 at;
    }
    readonly Queue<Passage> passages=new Queue<Passage>(4);
    int region=-1;
    bool InFlight=>steering && Mathf.Abs(footing.y-Tile(region,1.57f).y)>.001f;

    internal void ClearStride() {
        velocity=Vector3.zero;
        steering=fastStride=false;
        passages.Clear();
        region=-1;
        roll=pace=blockedUntil=0;
    }

    internal void Accepted(int from,int to) {
        if(steering && passages.Count>0 && passages.Peek().target==to) {
            passages.Dequeue();
            return;
        }
        if(steering || !layout.CanStep(from,to) || !HasArrived(from)) SnapPlayerPosition();
    }

    internal void RejectStride() {
        if(passages.Count==0)return;
        var boundary=passages.Peek().at;
        passages.Clear();
        region=previous;
        if(region<0) { ClearStride(); return; }
        Vector3 center=Tile(region,1.57f);
        footing=Vector3.MoveTowards(boundary,center,.03f);
        velocity=Vector3.zero;
        blockedUntil=Time.unscaledTime+.09f;
    }

    static Vector3 BodyOffset(int tile,float x,float z) {
        float h=0;
        if(Mathf.Abs(z)>Half) {
            int other=StationLayout.StairDestination(tile);
            if(other>=0)h=(StationLayout.Floor(other)-StationLayout.Floor(tile))*
                StationLayout.FloorHeight*Mathf.Clamp01((Mathf.Abs(z)-Half)/StationLayout.StairRun);
        }
        return new Vector3(x,h,z);
    }

    int Yaw=>(Mathf.RoundToInt(facing)%360+360)%360;
    internal bool Pose(int player,out int ox,out int oz,out int yaw) {
        var offset=footing-Tile(player,1.57f);
        ox=Mathf.RoundToInt(offset.x*100);
        oz=Mathf.RoundToInt(offset.z*100);
        yaw=Yaw;
        return steering && passages.Count==0 && region==player;
    }

    internal StationMessage NextPassage(int player,bool continuous) {
        if(passages.Count==0)return null;
        var p=passages.Peek();
        var delta=p.at-Tile(p.target,1.57f);
        return new StationMessage{type=continuous?"walk":"move",fromTile=player,tile=p.target,run=p.run,
            ox=Mathf.RoundToInt(delta.x*100),oz=Mathf.RoundToInt(delta.z*100),yaw=Yaw};
    }

    bool Clear(int tile)=>tile>=0 && (shadowState==null || (tile!=shadowState.tile && tile!=shadowState.fromTile));
    bool Passable(int to,int floor) => Clear(to) && StationLayout.Floor(to)==floor;

    void Slide(bool x,float delta) {
        if(Mathf.Abs(delta)<.000001f)return;
        var centre=Tile(region,1.57f);
        int axis=x?0:2, other=x?2:0, floor=StationLayout.Floor(region);
        float old=footing[axis]-centre[axis];
        float along=old+delta, side=footing[other]-centre[other];
        int sign=along>0?1:-1;
        int to=layout.Step(region,x?sign:0,x?0:-sign);
        bool stair=to>=0 && StationLayout.Floor(to)!=floor;
        bool clear=Passable(to,floor);
        float edge=stair?Cell:Half;
        // Only obstruct motion towards a wall, never movement away from it.
        if(stair) clear=Clear(to) && Mathf.Abs(side)<=Rail+.0001f;
        else if(clear && Mathf.Abs(side)>Half-Radius) {
            int across=side>0?1:-1;
            int adjacent=layout.Step(region,x?0:across,x?-across:0);
            int diagonal=layout.Step(to,x?0:across,x?-across:0);
            clear=Passable(adjacent,floor) && Passable(diagonal,floor);
        }
        float limit=clear?edge:Half-Radius;
        if(x && Mathf.Abs(side)>Half-Radius) {
            int next=layout.Step(region,0,side>0?-1:1);
            if(next>=0 && StationLayout.Floor(next)!=floor) {
                limit=Rail;
                clear=false;
            }
        }
        bool cross=clear && Mathf.Abs(along)>edge && passages.Count<4 && Time.unscaledTime>=blockedUntil;
        if(!cross && Mathf.Abs(along)>limit && Mathf.Abs(along)>Mathf.Abs(old))
            along=sign*Mathf.Max(limit,Mathf.Abs(old));
        footing[axis]=centre[axis]+along;
        if(cross) {
            passages.Enqueue(new Passage{target=to,at=footing,run=fastStride && !stair});
            region=to;
        }
    }

    internal void Drive(int player,Vector2 input,bool sprint,float elapsed) {
        if(previous<0 || (!steering && (previous!=player || !HasArrived(player))))return;
        if(!steering) {
            if(input.sqrMagnitude<.0001f)return;
            steering=true;
            region=player;
            footing=shown;
            stairFrom=-1;
        }
        if(input.sqrMagnitude<.0001f) {
            velocity=Vector3.zero;
            fastStride=false;
            return;
        }
        var direction=Quaternion.Euler(0,facing,0)*new Vector3(input.x,0,input.y).normalized;
        for(float left=Mathf.Min(.075f,elapsed);left>.00001f;) {
            float step=Mathf.Min(.01f,left);
            left-=step;
            bool slope=InFlight;
            fastStride=!slope && sprint && input.y>=0;
            float speed=slope?StationLayout.StairSpeed:fastStride?StationLayout.RunSpeed:StationLayout.WalkSpeed;
            var desired=direction*speed;
            if(slope) desired.z*=StationLayout.StairRun/StationLayout.StairSlope;
            float rate=Vector3.Dot(desired,velocity)<0?55:24;
            velocity=Vector3.Lerp(velocity,desired,1-Mathf.Exp(-rate*step));
            Slide(true,velocity.x*step);
            Slide(false,velocity.z*step);
            var center=Tile(region,1.57f);
            footing.y=center.y+BodyOffset(region,0,footing.z-center.z).y;
        }
    }

    void HeadMotion(Vector3 last,float dt,bool monitor) {
        var delta=shown-last;
        float blend=1-Mathf.Exp(-dt*11);
        float speed=dt>.0001f?Mathf.Min(7,delta.magnitude/dt):0;
        float lateral=Vector3.Dot(delta,eye.transform.right)/Mathf.Max(dt,.001f);
        roll=Mathf.Lerp(roll,monitor?0:-Mathf.Clamp(lateral*.22f,-1.1f,1.1f),blend);
        pace=Mathf.Lerp(pace,monitor?0:Mathf.InverseLerp(4.5f,6.8f,speed),blend);
        eye.fieldOfView=72+pace*3.2f;
        eye.transform.rotation=Quaternion.Euler(pitch,facing,roll*CameraBob);
    }
}
}
