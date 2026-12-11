using UnityEngine;

namespace ShiftInspection {
/// <summary>Builds the prototype station from the same tile layout as its tested game rules.</summary>
internal sealed class Station3D {
    const float Cell=3.5f;
    readonly GameObject root;
    readonly Camera eye, cctv;
    readonly Transform shadow;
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
    public Station3D() {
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
        dark=Mat("Silhouette",new Color32(12,16,22,255));
        eyes=Mat("Eye shine",new Color32(233,136,72,255),.9f);
        led=Mat("Emergency indicator",new Color32(133,234,187,255),1f);
        Build();
        shadow=new GameObject("The second inspector").transform;
        shadow.SetParent(root.transform,false);
        Cube("Coat",new Vector3(0,1.07f,0),new Vector3(.72f,1.12f,.44f),dark,shadow);
        Cube("Head",new Vector3(0,1.95f,0),new Vector3(.42f,.44f,.39f),dark,shadow);
        Cube("Eyes",new Vector3(0,1.99f,.203f),new Vector3(.21f,.028f,.018f),eyes,shadow);
        for(int s=-1;s<=1;s+=2) {
            Cube("Leg",new Vector3(s*.21f,.35f,0),new Vector3(.27f,.72f,.29f),dark,shadow);
            Cube("Arm",new Vector3(s*.49f,1.03f,0),new Vector3(.2f,.91f,.22f),dark,shadow);
        }
        EyeVideo=new RenderTexture(864,540,24) {name="First-person feed",antiAliasing=1};
        SecurityVideo=new RenderTexture(640,360,24) {name="Security feed",antiAliasing=1};
        eye=Cam("Inspector camera",EyeVideo,72);
        cctv=Cam("Security camera",SecurityVideo,76);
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
    void Build() {
        for(int y=0;y<ShiftRules.H;y++) for(int x=0;x<ShiftRules.W;x++) {
            var p=Point(x,y);
            if(!ShiftRules.Open(x,y)) {
                bool rim=ShiftRules.Open(x+1,y)||ShiftRules.Open(x-1,y)||ShiftRules.Open(x,y+1)||ShiftRules.Open(x,y-1);
                if(!rim) continue;
                Cube("Concrete wall",p+Vector3.up*1.36f,new Vector3(Cell,2.72f,Cell),concrete);
                Cube("Base trim",p+Vector3.up*.17f,new Vector3(Cell+.02f,.23f,Cell+.02f),steel);
                Cube("Safety band",p+Vector3.up*.83f,new Vector3(Cell+.025f,.065f,Cell+.025f),stripe);
                continue;
            }
            Cube("Floor panel",p+Vector3.down*.13f,new Vector3(Cell-.024f,.25f,Cell-.024f),floor);
            Cube("Ceiling panel",p+Vector3.up*2.75f,new Vector3(Cell,.18f,Cell),steel);
            Cube("Overhead conduit",p+new Vector3(.98f,2.52f,0),new Vector3(.12f,.14f,Cell),rail);
            if((x+y*3)%4==0) {
                Cube("Light housing",p+Vector3.up*2.58f,new Vector3(1.24f,.12f,.23f),steel);
                Cube("Lamp strip",p+Vector3.up*2.505f,new Vector3(1.03f,.035f,.13f),led);
                Cube("Cable tray",p+new Vector3(-.86f,2.54f,0),new Vector3(.12f,.13f,2.6f),rail);
            }
        }
        for(int i=0;i<3;i++) {
            int pos=ShiftRules.Relays[i], x=pos%ShiftRules.W, y=pos/ShiftRules.W;
            var p=Tile(pos,0f); Vector3 offset=Vector3.zero;
            if(!ShiftRules.Open(x,y-1)) offset=Vector3.forward*.97f;
            else if(!ShiftRules.Open(x,y+1)) offset=Vector3.back*.97f;
            else if(!ShiftRules.Open(x+1,y)) offset=Vector3.right*.97f;
            else offset=Vector3.left*.97f;
            Cube("Relay plinth",p+offset+Vector3.up*.38f,new Vector3(.63f,.76f,.63f),steel);
            boxes[i]=Cube("Record box "+(char)('A'+i),p+offset+Vector3.up*.96f,new Vector3(.69f,.41f,.53f),brass).transform;
            Cube("Relay status",new Vector3(0,.53f,0),new Vector3(.7f,.05f,.48f),led,boxes[i]);
            for(int j=0;j<=i;j++) Cube("Channel index",p+offset+new Vector3(-.22f+.2f*j,.68f,.32f),new Vector3(.09f,.102f,.035f),panel);
            Vector3 cameraSide=Vector3.zero;
            if(ShiftRules.Open(x-1,y)) cameraSide=Vector3.left;
            else if(ShiftRules.Open(x+1,y)) cameraSide=Vector3.right;
            else if(ShiftRules.Open(x,y-1)) cameraSide=Vector3.forward;
            else cameraSide=Vector3.back;
            mounts[i]=p+cameraSide*1.60f+Vector3.up*2.31f;
            targets[i]=p+offset*.4f+Vector3.up*.75f;
            Cube("Ceiling camera "+(char)('A'+i),mounts[i]+Vector3.up*.1f,new Vector3(.29f,.19f,.28f),rail);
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
        var gp=Tile(g.Ghost,0f);
        shadow.SetPositionAndRotation(gp,Quaternion.LookRotation(Vector3.ProjectOnPlane(shown-gp,Vector3.up)+Vector3.right*.001f,Vector3.up));
        for(int r=0;r<3;r++) boxes[r].gameObject.SetActive(!g.Recovered[r]);
    }
    public void Dispose() {
        foreach(var m in new[]{concrete,steel,floor,stripe,rail,panel,brass,dark,eyes,led}) Object.Destroy(m);
        Object.Destroy(root); EyeVideo.Release(); SecurityVideo.Release();
        Object.Destroy(EyeVideo); Object.Destroy(SecurityVideo);
    }
}
}
