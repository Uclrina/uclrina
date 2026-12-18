Shader "LastShift/Station Security Feed" {
 Properties {
    _MainTex ("Camera feed", 2D) = "white" {}
    _Scanline ("Scanline amount", Range(0,0.20)) = 0.20
    _Vignette ("Edge darkening", Range(0,0.6)) = 0.43
    _Rows ("Scanline cycles", Range(60,360)) = 142
 }
 SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass {
       CGPROGRAM
       #pragma vertex vert_img
       #pragma fragment frag
       #include "UnityCG.cginc"
       sampler2D _MainTex;
       float _Scanline,_Vignette,_Rows,_Optics,_Strobe;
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
          if(_Optics==6) {
             float sweep=frac(_Time.y*.64);
             float band=1-smoothstep(.01,.08,abs(uv.y-sweep));
             uv.x+=band*.023*sin(uv.y*230+floor(_Time.y*12));
          }
          float3 src=toDisplay(tex2D(_MainTex,uv).rgb);
          float lum=dot(src,float3(.2126,.7152,.0722));
          float2 border=abs(uv-.5)-float2(.473,.454);
          float bezel=length(max(border,0))+min(max(border.x,border.y),0)-.021;
          float frame=1-smoothstep(-.003,.003,bezel);
          float edge=smoothstep(.23,1.03,length((uv-.5)*1.48));
          float lines=1-_Scanline*(.5+.5*cos(uv.y*_Rows*6.2831853));
          float noise=frac(sin(dot(floor(uv*float2(540,330)),float2(12.9898,78.233)))*43758.5453)-.5;
          float3 green=lerp(src,float3(.67,.91,.78)*(.024+lum*1.08),.92);
          if(_Optics==5) {
             float3 a=toDisplay(tex2D(_MainTex,saturate(uv+float2(.237,.014))).rgb);
             float3 b=toDisplay(tex2D(_MainTex,saturate(uv-float2(.237,.014))).rgb);
             green+=float3(.25,.37,.34)*max(0,dot(max(a,b),float3(.21,.72,.07))-.13);
          }
          if(_Optics==4) green=float3(.88,.72,.56)*(1-lum);
          if(_Optics==3) green*=.026;
          green+=float3(.54,.62,.55)*_Strobe;
          green=(green+noise*.022)*lines*(1-edge*_Vignette);
          return fixed4(fromDisplay(lerp(float3(.012,.019,.016),green,frame)),1);
       }
       ENDCG
    }
 }
 Fallback Off
}
