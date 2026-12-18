Shader "LastShift/Ground contact" {
 Properties { _Color ("Premultiplied tint", Color) = (0,0,0,.5) }
 SubShader {
  Tags { "Queue"="Transparent-2" "RenderType"="Transparent" }
  ZWrite Off Cull Off Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   float4 _Color;
   Out vert(float4 pos:POSITION) {
    Out o;
    o.pos=UnityObjectToClipPos(pos);
    o.uv=pos.xz;
    return o;
   }
   fixed4 frag(Out i):SV_Target {
    float k=saturate(1-dot(i.uv,i.uv));
    return _Color*k*k*k;
   }
   ENDCG
  }
 }
}
