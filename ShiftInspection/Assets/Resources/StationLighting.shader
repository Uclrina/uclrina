Shader "LastShift/StationLighting" {
 Properties {
    _Color ("Surface tint", Color) = (1,1,1,1)
    _Glow ("Indicator glow", Range(0,1)) = 0
 }
 SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
       CGPROGRAM
       #pragma vertex vert
       #pragma fragment frag
       #include "UnityCG.cginc"
       fixed4 _Color;
       float _Glow, _StationPower;
       float3 _StationEye, _StationForward;
       struct V { float4 pos : POSITION; float3 norm : NORMAL; };
       struct F { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
       F vert(V v) {
          F o; o.clip=UnityObjectToClipPos(v.pos);
          o.world=mul(unity_ObjectToWorld,v.pos).xyz;
          o.normal=UnityObjectToWorldNormal(v.norm); return o;
       }
       fixed4 frag(F i) : SV_Target {
          float3 n=normalize(i.normal);
          float3 ray=i.world-_StationEye;
          float d=max(.04,length(ray)); float3 incoming=ray/d;
          float cone=smoothstep(.895,.987,dot(incoming,normalize(_StationForward)));
          float diffuse=dot(-incoming,n);
          float beam=cone*saturate(diffuse*.84+.16)/(1+.038*d*d);
          float pulse=_StationPower;
          float seam=(step(.975,frac(i.world.x*.285714))+step(.975,frac(i.world.z*.285714)))*.07;
          float grain=frac(sin(dot(floor(i.world*23),float3(12.98,78.23,38.17)))*43758.55)*.065;
          float scalePatch=frac(sin(dot(floor(i.world*2.8),float3(25.9,61.7,15.4)))*29317.41);
          float lowerWall=(1-step(.95,i.world.y))*(1-abs(n.y));
          float ambient=(.13+.085*max(0,n.y)+.035*abs(n.x))*pulse;
          float camFog=saturate(length(_WorldSpaceCameraPos-i.world)/33);
          float3 tint=lerp(_Color.rgb,_Color.rgb*float3(.61,.79,.73), lowerWall*(1-saturate(_Glow*2)));
          float textureValue=1-(.16*scalePatch+.4*grain)*(1-saturate(_Glow));
          float3 color=tint*textureValue*(max(.033,ambient-seam*.24-grain*.45)+beam*1.63*pulse+_Glow*.62);
          color += float3(.016,.034,.042)*(1-beam);
          return fixed4(lerp(color,float3(.021,.038,.044),camFog*.70),1);
       }
       ENDCG
    }
 }
 Fallback Off
}
