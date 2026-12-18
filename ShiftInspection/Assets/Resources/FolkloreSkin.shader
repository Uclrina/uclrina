Shader "LastShift/Folklore" {
 Properties { _Tint ("Tint",Color)=(1,1,1,1) }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   Name "SURFACE"
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "StationPractical.cginc"
   #include "InspectionBeam.cginc"
   struct Vertex {float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR;};
   struct Out { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float3 local:TEXCOORD2; float4 color:COLOR; };
   float4 _Tint,_CrewBand,_DutyLight;
   float _CrewIndex,_Reply,_Echo,_Resonance,_Signal,_Aid,_LampBase,_Portrait;

   Out vert(Vertex v) {
    Out o;
    o.pos=UnityObjectToClipPos(v.pos);
    o.world=mul(unity_ObjectToWorld,v.pos).xyz;
    o.local=v.pos.xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.color=v.color;
    return o;
   }
   float hash(float3 p) {
    p=frac(p*.1031); p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
   }
   float grainNoise(float2 uv) {
    float2 cell=floor(uv), f=frac(uv);
    f=f*f*(3-2*f);
    return lerp(lerp(hash(float3(cell,0)),hash(float3(cell+float2(1,0),0)),f.x),
                lerp(hash(float3(cell+float2(0,1),0)),hash(float3(cell+1,0)),f.x),f.y);
   }
   fixed4 frag(Out i, fixed facing:VFACE):SV_Target {
    float3 n=normalize(i.normal)*sign(facing);
    float3 v=normalize(_WorldSpaceCameraPos-i.world);
    float3 light=normalize(float3(-.62,.94,.26)+v*.55);
    float diff=saturate(dot(n,light));
    float rim=pow(1-saturate(dot(n,v)),3);
    float glow=1-step(.08,i.color.a);
    float metal=1-smoothstep(.33,.53,i.color.a);
    float cloth=smoothstep(.56,.84,i.color.a);
    // Patina roughness bands authored in camellia.py. The same shader is
    // shared by uniforms and architecture, so opt in per resident material.
    float skin=_Portrait*(1-smoothstep(.013,.023,abs(i.color.a-.67)));
    float eyes=_Portrait*(1-smoothstep(.006,.014,abs(i.color.a-.245)));
    float lips=_Portrait*(1-smoothstep(.006,.014,abs(i.color.a-.395)));
    float painted=skin+eyes+lips;
    metal*=1-painted;
    cloth*=1-painted;
    diff=lerp(diff,saturate((dot(n,light)+.36)/1.36),skin);
    float3 p=i.local;
    float grit=hash(floor(p*410))-.5;
    float grain=hash(floor(p*float3(114,18,114)))-.5;
    float weave=sin((p.x+p.y+p.z)*1430)*sin((p.x-p.y-p.z)*1310);
    float3 base=i.color.rgb*(.95+.075*grit+.052*grain+.026*cloth*weave);
    float2 uv=p.xz+float2(.53,.87)*p.y;
    float dirt=grainNoise(uv*9)*.53+grainNoise(uv*37)*.31+grainNoise(uv*107)*.16;
    float wear=smoothstep(.46,.81,dirt);
    wear*=1-painted;
    base=lerp(base,i.color.rgb*(.943+.018*grit),painted);
    base*=1-wear*float3(.23,.29,.34);
    base*=1-.19*(1-smoothstep(0,.32,p.z))*cloth;
    float3 h=normalize(light+v);
    float shine=pow(saturate(dot(h,n)),lerp(12,69,metal));
    float3 color=base*(float3(.37,.415,.49)+diff*float3(.84,.78,.695));
    color+=base*rim*float3(.17,.28,.34)+rim*float3(.035,.055,.063);
    color+=shine*lerp(.033,.32,metal)*(.92+.16*grain-.52*wear);
    color+=pow(saturate(dot(h,n)),86)*(.11*lips+.16*eyes);
    color+=cloth*pow(saturate(1-abs(dot(n,v))),4)*float3(.072,.055,.05);
    if(_InspectionParams.z>.5 || _InspectionParams.w>0) {
        float3 incoming;
        float3 beam=InspectionLight(i.world,n,incoming);
        float rough=lerp(22,74,metal);
        float highlight=pow(saturate(dot(n,normalize(v-incoming))),rough);
        // Let the hall colour hold the silhouette when the beam moves away.
        if(_InspectionParams.z>.5)color*=float3(.52,.59,.65);
        float3 direct=beam*(base*1.26+highlight*lerp(.055,.39,metal)*(1-.65*wear));
        direct*=1-.3*painted;
        color+=direct/(1+.45*direct);
    }
    color=lerp(color,i.color.rgb*1.5,glow);
    // Translucent paper and glazing, vertex alpha .16. Keep the frames opaque.
    if(abs(i.color.a-.16)<.03) {
        float lamp=1-smoothstep(.08,1.47,length(float2(p.x*.74,p.z-1.67)));
        float flutter=.965+.035*sin(_Time.y*1.43+p.x*.65);
        color+=i.color.rgb*(.16+.44*lamp)*flutter*(.89+.16*dirt);
    }
    if(_CrewIndex>0 && glow>.5) {
        // One to four bars. The second group also has an unbroken lower line.
        float count=1+fmod(_CrewIndex-1,4);
        float u=saturate(i.local.x/.173+.5);
        float split=step(.005,min(frac(u*count),1-frac(u*count))*.173/count);
        if(_CrewIndex>4 && i.local.z<.083) split=step(i.local.z,.080);
        color=lerp(float3(.08,.09,.08),_CrewBand.rgb*1.19,split);
    }
    if(_Signal>0) {
        float h=i.world.y-_LampBase;
        float3 red=float3(1,.075,.015)*(.32+1.43*_Signal);
        float3 lamp=red;
        if(_Aid>=1) lamp=float3(.11,1,.62)*1.56;
        else if(_Aid>0 && h<.45) {
            float drum=clamp(floor((h-.129)*10),0,2);
            float lit=step(drum,_Aid*3);
            lamp=lerp(float3(.13,.042,.014),float3(1,.47,.039)*1.48,lit);
        }
        color=lerp(color,lamp,glow);
        color+=lamp*rim*.14*_Signal;
    }
    color+=max(_Reply,0)*(base*.64+float3(.44,.64,.79)*rim);
    color+=max(-_Reply,0)*float3(.87,.25,.075)*(rim+.34*glow);
    if(_Echo>.5) {
       clip(frac(i.pos.y*.25)-.48);
       color=lerp(color,float3(.18,.48,.56),.55);
    }
    if(_Resonance==1) color+=float3(.94,.16,.03)*(rim+.6*glow);
    if(_Resonance==2) color=color*.36+float3(.25,.85,.98)*(rim+glow);
    if(_Resonance==3) color+=float3(1,.52,.21)*(.86*glow+rim);
    color+=PracticalLight(i.world,n)*(.095+base*1.24+rim*.16)+Haze(i.world);
    if(_DutyLight.y>0) {
        float3 offset=_DutyLight.xyz-i.world;
        float falloff=1/(1+dot(offset,offset)*5);
        float cone=.34+.66*saturate(dot(normalize(offset),n));
        color+=float3(1,.62,.28)*falloff*cone*(base*2.7+.17);
        float3 glass=i.world-(_DutyLight.xyz+float3(.27,-.12,.663));
        color+=float3(.13,.36,.31)*(.08+base)/(1+dot(glass,glass)*12);
    }
    // Keep the cheek and bridge of the nose distinct in the torch hotspot.
    float peak=max(color.r,max(color.g,color.b));
    float excess=max(0,peak-.72);
    color*=1-skin*excess*(1-rcp(1+excess*4.2))/max(.72,peak);
    return fixed4(color*_Tint.rgb,1);
   }
   ENDCG
  }
 }
}
