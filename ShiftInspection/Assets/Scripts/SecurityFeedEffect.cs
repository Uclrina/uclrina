using UnityEngine;

namespace ShiftInspection {
    [RequireComponent(typeof(Camera))]
    internal sealed class SecurityFeedEffect : MonoBehaviour {
        Material filter;

        void Awake() {
            var shader=Resources.Load<Shader>("StationSecurityFeed");
            if(shader && shader.isSupported) filter=new Material(shader);
        }

        internal void SetLens(int action,float flash) {
            if(!filter) return;
            filter.SetFloat("_Optics",action);
            filter.SetFloat("_Strobe",flash);
        }

        void OnRenderImage(RenderTexture source,RenderTexture destination) {
            if(filter) Graphics.Blit(source,destination,filter);
            else Graphics.Blit(source,destination);
        }

        void OnDestroy() {
            if(filter) Destroy(filter);
        }
    }
}
