Shader "LastShift/NightReceiver" {
Properties {
    _MainTex("Lens",2D)="black"{}
    _Glass("Fracture field",2D)="gray"{}
}
SubShader { Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
sampler2D _Glass;
float _Clock, _Damage;
float noise(float2 p) {
    float3 a=frac(float3(p.xyx)*.1031);
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
}
fixed4 frag(v2f_img i):SV_Target {
    float2 uv=i.uv;
    float t=_Clock;
    float2 size=float2(1920,1080);
    float grit=noise(floor(uv*size)+floor(t*21)*19);
    float2 offset=uv-.5;
    float lens=saturate(1.11-1.31*dot(offset,offset));
    float4 field=tex2D(_Glass,uv);
    float3 shard=(field.rga*255.-128.)/127.;
    float strength=_Damage*smoothstep(.225,.54,uv.x);
    float2 split=shard.xy*float2(.046,.081)*strength;
    float yBand=floor(uv.y*128);
    float drift=noise(float2(yBand,floor(t*7)));
    float tear=smoothstep(.98,1.,drift)*strength;
    float2 sampleUV=saturate(uv+split+float2(.023*tear,0));
    float aberration=.055+.055*sin(uv.y*28+t);
    float3 scene=tex2D(_MainTex,sampleUV).rgb;
    scene.r=tex2D(_MainTex,saturate(sampleUV+split*aberration+float2(.007*tear,0))).r;
    scene.b=tex2D(_MainTex,saturate(sampleUV-split*aberration)).b;
    float scan=.975+.025*sin(uv.y*2200);
    float glitch=step(.973,noise(float2(floor(t*8),37)));
    float flicker=.95+.026*sin(t*9.5)-glitch*.18;
    float2 led=(sampleUV-float2(.712,.486))*float2(1.78,1);
    float pulse=pow(.5+.5*cos(t*3.6),5);
    float3 red=float3(1,.055,.025);
    scene=scene*float3(.86,.92,.94)*scan*flicker;
    scene+=red*exp(-length(led)*23)*(.21+.48*pulse);
    scene+=float3(.21,.46,.42)*exp(-abs(uv.y-.574)*12)*exp(-abs(uv.x-.41)*7)*.32;
    scene*=lerp(.075,1,smoothstep(.12,.61,uv.x))*lens;
    float facet=shard.z*strength;
    scene*=1.+.88*min(facet,0.);
    scene+=float3(.4,.61,.66)*max(0.,facet)*.44;
    float sweep=pow(saturate(cos(uv.x*10.+uv.y*3.-t*.95)),14.);
    float3 shine=lerp(float3(.66,.81,.8),red,saturate(1.35-length(led)*3.6));
    scene+=shine*field.b*(.63+.37*sweep)*_Damage*(.24+.76*smoothstep(.25,.52,uv.x));
    scene+=float3(.014,.021,.023)+(grit-.5)*.043;
    return fixed4(scene,1);
}
ENDCG
}
}
}
