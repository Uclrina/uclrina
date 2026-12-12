Shader "LastShift/B2 Feed Look" {
 Properties {
    _MainTex ("Camera feed", 2D) = "white" {}
    _CCTV ("CCTV mode", Range(0,1)) = 1
    _Scanline ("Scanline amount", Range(0,0.20)) = 0.085
    _Vignette ("Edge darkening", Range(0,0.6)) = 0.26
    _Rows ("Scanline cycles", Range(60,360)) = 165
 }
 SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass {
       CGPROGRAM
       #pragma vertex vert_img
       #pragma fragment frag
       #include "UnityCG.cginc"
       sampler2D _MainTex;
       float _CCTV,_Scanline,_Vignette,_Rows;
       float3 toDisplay(float3 c) {
       #if defined(UNITY_COLORSPACE_GAMMA)
          return saturate(c);
       #else
          return LinearToGammaSpace(saturate(c));
       #endif
       }
       float3 fromDisplay(float3 c) {
       #if defined(UNITY_COLORSPACE_GAMMA)
          return saturate(c);
       #else
          return GammaToLinearSpace(saturate(c));
       #endif
       }
       fixed4 frag(v2f_img i) : SV_Target {
          float2 uv=i.uv;
          float3 src=toDisplay(tex2D(_MainTex,uv).rgb);
          float lum=dot(src,float3(.2126,.7152,.0722));
          float edge=smoothstep(.25,1.05,length((uv-.5)*1.52));
          float lines=1-_Scanline*(.5+.5*cos(uv.y*_Rows*6.2831853));
          float3 green=lerp(src,float3(.765,1.035,.865)*(.014+lum*1.04),.81);
          green*=lines*(1-edge*_Vignette);
          float3 inspector=src*lerp(float3(1.045,1.015,.969),float3(.978,1.00,.989),1-smoothstep(.06,.44,lum));
          inspector*=1-.12*edge;
          return fixed4(fromDisplay(lerp(inspector,green,_CCTV)),1);
       }
       ENDCG
    }
 }
 Fallback Off
}
