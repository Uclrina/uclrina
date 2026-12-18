Shader "LastShift/NightReceiver" {
Properties { _MainTex("Lens",2D)="black"{} }
SubShader { Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float _Clock;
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
    float3 scene=tex2D(_MainTex,uv).rgb;
    float scan=.975+.025*sin(uv.y*2200);
    float glitch=step(.973,noise(float2(floor(t*8),37)));
    float flicker=.95+.026*sin(t*9.5)-glitch*.18;
    float2 led=(uv-float2(.712,.486))*float2(1.78,1);
    float pulse=pow(.5+.5*cos(t*3.6),5);
    float3 red=float3(1,.055,.025);
    scene=scene*float3(.86,.92,.94)*scan*flicker;
    scene+=red*exp(-length(led)*23)*(.21+.48*pulse);
    scene+=float3(.21,.46,.42)*exp(-abs(uv.y-.574)*12)*exp(-abs(uv.x-.41)*7)*.32;
    scene*=lerp(.075,1,smoothstep(.12,.61,uv.x))*lens;
    scene+=float3(.018,.026,.027)+(grit-.5)*.044;
    return fixed4(scene,1);
}
ENDCG
}
}
}
