Shader "LastShift/Concierge CRT" {
 Properties { _MainTex ("Entrance",2D)="black" {} _Online ("Signal",Float)=0 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Online;
   fixed4 frag(v2f_img i):SV_Target {
    float2 p=i.uv*2-1;
    float radius=dot(p,p);
    float2 uv=.5+.5*p*(.955+.046*radius);
    float scan=sin(uv.y*672.3+_Time.y*2);
    float y=dot(tex2D(_MainTex,uv).rgb,float3(.23,.67,.10));
    float grey=lerp(.073,saturate(pow(max(y,.0001),.69)*1.64),_Online);
    grey=(.041+grey)*(.90+.10*scan)*saturate(1.22-.43*radius);
    float edge=smoothstep(.87,.99,pow(pow(abs(p.x),9)+pow(abs(p.y),9),1./9.));
    float reflection=.12*exp(-22*pow(abs(p.y-.74-.11*p.x),2));
    return fixed4(lerp(float3(.50,.93,.79)*grey+reflection*.31,float3(.013,.027,.025),edge),1);
   }
   ENDCG
  }
 }
}

