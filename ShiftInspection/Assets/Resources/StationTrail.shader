Shader "LastShift/Wayfinding" {
 Properties { _Color ("Route",Color)=(1,.84,.53,1) }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Color;
   struct Out { float4 pos:SV_POSITION; float2 route:TEXCOORD0; float3 w:TEXCOORD1; };
   Out vert(appdata_base v){
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.route=v.texcoord.xy;
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   fixed4 frag(Out i):SV_Target {
    float pulse=pow(.5+.5*cos(i.route.y*3.14-_Time.y*5.3),3);
    float edge=1-smoothstep(.71,1,abs(i.route.x));
    float grain=frac(sin(dot(floor(i.w.xz*104),float2(19.81,33.16)))*381.14);
    float distanceFade=saturate((11-length(i.w-_WorldSpaceCameraPos))*.24);
    return fixed4(_Color.rgb*(.84+.34*pulse),edge*(.54+.4*pulse)*(.8+.2*grain)*distanceFade);
   }
   ENDCG
  }
 }
}
