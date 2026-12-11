using UnityEngine;
using System.Collections.Generic;

namespace ShiftInspection {
/// <summary>Builds the prototype station from the same tile layout as its tested game rules.</summary>
internal sealed class Station3D {
    const float Cell=3.5f;
    readonly GameObject root;
    readonly Camera eye, cctv;
    readonly Transform shadow, inspector;
    readonly Material olive, uniform, skin, reflective, boots, metal, grime;
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly bool artOnly;
    readonly string[] artMap;
    const int BodyLayer=29;
    readonly Transform[] boxes=new Transform[3];
    readonly Vector3[] mounts=new Vector3[3], targets=new Vector3[3];
    readonly Material concrete, steel, floor, stripe, rail, panel, brass, dark, eyes, led;
    readonly Shader shader;
    public readonly RenderTexture EyeVideo, SecurityVideo;
    int previous=-1, previousTurn=-1;
    float facing=90f;
    Vector3 shown;

    static Vector3 Point(int x,int y,float height=0) => new Vector3(x*Cell,height,-y*Cell);
    static Vector3 Tile(int id,float height) => Point(id%ShiftRules.W,id/ShiftRules.W,height);
    public Station3D(bool artOnly=false) {
        this.artOnly=artOnly;
        artMap=StationLayout.ArtMap;
        root=new GameObject("Generated station");
        shader=Resources.Load<Shader>("StationLighting");
        if(!shader || !shader.isSupported) shader=Shader.Find("Standard");
        concrete=Mat("Concrete",new Color32(86,109,111,255));
        steel=Mat("Painted steel",new Color32(45,72,76,255));
        floor=Mat("Wet tile",new Color32(64,80,81,255));
        stripe=Mat("Safety stripes",new Color32(220,155,56,255),.12f);
        rail=Mat("Black conduit",new Color32(25,46,46,255));
        panel=Mat("Enamel lettering",new Color32(255,233,178,255),.9f);
        brass=Mat("Relay housing",new Color32(176,119,54,255));
        dark=Mat("Silhouette",new Color32(24,32,33,255));
        eyes=Mat("Unlit face",new Color32(9,12,14,255));
        led=Mat("Emergency indicator",new Color32(133,234,187,255),1f);
        olive=Mat("Desaturated olive jacket",new Color32(79,89,69,255));
        uniform=Mat("Charcoal workwear",new Color32(42,50,52,255));
        skin=Mat("Face in shadow",new Color32(126,108,87,255));
        reflective=Mat("Faded reflective stripe",new Color32(140,151,117,255),.08f);
        boots=Mat("Boot rubber",new Color32(21,27,29,255));
        metal=Mat("Weathered rail",new Color32(100,109,102,255));
        grime=Mat("Old repair plate",new Color32(53,67,64,255));
        Build();
        shadow=Actor("Faceless silhouette",true);
        inspector=Actor("Night inspector",false);
        foreach(var child in inspector.GetComponentsInChildren<Transform>()) child.gameObject.layer=BodyLayer;
        EyeVideo=new RenderTexture(864,540,24) {name="First-person feed",antiAliasing=1};
        SecurityVideo=new RenderTexture(640,360,24) {name="Security feed",antiAliasing=1};
        eye=Cam("Inspector camera",EyeVideo,72);
        cctv=Cam("Security camera",SecurityVideo,76);
        eye.cullingMask &= ~(1<<BodyLayer);
    }
    Camera Cam(string label,RenderTexture rt,float fov) {
        var go=new GameObject(label); go.transform.SetParent(root.transform,false);
        var c=go.AddComponent<Camera>(); c.targetTexture=rt;
        c.clearFlags=CameraClearFlags.SolidColor; c.backgroundColor=new Color(.018f,.03f,.033f);
        c.nearClipPlane=.045f; c.farClipPlane=90; c.fieldOfView=fov; c.depth=-10; c.allowMSAA=false;
        return c;
    }
    Material Mat(string name,Color color,float glow=0) {
        var m=new Material(shader) {name=name}; m.color=color;
        if(m.HasProperty("_Glow")) m.SetFloat("_Glow",glow);
        return m;
    }
    GameObject Cube(string n,Vector3 at,Vector3 size,Material m,Transform parent=null) {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=n;
        go.transform.SetParent(parent ? parent : root.transform,false);
        go.transform.localPosition=at; go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=m;
        var collider=go.GetComponent<Collider>(); if(collider) collider.enabled=false;
        return go;
    }
    Transform Actor(string name,bool apparition) {
        var t=new GameObject(name).transform;t.SetParent(root.transform,false);
        StationModels.Build(t,apparition,apparition?dark:olive,apparition?boots:uniform,apparition?eyes:skin,reflective,meshes);
        return t;
    }
    bool Open(int x,int y) => artOnly ? StationLayout.Open(artMap,x,y) : ShiftRules.Open(x,y);
    void Cylinder(string name,Vector3 pos,Vector3 size,Material mat,Vector3 rotation) {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(root.transform,false);
        go.transform.localPosition=pos;go.transform.localScale=size;go.transform.localEulerAngles=rotation;
        go.GetComponent<Renderer>().sharedMaterial=mat;go.GetComponent<Collider>().enabled=false;
    }
    void Build() {
        for(int y=0;y<ShiftRules.H;y++) for(int x=0;x<ShiftRules.W;x++) {
            var p=Point(x,y);
            if(!Open(x,y)) {
                bool rim=Open(x+1,y)||Open(x-1,y)||Open(x,y+1)||Open(x,y-1);
                if(!rim) continue;
                Cube("Concrete wall",p+Vector3.up*1.36f,new Vector3(Cell,2.72f,Cell),concrete);
                Cube("Base trim",p+Vector3.up*.17f,new Vector3(Cell+.02f,.23f,Cell+.02f),steel);
                Cube("Safety band",p+Vector3.up*.83f,new Vector3(Cell+.025f,.065f,Cell+.025f),stripe);
                continue;
            }
            Cube("Floor panel",p+Vector3.down*.13f,new Vector3(Cell-.024f,.25f,Cell-.024f),floor);
            Cube("Ceiling panel",p+Vector3.up*2.75f,new Vector3(Cell,.18f,Cell),steel);
            bool eastWest=Open(x-1,y)||Open(x+1,y);
            for(int pipe=0;pipe<3;pipe++) {
                float lateral=.64f+pipe*.22f;
                Cylinder("Overhead pipe "+pipe,p+new Vector3(eastWest?0:lateral,2.45f+pipe*.067f,eastWest?lateral:0),
                    new Vector3(.102f+pipe*.012f,Cell*.5f,.102f+pipe*.012f),pipe==1?metal:rail,
                    eastWest?new Vector3(0,0,90):new Vector3(90,0,0));
            }
            for(int side=0;side<4;side++) {
                int dx=side==0?1:side==2?-1:0,dy=side==1?1:side==3?-1:0;
                if(Open(x+dx,y+dy)) continue;
                Vector3 n=new Vector3(dx,0,-dy),u=Vector3.Cross(Vector3.up,n);
                var edge=p+n*1.70f;
                Vector3 span(float width,float height,float depth) => new Vector3(dx==0?width:depth,height,dx==0?depth:width);
                if((x+y+side)%3==0) {
                    var casing=edge+u*.72f+Vector3.up*1.46f;
                    Cube("Wall circuit box",casing,span(.47f,.61f,.16f),steel);
                    Cube("Green status window",casing-n*.09f+Vector3.up*.15f,span(.32f,.093f,.025f),led);
                    Cube("Wall conduit drop",casing+Vector3.up*.65f,span(.065f,.71f,.068f),rail);
                }
                if((2*x+y+side)%4==0)
                   Cube("Patched concrete panel",edge-u*.68f+Vector3.up*.57f,span(.48f,.55f,.035f),grime);
                if((x+y+side)%5==0) {
                    var frame=edge+Vector3.up*1.05f;
                    Cube("Recessed maintenance door",frame,span(1.40f,2.10f,.10f),rail);
                    for(int s0=-1;s0<=1;s0+=2) {
                        Cube("Door jamb",frame+u*(s0*.75f),span(.11f,2.10f,.17f),metal);
                        for(int k=0;k<5;k++) Cube("Door stripe",frame+u*(s0*.75f)-n*.09f+Vector3.up*(-.72f+k*.33f),span(.115f,.11f,.015f),stripe);
                    }
                    Cube("Door lintel",frame+Vector3.up*1.06f,span(1.59f,.12f,.17f),metal);
                }
            }
            if(artOnly && (x+y*3)%11==0) {
                var side= !Open(x-1,y)?Vector3.left:!Open(x+1,y)?Vector3.right:!Open(x,y-1)?Vector3.forward:!Open(x,y+1)?Vector3.back:Vector3.zero;
                if(side!=Vector3.zero) {
                    var stack=p+side*1.17f;
                    Cube("Service crate",stack+Vector3.up*.24f,new Vector3(.68f,.48f,.68f),steel);
                    Cube("Crate lid",stack+Vector3.up*.48f,new Vector3(.74f,.065f,.74f),metal);
                }
            }
            if((x+y*3)%4==0) {
                Cube("Light housing",p+Vector3.up*2.58f,new Vector3(1.24f,.12f,.23f),steel);
                Cube("Lamp strip",p+Vector3.up*2.505f,new Vector3(1.03f,.035f,.13f),led);
                Cube("Cable tray",p+new Vector3(-.86f,2.54f,0),new Vector3(.12f,.13f,2.6f),rail);
            }
        }
        for(int i=0;i<3;i++) {
            int pos=ShiftRules.Relays[i], x=pos%ShiftRules.W, y=pos/ShiftRules.W;
            var p=Tile(pos,0f); Vector3 offset=Vector3.zero;
            if(!Open(x,y-1)) offset=Vector3.forward*.97f;
            else if(!Open(x,y+1)) offset=Vector3.back*.97f;
            else if(!Open(x+1,y)) offset=Vector3.right*.97f;
            else offset=Vector3.left*.97f;
            Cube("Relay plinth",p+offset+Vector3.up*.38f,new Vector3(.63f,.76f,.63f),steel);
            boxes[i]=Cube("Record box "+(char)('A'+i),p+offset+Vector3.up*.96f,new Vector3(.69f,.41f,.53f),brass).transform;
            Cube("Relay status",new Vector3(0,.53f,0),new Vector3(.7f,.05f,.48f),led,boxes[i]);
            for(int j=0;j<=i;j++) Cube("Channel index",p+offset+new Vector3(-.22f+.2f*j,.68f,.32f),new Vector3(.09f,.102f,.035f),panel);
            Vector3 cameraSide=Vector3.zero;
            if(Open(x-1,y)) cameraSide=Vector3.left;
            else if(Open(x+1,y)) cameraSide=Vector3.right;
            else if(Open(x,y-1)) cameraSide=Vector3.forward;
            else cameraSide=Vector3.back;
            mounts[i]=p+cameraSide*1.60f+Vector3.up*2.31f;
            targets[i]=p+offset*.4f+Vector3.up*.75f;
            Cube("Ceiling camera "+(char)('A'+i),mounts[i]+Vector3.up*.1f,new Vector3(.29f,.19f,.28f),rail);
        }
        if(artOnly) {
            // Camera A looks down the central passage toward the static model.
            mounts[0]=Point(3,5,2.35f)+Vector3.right*.8f;
            targets[0]=Point(5,5,1.22f);
            Cube("Central inspection camera",mounts[0]+Vector3.up*.10f,new Vector3(.29f,.19f,.28f),rail);
        }
        var exit=Tile(ShiftRules.Exit,0f)+Vector3.left*1.55f;
        Cube("Exit shutter",exit+Vector3.up*1.07f,new Vector3(.22f,2.14f,2.35f),steel);
        for(int i=0;i<6;i++) Cube("Shutter slat",exit+new Vector3(.12f,.18f+.31f*i,0),new Vector3(.04f,.07f,2.26f),rail);
        Cube("Exit marker",exit+new Vector3(.17f,2.35f,0),new Vector3(.05f,.2f,1.1f),led);
    }
    public void Reset() { previous=-1; previousTurn=-1; facing=90; }
    public void Turn(float amount) { facing=Mathf.Repeat(facing+amount,360f); }
    public void LookStep(int dx,int dy) { facing=Mathf.Atan2(dx,-dy)*Mathf.Rad2Deg; }
    public Vector2Int Direction(int forward,int right) {
        float angle=(Mathf.Round(facing/90f)*90f)*Mathf.Deg2Rad;
        int x=Mathf.RoundToInt(Mathf.Sin(angle)), y=-Mathf.RoundToInt(Mathf.Cos(angle));
        return new Vector2Int(forward*x-right*y,forward*y+right*x);
    }
    public string Facing => new[]{"北","东","南","西"}[Mathf.RoundToInt(facing/90f)&3];
    public void Tick(ShiftRules g) {
        var target=Tile(g.Position,1.57f); if(previous<0 || g.Turn<previousTurn) shown=target;
        shown=Vector3.MoveTowards(shown,target,Time.unscaledDeltaTime*16f);
        previous=g.Position; previousTurn=g.Turn;
        eye.transform.SetPositionAndRotation(shown,Quaternion.Euler(0,facing,0));
        Shader.SetGlobalVector("_StationEye",shown);
        Shader.SetGlobalVector("_StationForward",eye.transform.forward);
        Shader.SetGlobalFloat("_StationPower",g.Outcome==ShiftRules.Ending.PowerLost ? .12f : g.Remaining<=7 ? .72f+.13f*Mathf.Sin(Time.unscaledTime*7) : 1f);
        int i=g.Selected;
        cctv.transform.SetPositionAndRotation(mounts[i],Quaternion.LookRotation(targets[i]-mounts[i],Vector3.up));
        inspector.SetPositionAndRotation(shown-Vector3.up*1.57f,Quaternion.Euler(0,facing,0));
        var gp=Tile(g.Ghost,0f);
        shadow.SetPositionAndRotation(gp,Quaternion.LookRotation(Vector3.ProjectOnPlane(shown-gp,Vector3.up)+Vector3.right*.001f,Vector3.up));
        for(int r=0;r<3;r++) boxes[r].gameObject.SetActive(!g.Recovered[r]);
    }
    public void Explore(int player,int channel,bool showModels) {
        var target=Tile(player,1.57f); if(previous<0) shown=target;
        shown=Vector3.MoveTowards(shown,target,Time.unscaledDeltaTime*12f);previous=player;
        eye.transform.SetPositionAndRotation(shown,Quaternion.Euler(0,facing,0));
        Shader.SetGlobalVector("_StationEye",shown);
        Shader.SetGlobalVector("_StationForward",eye.transform.forward);
        Shader.SetGlobalFloat("_StationPower",1f);
        cctv.transform.SetPositionAndRotation(mounts[channel],Quaternion.LookRotation(targets[channel]-mounts[channel],Vector3.up));
        inspector.SetPositionAndRotation(shown-Vector3.up*1.57f,Quaternion.Euler(0,facing,0));
        shadow.gameObject.SetActive(showModels);
        shadow.SetPositionAndRotation(Tile(ShiftRules.Id(5,5),0f),Quaternion.Euler(0,-83,0));
    }
    public void Dispose() {
        foreach(var m in new[]{concrete,steel,floor,stripe,rail,panel,brass,dark,eyes,led,olive,uniform,skin,reflective,boots,metal,grime}) Object.Destroy(m);
        foreach(var mesh in meshes) Object.Destroy(mesh);
        Object.Destroy(root); EyeVideo.Release(); SecurityVideo.Release();
        Object.Destroy(EyeVideo); Object.Destroy(SecurityVideo);
    }
}
}
