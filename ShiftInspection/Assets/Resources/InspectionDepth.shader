Shader "Hidden/LastShift/InspectionDepth" {
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out { float4 pos:SV_POSITION; float depth:TEXCOORD0; };
            Out vert(float4 vertex:POSITION) {
                Out o;
                o.pos=UnityObjectToClipPos(vertex);
                o.depth=o.pos.w*_ProjectionParams.w;
                return o;
            }
            float frag(Out i):SV_Target { return i.depth; }
            ENDCG
        }
    }
    Fallback Off
}
