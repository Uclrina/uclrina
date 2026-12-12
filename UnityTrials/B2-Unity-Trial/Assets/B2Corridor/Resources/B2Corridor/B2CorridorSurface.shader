Shader "LastShift/B2 Corridor Surface" {
 Properties {
    _Color ("Base color", Color) = (.36,.39,.34,1)
    _Wear ("Patch amount", Range(0,0.7)) = .25
    _GrainSize ("Patch scale", Range(0.1,25)) = 3
    _Glossiness ("Smoothness", Range(0,1)) = .21
    _Glow ("Glow strength", Range(0,4)) = 0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    LOD 200
    CGPROGRAM
    #pragma target 3.0
    #pragma surface surf Standard addshadow
    fixed4 _Color;
    float _Wear,_GrainSize,_Glossiness,_Glow;
    struct Input { float3 worldPos; };
    float hash3(float3 p) {
      p=frac(p*.3183099+float3(.11,.37,.73));
      p*=17;
      return frac(p.x*p.y*p.z*(p.x+p.y+p.z));
    }
    float noise3(float3 p) {
      float3 a=floor(p),f=frac(p); f=f*f*(3-2*f);
      return lerp(lerp(lerp(hash3(a),hash3(a+float3(1,0,0)),f.x),
                      lerp(hash3(a+float3(0,1,0)),hash3(a+float3(1,1,0)),f.x),f.y),
                  lerp(lerp(hash3(a+float3(0,0,1)),hash3(a+float3(1,0,1)),f.x),
                      lerp(hash3(a+float3(0,1,1)),hash3(a+1),f.x),f.y),f.z);
    }
    void surf(Input i, inout SurfaceOutputStandard o) {
       float3 p=i.worldPos*_GrainSize;
       float stain=noise3(p)*.69+noise3(p*3.1)*.23+noise3(p*9.0)*.08;
       o.Albedo=_Color.rgb*(1-_Wear+_Wear*1.45*stain);
       o.Smoothness=_Glossiness;
       o.Emission=_Color.rgb*_Glow;
       o.Alpha=1;
    }
    ENDCG
 }
 Fallback "Standard"
}
