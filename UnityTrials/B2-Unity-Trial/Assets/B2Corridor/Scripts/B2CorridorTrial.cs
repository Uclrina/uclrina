using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection.Art {
    public sealed class B2CorridorTrial : MonoBehaviour {
        struct Look {
            public readonly string hex; public readonly float wear, scale, gloss, glow;
            public Look(string hex,float wear,float scale=3,float gloss=.21f,float glow=0)
            { this.hex=hex; this.wear=wear; this.scale=scale; this.gloss=gloss; this.glow=glow; }
        }
        static readonly Dictionary<string,Look> Looks=new Dictionary<string,Look> {
            {"Concrete",new Look("#80786B",.43f)}, {"Wall Green",new Look("#526B57",.39f)},
            {"Floor",new Look("#67645A",.41f,4,.42f)}, {"Safety Yellow",new Look("#A9873D",.55f,16)},
            {"Coated steel",new Look("#303730",.27f,4)}, {"Door metal",new Look("#5F665B",.37f,2)},
            {"Old galvanized pipe",new Look("#6E6E61",.31f)}, {"Crate",new Look("#655037",.43f,5)},
            {"Status green",new Look("#80DDB2",0,1,.25f,1.1f)}, {"Lamp diffuser",new Look("#FFE2AA",0,1,.25f,1.4f)}
        };
        readonly List<Material> owned=new List<Material>();
        readonly RenderTexture[] raw=new RenderTexture[2], display=new RenderTexture[2];
        readonly Camera[] cameras=new Camera[2];
        readonly Material[] grades=new Material[2];
        GameObject model; Camera clearCamera; Light torch;
        LightShadows torchShadows=LightShadows.Soft;
        Vector3 origin,right,forward;
        float width,length,scale;
        float x,z,yaw; bool grade=true,warm=true;
        bool ready;
        string error;
        GUIStyle header,detail;
        Color oldAmbient; UnityEngine.Rendering.AmbientMode oldAmbientMode;
        Transform FindPart(string prefix) {
            foreach(var t in model.GetComponentsInChildren<Transform>(true))
                if(t.name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) return t;
            throw new InvalidOperationException("Could not locate FBX part: "+prefix);
        }
        Vector3 P(float x,float z,float y) => origin+(right*x+forward*z+Vector3.up*y)*scale;
        void Awake() {
            try { Setup(); ready=true; }
            catch(Exception ex) { error=ex.Message; Debug.LogException(ex,this); }
        }
        void Setup() {
            var source=Resources.Load<GameObject>("B2Corridor/B2-Corridor");
            var surface=Resources.Load<Shader>("B2Corridor/B2CorridorSurface");
            var filter=Resources.Load<Shader>("B2Corridor/B2FeedLook");
            if(!source || !surface || !filter || !surface.isSupported || !filter.isSupported)
                throw new InvalidOperationException("Missing FBX or shaders. Use the Built-in Render Pipeline.");
            model=Instantiate(source,transform);
            model.name="Imported B2 Corridor (FBX)";
            var floor=FindPart("Concrete floor").GetComponent<Renderer>().bounds;
            var end=FindPart("Far wall").GetComponent<Renderer>().bounds;
            var door=FindPart("Shutter dark surround").position;
            forward=Vector3.ProjectOnPlane(end.center-floor.center,Vector3.up).normalized;
            right=Vector3.Cross(Vector3.up,forward).normalized;
            if(Vector3.Dot(door-floor.center,right)<0)right=-right;
            length=Mathf.Abs(Vector3.Dot(new Vector3(Mathf.Abs(forward.x),0,Mathf.Abs(forward.z)),floor.size));
            width=Mathf.Abs(Vector3.Dot(new Vector3(Mathf.Abs(right.x),0,Mathf.Abs(right.z)),floor.size));
            scale=length/17.5f;
            if(scale<.0001f || Mathf.Abs(width/scale-3.9f)>.25f)
                throw new InvalidOperationException("Corridor dimensions did not match the FBX.");
            // Normalize the imported FBX to meters if the importer used another unit scale.
            model.transform.localScale/=scale;
            floor=FindPart("Concrete floor").GetComponent<Renderer>().bounds;
            origin=new Vector3(floor.center.x,floor.max.y,floor.center.z)-forward*8.75f;
            scale=1;
            var materials=new Dictionary<string,Material>();
            int assignments=0;
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>()) {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++) {
                    if(!slots[i]) continue;
                    var name=slots[i].name;
                    if(!Looks.TryGetValue(name,out var look)) continue;
                    if(!materials.TryGetValue(name,out var material)) {
                        material=new Material(surface) {name=name};
                        owned.Add(material); materials.Add(name,material);
                        if(ColorUtility.TryParseHtmlString(look.hex,out var tint)) material.color=tint;
                        material.SetFloat("_Wear",look.wear); material.SetFloat("_GrainSize",look.scale);
                        material.SetFloat("_Glossiness",look.gloss);material.SetFloat("_Glow",look.glow);
                    }
                    slots[i]=material; assignments++;
                }
                renderer.sharedMaterials=slots;
            }
            if(materials.Count!=Looks.Count) throw new InvalidOperationException("Some FBX material slots were not imported.");
            oldAmbientMode=RenderSettings.ambientMode; oldAmbient=RenderSettings.ambientLight;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.21f,.23f,.20f);
            var screen=new GameObject("Display clear"); screen.transform.SetParent(transform);
            clearCamera=screen.AddComponent<Camera>(); clearCamera.clearFlags=CameraClearFlags.SolidColor;
            clearCamera.backgroundColor=new Color(.034f,.052f,.049f); clearCamera.cullingMask=0;clearCamera.depth=-10;
            for(int i=0;i<2;i++) {
                var cam=new GameObject(i==0?"Inspector":"Fixed CCTV");cam.transform.SetParent(transform);
                var c=cam.AddComponent<Camera>();cameras[i]=c;c.enabled=false;c.fieldOfView=i==0?57:63;
                c.nearClipPlane=.045f;c.farClipPlane=36;c.clearFlags=CameraClearFlags.SolidColor;
                c.backgroundColor=new Color(.027f,.032f,.030f);c.allowHDR=false;
                raw[i]=Feed("Raw "+i,24);display[i]=Feed("Display "+i,0);c.targetTexture=raw[i];
                grades[i]=new Material(filter);owned.Add(grades[i]);grades[i].SetFloat("_CCTV",i);
            }
            Pose(cameras[1].transform,P(-1.46f,2.10f,2.30f),P(.19f,9.4f,1.12f));
            LightAt("Entry fill",LightType.Point,P(-.1f,1.1f,2.5f),Color.white,.32f,6f);
            foreach(float place in new[]{8.6f,15f}) {
                var pendant=LightAt("Warm ceiling lamp",LightType.Point,P(.24f,place,2.25f),new Color(1,.83f,.66f),1.4f,5.8f);
                pendant.shadows=LightShadows.Soft;
            }
            LightAt("Relay spill",LightType.Point,P(1.45f,4.42f,1.42f),new Color(.42f,1,.62f),.36f,1.5f);
            torch=LightAt("Torch",LightType.Spot,P(0,1,1.4f),new Color(1,.79f,.56f),4.1f,14);
            torch.spotAngle=43; torch.innerSpotAngle=26; torch.shadows=torchShadows;
            ResetView();
            Debug.Log("B2_CORRIDOR_READY | meshes="+model.GetComponentsInChildren<MeshFilter>().Length+" | material slots="+assignments);
        }
        static RenderTexture Feed(string name,int depth) {
            var rt=new RenderTexture(704,704,depth,RenderTextureFormat.ARGB32) {name=name,filterMode=FilterMode.Bilinear};
            rt.Create();return rt;
        }
        Light LightAt(string name,LightType type,Vector3 at,Color color,float intensity,float range) {
            var obj=new GameObject(name);obj.transform.SetParent(transform);obj.transform.position=at;
            var l=obj.AddComponent<Light>();l.type=type;l.color=color;l.intensity=intensity;l.range=range;
            l.renderMode=LightRenderMode.ForcePixel;return l;
        }
        static void Pose(Transform t,Vector3 at,Vector3 target) {
            t.SetPositionAndRotation(at,Quaternion.LookRotation(target-at,Vector3.up));
        }
        void ResetView() {x=-.62f;z=1.02f;yaw=4.9f;}
        void Update() {
            if(!ready)return;
#if ENABLE_LEGACY_INPUT_MANAGER
            float dz=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            float dx=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float turn=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
            z=Mathf.Clamp(z+dz*Time.deltaTime*2.1f,.72f,16.1f);
            x=Mathf.Clamp(x+dx*Time.deltaTime*1.55f,-1.04f,1.04f);
            yaw=Mathf.Clamp(yaw+turn*Time.deltaTime*69,-95,95);
            if(Input.GetKeyDown(KeyCode.F))grade=!grade;
            if(Input.GetKeyDown(KeyCode.T))warm=!warm;
            if(Input.GetKeyDown(KeyCode.R))ResetView();
#endif
        }
        void LateUpdate() {
            if(!ready)return;
            var at=P(x,z,1.53f);
            float a=yaw*Mathf.Deg2Rad;
            var heading=forward*Mathf.Cos(a)+right*Mathf.Sin(a);
            Pose(cameras[0].transform,at,at+heading*9-Vector3.up*.32f);
            var spot=at+right*.15f+heading*.24f-Vector3.up*.17f;
            Pose(torch.transform,spot,at+heading*5f-Vector3.up*1.44f);
            torch.enabled=warm;
            var old=RenderTexture.active;
            try {
                for(int i=0;i<2;i++) {
                    cameras[i].Render();
                    if(grade)Graphics.Blit(raw[i],display[i],grades[i],0);
                    else Graphics.Blit(raw[i],display[i]);
                }
            } finally {RenderTexture.active=old;}
        }
        void OnGUI() {
            if(!ready) { if(error!=null)GUI.Label(new Rect(20,20,Screen.width-40,72),"B2 LOAD ERROR: "+error);return; }
            if(header==null) {
                header=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold};
                header.normal.textColor=new Color(.84f,.89f,.82f);
                detail=new GUIStyle(GUI.skin.label){fontSize=13};detail.normal.textColor=new Color(.72f,.83f,.74f);
            }
            float side=Mathf.Max(48,Mathf.Min((Screen.width-52)*.5f,Screen.height-132));
            float l=(Screen.width-(side*2+12))*.5f, r=l+side+12;
            GUI.Label(new Rect(l,12,510,28),"B2 CORRIDOR / UNITY VISUAL TEST",header);
            GUI.Label(new Rect(l,48,side,24),"INSPECTOR / WARM TORCH",detail);
            GUI.Label(new Rect(r,48,side,24),"CAM B / 02:17",detail);
            GUI.DrawTexture(new Rect(l,73,side,side),display[0],ScaleMode.ScaleToFit,false);
            GUI.DrawTexture(new Rect(r,73,side,side),display[1],ScaleMode.ScaleToFit,false);
            float y=side+82;
            if(GUI.Button(new Rect(l,y,124,25),grade?"Filter: ON":"Filter: OFF"))grade=!grade;
            if(GUI.Button(new Rect(l+130,y,111,25),warm?"Torch: ON":"Torch: OFF"))warm=!warm;
            if(GUI.Button(new Rect(l+247,y,87,25),"Reset"))ResetView();
            GUI.Label(new Rect(l,y+28,570,21),"WASD move  |  Q/E turn  |  F filter  |  T torch  |  R reset",detail);
        }
        void OnDestroy() {
            if(ready){RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientLight=oldAmbient;}
            foreach(var c in cameras)if(c)c.targetTexture=null;
            foreach(var r in raw)if(r){r.Release();Destroy(r);}
            foreach(var r in display)if(r){r.Release();Destroy(r);}
            foreach(var m in owned)if(m)Destroy(m);
        }
    }
}
