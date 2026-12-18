using UnityEngine;

namespace ShiftInspection {
// One component per gameplay camera, never on the editor overview. Render after
// the poses settle. CCTV can borrow a teammate's lamp but never the desk user's.
[DisallowMultipleComponent]
internal sealed class StationBeam : MonoBehaviour {
    static readonly int Power=Shader.PropertyToID("_StationFlashlight");
    static readonly int Origin=Shader.PropertyToID("_StationEye");
    static readonly int Axis=Shader.PropertyToID("_StationForward");
    static readonly int Map=Shader.PropertyToID("_InspectionDepth");
    static readonly int Projection=Shader.PropertyToID("_InspectionProjection");
    static readonly int Params=Shader.PropertyToID("_InspectionParams");
    static readonly int CrewMap=Shader.PropertyToID("_CrewDepth");
    static readonly int CrewProjection=Shader.PropertyToID("_CrewProjection");
    static readonly int CrewEmitter=Shader.PropertyToID("_CrewEmitter");
    static readonly int CrewAxis=Shader.PropertyToID("_CrewAim");
    Camera source,projector;
    Shader writer;
    RenderTexture depth,crewDepth;
    int excluded;
    bool failed,field;
    internal int Draws { get; private set; }
    internal int CrewDraws { get; private set; }
    internal InspectorFieldRig Partner { get; private set; }
    float fade;
    const float Reach=22f;

    internal void Attach(Camera camera,int excludedLayers,bool isField) {
        source=camera;
        field=isField;
        excluded=excludedLayers;
        writer=Resources.Load<Shader>("InspectionDepth");
        failed=!writer || !writer.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat);
        if(failed && field)Debug.LogWarning("Inspection depth unavailable. Using local unshadowed lamp.");
    }

    internal void Follow(InspectorFieldRig partner,float dt) {
        if(Partner!=partner)fade=0;
        Partner=partner;
        if(partner!=null)fade=Mathf.MoveTowards(fade,1,dt*5);
    }

    bool Prepare(ref RenderTexture map,int size,string label) {
        if(!projector) {
            var node=new GameObject("Inspection light depth");
            node.transform.SetParent(transform.parent,false);
            projector=node.AddComponent<Camera>();
            projector.enabled=false;
            projector.nearClipPlane=.12f;
            projector.farClipPlane=Reach;
            projector.fieldOfView=68f;
            projector.aspect=1f;
            projector.allowMSAA=projector.allowHDR=projector.useOcclusionCulling=false;
            projector.clearFlags=CameraClearFlags.SolidColor;
            projector.backgroundColor=Color.white;
            projector.renderingPath=RenderingPath.Forward;
        }
        if(!map) {
            map=new RenderTexture(size,size,16,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear){
                name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                useMipMap=false,autoGenerateMips=false
            };
        } else if(map.width!=size) {
            projector.targetTexture=null;
            map.Release();
            map.width=map.height=size;
        }
        if(!map.IsCreated() && !map.Create()){
            failed=true;
            Debug.LogWarning("Inspection depth allocation failed. Using local unshadowed lamp.");
            return false;
        }
        projector.targetTexture=map;
        return true;
    }

    void Project(Vector3 origin,Vector3 axis,Vector3 up,int matrixID,int textureID){
        projector.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(axis,up));
        projector.cullingMask=source.cullingMask & ~excluded;
        projector.RenderWithShader(writer,"RenderType");
        var projection=GL.GetGPUProjectionMatrix(projector.projectionMatrix,true);
        Shader.SetGlobalMatrix(matrixID,projection*projector.worldToCameraMatrix);
        Shader.SetGlobalTexture(textureID,projector.targetTexture);
    }

    void OnPreCull() {
        var settings=new Vector4(0,Reach,field?1:0,0);
        Shader.SetGlobalVector(Params,settings);
        if(failed || !source || !source.targetTexture)return;
        int height=source.targetTexture.height;
        if(field && Shader.GetGlobalFloat(Power)>0){
            Vector3 axis=Shader.GetGlobalVector(Axis);
            if(axis.sqrMagnitude>.5f && Prepare(ref depth,height<=540?320:height<=720?512:768,"Inspection depth")){
                Project(Shader.GetGlobalVector(Origin),axis,source.transform.up,Projection,Map);
                Draws++;
                settings.x=1f/depth.width;
            }
        }
        if(!failed && Partner!=null && Partner.Model && Partner.Model.activeInHierarchy && Partner.BeamVisible &&
           Prepare(ref crewDepth,384,"Patrol depth")){
            Vector3 origin=Partner.BeamPosition,axis=Partner.BeamDirection;
            Project(origin,axis,Vector3.up,CrewProjection,CrewMap);
            CrewDraws++;
            Shader.SetGlobalVector(CrewEmitter,new Vector4(origin.x,origin.y,origin.z,fade));
            Shader.SetGlobalVector(CrewAxis,axis);
            settings.w=1f/crewDepth.width;
        }
        Shader.SetGlobalVector(Params,settings);
    }

    void OnPostRender() => Shader.SetGlobalVector(Params,Vector4.zero);

    internal void Release() {
        if(projector)projector.targetTexture=null;
        if(depth){
            Shader.SetGlobalTexture(Map,null);
            depth.Release();
            Destroy(depth);
            depth=null;
        }
        if(crewDepth){
            Shader.SetGlobalTexture(CrewMap,null);
            crewDepth.Release();
            Destroy(crewDepth);
            crewDepth=null;
        }
        Partner=null;
        Shader.SetGlobalVector(Params,Vector4.zero);
    }
}
}
