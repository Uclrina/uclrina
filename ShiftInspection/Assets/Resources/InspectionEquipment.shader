Shader "LastShift/Inspection Equipment" {
    Properties {
        _Color ("Finish", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = .35
        _Wear ("Wear", Range(0,1)) = 0
        _Glow ("Indicator emission", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "StationPractical.cginc"
            #include "InspectionBeam.cginc"

            float4 _Color;
            float _Wear, _Glow, _Gloss, _StationPower;

            struct Surface {
                float4 clip : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                float3 worldNormal : TEXCOORD3;
            };

            Surface vert(appdata_base v) {
                Surface o;
                o.clip=UnityObjectToClipPos(v.vertex);
                // FBX scale is carried by the hierarchy. Keep scuffs in metres.
                o.local=v.vertex.xyz*float3(length(unity_ObjectToWorld._m00_m10_m20),
                    length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.worldNormal=UnityObjectToWorldNormal(v.normal);
                o.normal=mul((float3x3)UNITY_MATRIX_V,o.worldNormal);
                return o;
            }

            float hash(float3 p) {
                p=frac(p*.3183099+float3(.17,.37,.71))*17;
                return frac(p.x*p.y*p.z*(p.x+p.y+p.z));
            }

            fixed4 frag(Surface i) : SV_Target {
                float3 n=normalize(i.normal);
                float key=saturate(dot(n,normalize(float3(-.55,.72,.52))));
                float fill=saturate(dot(n,normalize(float3(.65,-.19,.68))));
                float detail=1-smoothstep(.00065,.0028,length(fwidth(i.local)));
                float fleck=hash(floor(i.local*1300))-.5;
                float scuff=hash(floor(i.local*float3(96,130,120)));
                float scratch=hash(floor(i.local*float3(76,801,1650)));
                float finish=.96+_Wear*detail*(-.11*scuff+.25*fleck+.33*step(.958,scratch));
                float3 light=.37+key*float3(.72,.63,.48)+fill*float3(.17,.24,.22);
                float rim=pow(1-saturate(n.z),3);
                float shine=pow(saturate(dot(n,normalize(float3(-.34,.43,.84)))),8+48*_Gloss);
                float3 surface=_Color.rgb*(light*finish*1.32+.12);
                surface+=float3(.67,.81,.90)*(.07+_Gloss)*(.19*rim+.43*shine);
                float3 wn=normalize(i.worldNormal);
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float3 r=reflect(-v,wn);
                float edge=pow(1-saturate(dot(v,wn)),3);
                float stripe=pow(saturate(1-abs(r.y-.44)*1.58),6);
                surface+=float3(.84,.83,.71)*_Gloss*(.21*stripe+.095*edge);
                surface+=PracticalLight(i.world,wn)*(_Color.rgb+.16);
                if(_InspectionParams.z>.5 || _InspectionParams.w>0){
                    float3 incoming;
                    surface+=InspectionLight(i.world,wn,incoming)*(_Color.rgb+.04);
                }
                return fixed4(surface*lerp(.54,1.1,saturate(_StationPower))+_Color.rgb*_Glow,1);
            }
            ENDCG
        }
    }
    Fallback "Standard"
}
