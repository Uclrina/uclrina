using UnityEngine;

namespace ShiftInspection {
// Applied to the field camera before the HUD is drawn. The security feed
// keeps its own independent analogue optics.
[RequireComponent(typeof(Camera))]
internal sealed class StationOptics:MonoBehaviour {
    static readonly int Halo=Shader.PropertyToID("_Halo");
    Material glass;
    void Awake(){
        var shader=Resources.Load<Shader>("StationOptics");
        if(shader && shader.isSupported)glass=new Material(shader);
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination){
        if(!glass){Graphics.Blit(source,destination);return;}
        var soft=RenderTexture.GetTemporary(Mathf.Max(1,source.width/4),Mathf.Max(1,source.height/4),0,RenderTextureFormat.ARGB32);
        try{
            soft.filterMode=FilterMode.Bilinear;
            soft.wrapMode=TextureWrapMode.Clamp;
            Graphics.Blit(source,soft,glass,0);
            glass.SetTexture(Halo,soft);
            Graphics.Blit(source,destination,glass,1);
        }finally{
            glass.SetTexture(Halo,null);
            RenderTexture.ReleaseTemporary(soft);
        }
    }
    void OnDestroy(){if(glass)Destroy(glass);}
}
}
