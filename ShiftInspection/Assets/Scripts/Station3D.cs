using UnityEngine;
using System.Collections.Generic;

namespace ShiftInspection {
/// <summary>Builds the prototype station from the same tile layout as its tested game rules.</summary>
internal sealed partial class Station3D : System.IDisposable {
    const float Cell=StationLayout.TileMeters;
    const HideFlags OverviewFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild|HideFlags.NotEditable;
    readonly GameObject root;
    Camera eye, cctv;
    StationBeam beam,deskBeam;
    Transform shadow, inspector;
    GameObject inspectorRig;
    InspectorFieldRig fieldRig;
    AnimationClip radioPress;
    Transform radioButton;
    Vector3 radioButtonRest;
    float radioPressTime;
    readonly Material olive, uniform, skin, reflective, boots, metal, grime;
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly List<Material> previewMaterials=new List<Material>();
    Material inspectorSurface;
    readonly bool artOnly,editorOverview;
    readonly StationLayout layout;
    const int SecurityOnlyLayer=29;
    const string RigResource="B2Preview/Inspector-Rigged";
    const float PressContactTime=5f/30f;
    readonly Transform[] boxes=new Transform[3];
    readonly Vector3[] mounts=new Vector3[3], targets=new Vector3[3];
    readonly Material concrete, steel, floor, stripe, rail, panel, brass, dark, eyes, led;
    readonly Shader shader;
    readonly Texture3D grain;
    public RenderTexture EyeVideo {get; private set;}
    public RenderTexture SecurityVideo {get; private set;}
    internal (bool lampHeld,bool lampLit,bool radioHeld,bool radioPressed) HeldEquipment =>
        fieldRig!=null?(fieldRig.LampHeld,fieldRig.BeamVisible,fieldRig.RadioHeld,fieldRig.RadioPressed):default;
    int previous=-1, previousTurn=-1, stairFrom=-1;
    float facing=90f, pitch;
    Vector3 shown;

    static Vector3 Point(int x,int y,float height=0) => new Vector3(x*Cell,height,-y*Cell);
    static Vector3 Tile(int id,float height) => Point(StationLayout.X(id),StationLayout.Y(id),
        StationLayout.Floor(id)*StationLayout.FloorHeight+height);
    internal static Bounds OverviewBounds => new Bounds(
        new Vector3((StationLayout.W-1)*Cell*.5f,StationLayout.Floors*StationLayout.FloorHeight*.5f,
            -(StationLayout.H-1)*Cell*.5f),
        new Vector3(StationLayout.W*Cell,StationLayout.Floors*StationLayout.FloorHeight+3,StationLayout.H*Cell));
    internal Bounds SelectOverviewFloor(int level) {
        for(int i=0;i<stories.Length;i++) stories[i].gameObject.SetActive(level<0 || level==i);
        inspector.gameObject.SetActive(level<=0);
        shadow.gameObject.SetActive(level<0 || level==StationLayout.Floor(layout.Shadow));
        return level<0?OverviewBounds:new Bounds(
            new Vector3(OverviewBounds.center.x,level*StationLayout.FloorHeight+1.5f,OverviewBounds.center.z),
            new Vector3(OverviewBounds.size.x,4.5f,OverviewBounds.size.z));
    }
    IEnumerator<int> construction;
    internal bool Prepared => construction==null;
    internal int StoriesReady {get; private set;}
    public Station3D(StationLayout layout=null,Transform overviewParent=null,bool staged=false) {
        this.layout=layout;
        artOnly=layout!=null;
        editorOverview=overviewParent!=null;
        root=new GameObject(editorOverview?"Residential building overview":artOnly?"Residential building":"Generated station");
        if(editorOverview) root.transform.SetParent(overviewParent,true);
        shader=Resources.Load<Shader>(artOnly?"StationIndustrial":"StationLighting");
        if(!shader || !shader.isSupported) shader=Resources.Load<Shader>("StationLighting");
        if(!shader || !shader.isSupported) shader=Shader.Find("Standard");
        if(artOnly && SystemInfo.supports3DTextures && SystemInfo.SupportsTextureFormat(TextureFormat.R8))
            grain=Resources.Load<Texture3D>("ResidenceGrain");
        concrete=Mat("Concrete",artOnly?new Color32(145,142,129,255):new Color32(86,109,111,255));
        steel=Mat("Painted steel",artOnly?new Color32(83,88,75,255):new Color32(45,72,76,255));
        floor=Mat("Wet tile",artOnly?new Color32(105,103,91,255):new Color32(64,80,81,255));
        stripe=Mat("Safety stripes",artOnly?new Color32(197,149,50,255):new Color32(220,155,56,255),artOnly?0:.12f);
        rail=Mat("Black conduit",artOnly?new Color32(57,60,54,255):new Color32(25,46,46,255));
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
        if(concrete.HasProperty("_WallPaint")) concrete.SetFloat("_WallPaint",1);
        if(floor.HasProperty("_Floor")) floor.SetFloat("_Floor",1);
        construction=Construct().GetEnumerator();
        if(staged) return;
        while(!Prepared) AdvanceConstruction(double.PositiveInfinity);
        if(!editorOverview) BeginPlay();
    }

    internal void AdvanceConstruction(double until) {
        while(construction!=null) {
            if(!construction.MoveNext()) {
                construction.Dispose();
                construction=null;
                return;
            }
            if(Time.realtimeSinceStartupAsDouble>=until) return;
        }
    }

    IEnumerable<int> Construct() {
        if(artOnly) {
            foreach(int level in BuildResidence()) yield return level;
            BuildResidents();
            InstallCameras();
            yield return 0;
        }
        else Build();
        shadow=Actor("Faceless silhouette",true);
        foreach(var part in shadow.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer=SecurityOnlyLayer;
        if(artOnly) shadow.SetPositionAndRotation(Tile(layout.Shadow,0f),Quaternion.Euler(0,-83,0));
        inspector=Actor("Night inspector",false);
        if(editorOverview) {
            PlaceArtActors(Tile(StationLayout.Exit,0f));
            foreach(var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.hideFlags=OverviewFlags;
            yield break;
        }
        yield return 0;
        if(artOnly) AssignStories();
        if(!inspectorRig) {
            foreach(var child in inspector.GetComponentsInChildren<Transform>()) child.gameObject.layer=SecurityOnlyLayer;
        }
        EyeVideo=new RenderTexture(artOnly?1280:864,artOnly?720:540,24) {name="First-person feed",antiAliasing=1};
        SecurityVideo=new RenderTexture(artOnly?960:640,artOnly?540:360,24) {name="Security feed",antiAliasing=1};
        eye=Cam("Inspector camera",EyeVideo,72);
        cctv=Cam("Security camera",SecurityVideo,76);
        eye.enabled=cctv.enabled=false;
        eye.cullingMask &= ~(1<<SecurityOnlyLayer);
        if(artOnly) {
            beam=eye.gameObject.AddComponent<StationBeam>();
            deskBeam=cctv.gameObject.AddComponent<StationBeam>();
            int ignore=(1<<SecurityOnlyLayer)|(1<<TrailLayer)|(1<<MonitorSurfaceLayer);
            beam.Attach(eye,ignore,true);
            deskBeam.Attach(cctv,ignore,false);
            eye.gameObject.AddComponent<StationOptics>();
            eye.aspect=EyeVideo.width/(float)EyeVideo.height;
            feed=cctv.gameObject.AddComponent<SecurityFeedEffect>();
            SetNightSky();
            PrepareShadowAudio();
            yield return 0;
            PrepareAmbience();
            PrepareEncounters();
            PrepareFootsteps();
        }
    }
    internal void BeginPlay() {
        eye.enabled=true;
        cctv.enabled=!artOnly;
        if(artOnly) StartAmbience();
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
        if(grain && m.HasProperty("_Grain")) {
            m.SetTexture("_Grain",grain);
            m.SetVector("_GrainStep",new Vector4(1f/grain.width,1f/grain.height,1f/grain.depth,0));
            m.EnableKeyword("RESIDENCE_GRAIN");
        }
        if(m.HasProperty("_Glow")) m.SetFloat("_Glow",glow);
        if(editorOverview && m.HasProperty("_EditorOverview")) m.SetFloat("_EditorOverview",1);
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
        if(artOnly && ImportActor(t,apparition)) return t;
        StationModels.Build(t,apparition,apparition?dark:olive,apparition?boots:uniform,apparition?eyes:skin,reflective,meshes);
        return t;
    }
    bool ImportActor(Transform parent,bool apparition) {
        if(!apparition && ImportInspectorRig(parent)) return true;
        string path=apparition?"Corridor-Silhouette":"Inspector-Brighter";
        var source=Resources.Load<GameObject>("B2Preview/"+path);
        if(!source) return false;
        var model=Object.Instantiate(source,parent,false);
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0) {
            model.SetActive(false);
            DestroyOwned(model);
            return false;
        }
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if(bounds.size.y<.001f) {
            model.SetActive(false);
            DestroyOwned(model);
            return false;
        }
        float scale=(apparition?1.87f:1.75f)/bounds.size.y;
        var feet=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        model.transform.localPosition=(model.transform.localPosition-parent.InverseTransformPoint(feet))*scale;
        model.transform.localScale*=scale;
        foreach(var renderer in renderers) ApplyActorSurface(renderer,apparition?dark:InspectorSurface());
        return true;
    }
    Material InspectorSurface() {
        if(inspectorSurface) return inspectorSurface;
        inspectorSurface=Mat("Inspector base color",Color.white);
        var texture=Resources.Load<Texture2D>("B2Preview/Inspector-BaseColor");
        if(texture) inspectorSurface.mainTexture=texture;
        if(inspectorSurface.HasProperty("_ClothNormal")) {
            inspectorSurface.SetTexture("_ClothNormal",Resources.Load<Texture2D>("B2Preview/texture_pbr_20260108_normal"));
            inspectorSurface.SetTexture("_Roughness",Resources.Load<Texture2D>("B2Preview/texture_pbr_20260108_roughness"));
            inspectorSurface.DisableKeyword("RESIDENCE_GRAIN");
            inspectorSurface.EnableKeyword("INSPECTOR_CLOTH");
        }
        return inspectorSurface;
    }
    static void ApplyActorSurface(Renderer renderer,Material surface) {
        var slots=renderer.sharedMaterials;
        for(int i=0;i<slots.Length;i++) slots[i]=surface;
        renderer.sharedMaterials=slots;
    }
    bool ImportInspectorRig(Transform parent) {
        fieldRig=InspectorFieldRig.Load(parent,InspectorSurface(),SecurityOnlyLayer,previewMaterials);
        if(fieldRig!=null) {
            inspectorRig=fieldRig.Model;
            return true;
        }
        var source=Resources.Load<GameObject>(RigResource);
        if(!source) return false;
        var clip=System.Array.Find(Resources.LoadAll<AnimationClip>(RigResource),
            candidate=>candidate.name=="RadioPress" ||
                candidate.name.EndsWith("|RadioPress",System.StringComparison.Ordinal));
        var model=Object.Instantiate(source,parent,false);
        var bones=model.GetComponentsInChildren<Transform>();
        var mount=System.Array.Find(bones,bone=>bone.name=="RadioMount");
        var top=mount?mount.Find("RadioTop"):null;
        var back=mount?mount.Find("RadioBack"):null;
        var renderers=model.GetComponentsInChildren<SkinnedMeshRenderer>();
        var torso=System.Array.Find(renderers,renderer=>renderer.name=="Inspector_Torso");
        if(!clip || !mount || !top || !back || !torso || renderers.Length!=3) {
            Debug.LogWarning("The inspector FBX is missing its animation, radio mount or skinned meshes.");
            model.SetActive(false);
            DestroyOwned(model);
            return false;
        }

        var animation=model.GetComponent<Animation>();
        if(animation) {
            animation.playAutomatically=false;
            animation.Stop();
            animation.enabled=false;
        }
        foreach(var renderer in renderers) ApplyActorSurface(renderer,InspectorSurface());
        torso.gameObject.layer=SecurityOnlyLayer;
        inspectorRig=model;
        radioPress=clip;
        radioPress.SampleAnimation(inspectorRig,0);

        var recorder=InspectionEquipment.Build(mount,previewMaterials,meshes,out radioButton);
        recorder.rotation=Quaternion.LookRotation(back.position-mount.position,top.position-mount.position);
        var scale=mount.lossyScale;
        const float radioScale=.57f;
        recorder.localScale=new Vector3(radioScale/scale.x,radioScale/scale.y,radioScale/scale.z);
        radioButtonRest=radioButton.localPosition;
        return true;
    }
    static bool Open(int x,int y) => ShiftRules.Open(x,y);
    void Cylinder(string name,Vector3 pos,Vector3 size,Material mat,Quaternion rotation,Transform parent=null) {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;
        go.transform.SetParent(parent?parent:root.transform,false);
        go.transform.localPosition=pos;go.transform.localScale=size;go.transform.localRotation=rotation;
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
                    eastWest?Quaternion.Euler(0,0,90):Quaternion.Euler(90,0,0));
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
                        for(int k=0;k<5;k++)
                            Cube("Door stripe",frame+u*(s0*.75f)-n*.09f+Vector3.up*(-.72f+k*.33f),
                                span(.115f,.11f,.015f),stripe);
                    }
                    Cube("Door lintel",frame+Vector3.up*1.06f,span(1.59f,.12f,.17f),metal);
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
        var exit=Tile(ShiftRules.Exit,0f)+Vector3.left*1.55f;
        Cube("Exit shutter",exit+Vector3.up*1.07f,new Vector3(.22f,2.14f,2.35f),steel);
        for(int i=0;i<6;i++) Cube("Shutter slat",exit+new Vector3(.12f,.18f+.31f*i,0),new Vector3(.04f,.07f,2.26f),rail);
        Cube("Exit marker",exit+new Vector3(.17f,2.35f,0),new Vector3(.05f,.2f,1.1f),led);
    }
    Material PreviewMaterial(string name,Color color,float glow=0) {
        var material=Mat(name,color,glow);
        previewMaterials.Add(material);
        return material;
    }

    void UpdateRadio(bool pressed) {
        if(!radioPress) return;
        float contact=Mathf.Min(PressContactTime,radioPress.length);
        float time=Mathf.MoveTowards(radioPressTime,pressed?contact:0,Time.unscaledDeltaTime);
        if(time==radioPressTime) return;
        radioPressTime=time;
        radioPress.SampleAnimation(inspectorRig,time);
        float travel=Mathf.InverseLerp(contact*.55f,contact,time);
        radioButton.localPosition=radioButtonRest+Vector3.left*(.009f*travel);
    }

    public void Reset() { previous=-1; previousTurn=-1; facing=90; }
    public void Turn(float amount) { facing=Mathf.Repeat(facing+amount,360f); }
    public void LookStep(int dx,int dy) { facing=Mathf.Atan2(dx,-dy)*Mathf.Rad2Deg; }
    internal void SetFacing(int heading) { facing=heading*90f; pitch=0f; }
    internal void LookBy(float yawDelta,float pitchDelta) {
        Turn(yawDelta);
        pitch=Mathf.Clamp(pitch+pitchDelta,-65f,fieldRig!=null?85f:65f);
    }
    internal void SnapPlayerPosition() {
        previous=-1;
        stairFrom=-1;
        ClearStride();
    }
    internal int GridHeading => Mathf.RoundToInt(facing/90f)&3;

    public Vector2Int Direction(int forward,int right) {
        float angle=GridHeading*90f*Mathf.Deg2Rad;
        int x=Mathf.RoundToInt(Mathf.Sin(angle)), y=-Mathf.RoundToInt(Mathf.Cos(angle));
        return new Vector2Int(forward*x-right*y,forward*y+right*x);
    }
    public string Facing => new[]{"北","东","南","西"}[GridHeading];
    public void Tick(ShiftRules g) {
        var target=Tile(g.Position,1.57f); if(previous<0 || g.Turn<previousTurn) shown=target;
        shown=Vector3.MoveTowards(shown,target,Time.unscaledDeltaTime*16f);
        previous=g.Position; previousTurn=g.Turn;
        eye.transform.SetPositionAndRotation(shown,Quaternion.Euler(0,facing,0));
        Shader.SetGlobalVector("_StationEye",shown);
        Shader.SetGlobalVector("_StationForward",eye.transform.forward);
        Shader.SetGlobalFloat("_StationFlashlight",1f);
        Shader.SetGlobalFloat("_StationPower",g.Outcome==ShiftRules.Ending.PowerLost ? .12f : g.Remaining<=7 ? .72f+.13f*Mathf.Sin(Time.unscaledTime*7) : 1f);
        int i=g.Selected;
        cctv.transform.SetPositionAndRotation(mounts[i],Quaternion.LookRotation(targets[i]-mounts[i],Vector3.up));
        inspector.SetPositionAndRotation(shown-Vector3.up*1.57f,Quaternion.Euler(0,facing,0));
        var gp=Tile(g.Ghost,0f);
        shadow.SetPositionAndRotation(gp,Quaternion.LookRotation(Vector3.ProjectOnPlane(shown-gp,Vector3.up)+Vector3.right*.001f,Vector3.up));
        for(int r=0;r<3;r++) boxes[r].gameObject.SetActive(!g.Recovered[r]);
    }
    public void Explore(int player,int channel,bool viewSecurity,bool radioPressed,bool flashlightOn,bool running=false,
        int san=100,bool servicing=false,bool down=false) {
        if(artOnly) SelectView(player,channel,viewSecurity);
        PulseSignals();
        eye.enabled=!viewSecurity;
        cctv.enabled=viewSecurity;
        var target=Tile(player,1.57f);
        if(previous<0) shown=target;
        if(!steering && previous!=player) stairFrom=StairOrigin(previous,player);
        float dt=Time.unscaledDeltaTime;
        var last=shown;
        float speed=running?StationLayout.RunSpeed:StationLayout.WalkSpeed;
        bool onStairs=steering?InFlight:stairFrom>=0 && (shown-target).sqrMagnitude>.00001f;
        if(onStairs) {
            running=false;
            speed=StationLayout.StairSpeed;
        }
        if(steering) {
            shown=footing;
            running=fastStride && (shown-last).sqrMagnitude>.000001f;
        } else {
            var side=shown.x-target.x;
            shown=FollowTile(shown,stairFrom,player,1.57f,dt*speed);
            if(onStairs) shown.x=target.x+Mathf.MoveTowards(side,0,3*dt);
        }
        previous=player;
        var orientation=Quaternion.Euler(0,facing,0);
        eye.transform.SetPositionAndRotation(shown,Quaternion.Euler(pitch,facing,0));
        HeadMotion(last,dt,viewSecurity);
        UpdateResidents(player,channel,viewSecurity,flashlightOn,running,dt);
        if(artOnly && viewSecurity) FilterMonitor(channel);
        PlaceArtActors(shown-Vector3.up*1.57f);
        float tension=UpdateShadow(player,dt,viewSecurity);
        float lampPower=Mathf.Lerp(1f,.62f,tension)*(1+1.65f*boost);
        Shader.SetGlobalFloat("_StationPower",(viewSecurity?1.58f:1f)*Mathf.Lerp(1f,.47f,tension));
        if(fieldRig!=null) {
            var velocity=dt>0f?Quaternion.Inverse(orientation)*((shown-last)/dt):Vector3.zero;
            fieldRig.AdvanceField(dt,velocity,radioPressed && !viewSecurity,flashlightOn,running,
                viewSecurity || servicing || san<=0?0:localReach,down);
            // Lean forward while looking down to see the jacket and boots.
            float lean=Mathf.SmoothStep(0,.22f,Mathf.InverseLerp(12,78,pitch));
            float drop=fieldRig.HeadDrop;
            eye.transform.position=shown+Vector3.up*(fieldRig.EyeBob*CameraBob-drop)+orientation*Vector3.forward*(lean+.17f*drop);
            fieldRig.SetBodyView(!viewSecurity,inspector.position.y);
            float armPitch=pitch-Mathf.Max(0,pitch-20)*.66f;
            fieldRig.AimHeldEquipment(armPitch,orientation*Vector3.right);
            Shader.SetGlobalVector("_StationEye",fieldRig.BeamPosition);
            Shader.SetGlobalVector("_StationForward",fieldRig.BeamDirection);
            Shader.SetGlobalFloat("_StationFlashlight",!viewSecurity && fieldRig.BeamVisible?lampPower:0f);
        } else {
            Shader.SetGlobalVector("_StationEye",shown+eye.transform.right*.22f-Vector3.up*.22f);
            Shader.SetGlobalVector("_StationForward",(eye.transform.forward-Vector3.up*.28f).normalized);
            Shader.SetGlobalFloat("_StationFlashlight",!viewSecurity && flashlightOn?lampPower:0f);
            UpdateRadio(radioPressed && !viewSecurity);
        }
        if(watch!=null && annunciator && san>0 && !viewSecurity) SignalWatch(player);
        UpdateEncounter(player,flashlightOn,running,viewSecurity,dt);
        MixAmbience(player,san,viewSecurity,servicing,dt);
        MixFootsteps(player,onStairs,running,viewSecurity,servicing,dt);
    }
    public bool HasArrived(int tile) => previous==tile && previous>=0 &&
        (steering?passages.Count==0 && !InFlight:(shown-Tile(tile,1.57f)).sqrMagnitude<.00001f);

    static int StairOrigin(int from,int to) => from>=0 && StationLayout.Floor(from)!=StationLayout.Floor(to) &&
        StationLayout.StairDestination(from)==to?from:-1;

    static Vector3 FollowTile(Vector3 position,int stair,int tile,float height,float meters) {
        Vector3 end=Tile(tile,height);
        if(stair<0) return Vector3.MoveTowards(position,end,meters);
        Vector3 start=Tile(stair,height);
        Vector3 direction=new Vector3(0,0,Mathf.Sign(end.z-start.z));
        const float landing=StationLayout.LandingRun;
        const float run=StationLayout.StairRun;
        float slope=StationLayout.StairSlope;
        float horizontal=Vector3.Dot(position-start,direction);
        float walked=horizontal+Mathf.Clamp01((horizontal-landing)/run)*(slope-run);
        float next=walked+meters;
        if(next>=StationLayout.StairDistance) return end;
        float climb=Mathf.Clamp01((next-landing)/slope);
        horizontal=next-climb*(slope-run);
        return start+direction*horizontal+Vector3.up*((end.y-start.y)*climb);
    }

    void PlaceArtActors(Vector3 playerPosition) {
        inspector.SetPositionAndRotation(playerPosition,Quaternion.Euler(0,facing,0));
    }
    public void SetRecordBoxVisible(int index,bool visible) {
        boxes[index].gameObject.SetActive(visible);
        if(receipts[index]) receipts[index].SetActive(!visible);
    }
    void DestroyOwned(Object item) {
        if(!item) return;
        if(editorOverview) Object.DestroyImmediate(item);
        else Object.Destroy(item);
    }
    public void Dispose() {
        construction?.Dispose();
        construction=null;
        if(beam)beam.Release();
        if(deskBeam)deskBeam.Release();
        if(!editorOverview && artOnly) Shader.SetGlobalVector(LampColor,Vector4.zero);
        foreach(var bed in beds) if(bed) bed.Stop();
        if(root && !editorOverview) root.SetActive(false);
        foreach(var peer in peers.Values) ReleasePeer(peer);
        peers.Clear();
        DisposeSignals();
        DestroyOwned(root);
        DestroyOwned(wallEdges);
        foreach(var m in new[]{concrete,steel,floor,stripe,rail,panel,brass,dark,eyes,led,olive,uniform,skin,reflective,boots,metal,grime}) DestroyOwned(m);
        foreach(var mesh in meshes) DestroyOwned(mesh);
        foreach(var material in previewMaterials) DestroyOwned(material);
        foreach(var clip in replies) DestroyOwned(clip);
        DestroyOwned(shadowRasp);
        DestroyOwned(shadowStairs);
        DestroyOwned(chime);
        DestroyOwned(takeFeed);
        DestroyOwned(dropFeed);
        DestroyOwned(inspectorSurface);
        if(EyeVideo) EyeVideo.Release();
        if(SecurityVideo) SecurityVideo.Release();
        if(entranceImage) entranceImage.Release();
        DestroyOwned(entranceImage);
        DestroyOwned(EyeVideo);
        DestroyOwned(SecurityVideo);
    }
}
}
