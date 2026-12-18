Shader "Hidden/LastShift/StationOptics" {
 Properties { _MainTex ("Field",2D)="white"{} _Halo ("Halation",2D)="black"{} }
 SubShader {
  ZTest Always ZWrite Off Cull Off
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex,_Halo;
  float4 _MainTex_TexelSize,_Halo_TexelSize;
  float3 lamp(float2 uv){
    float3 c=tex2D(_MainTex,uv).rgb;
    float l=max(c.r,max(c.g,c.b));
    return c*smoothstep(.56,.94,l)*(.6+.4*l);
  }
  float4 gatherLights(v2f_img i):SV_Target {
    float2 t=_MainTex_TexelSize.xy;
    return float4((lamp(i.uv+t)+lamp(i.uv-t)+lamp(i.uv+t*float2(-1,1))+lamp(i.uv+t*float2(1,-1)))*.25,1);
  }
  float luma(float3 c){return dot(c,float3(.26,.62,.12));}
  // Follow the local contrast edge. Leave flat cloth and wall detail intact.
  float3 resolve(float2 uv) {
    float2 t=_MainTex_TexelSize.xy;
    float3 c=tex2D(_MainTex,uv).rgb;
    float mid=luma(c);
    float2 d=t*float2(1,-1);
    float a=luma(tex2D(_MainTex,uv-t).rgb),b=luma(tex2D(_MainTex,uv+d).rgb);
    float e=luma(tex2D(_MainTex,uv-d).rgb),f=luma(tex2D(_MainTex,uv+t).rgb);
    float low=min(mid,min(min(a,b),min(e,f)));
    float high=max(mid,max(max(a,b),max(e,f)));
    if(high-low<max(.042,high*.15))return c;
    float2 edge=float2(e+f-a-b,a+e-b-f);
    float2 dir=clamp(edge/(min(abs(edge.x),abs(edge.y))+.035),-4,4)*t;
    float3 inner=.5*(tex2Dlod(_MainTex,float4(uv+dir*.167,0,0)).rgb+tex2Dlod(_MainTex,float4(uv-dir*.167,0,0)).rgb);
    float3 wide=inner*.5+.25*(tex2Dlod(_MainTex,float4(uv+dir*.5,0,0)).rgb+tex2Dlod(_MainTex,float4(uv-dir*.5,0,0)).rgb);
    float v=luma(wide);
    return lerp(c,(v<low || v>high)?inner:wide,.87);
  }
  float4 develop(v2f_img i):SV_Target {
    float2 uv=i.uv;
    float3 c=resolve(uv);
    float2 t=_Halo_TexelSize.xy;
    float3 light=tex2D(_Halo,uv).rgb*.20;
    [unroll]for(int k=0;k<4;k++) {
        float2 axis=float2(k<2?1:-1,k%2?1:-1);
        light+=tex2D(_Halo,uv+t*axis*1.23).rgb*.128;
        light+=tex2D(_Halo,uv+t*axis*float2(3.7,2.22)).rgb*.072;
    }
    float2 p=uv*2-1;
    float edge=smoothstep(.28,1.85,dot(p,p));
    float3 grade=lerp(float3(.89,.96,1.025),float3(1.045,1.01,.967),smoothstep(.12,.64,luma(c)));
    c=(c*grade+.19*light*(1-.67*c))*(1-.205*edge);
    return float4(c,1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment gatherLights
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment develop
   ENDCG
  }
 }
 Fallback Off
}
