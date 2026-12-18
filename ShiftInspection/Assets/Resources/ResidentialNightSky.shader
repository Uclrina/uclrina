Shader "LastShift/Residential Night Sky" {
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex {
                float4 position : POSITION;
            };
            struct Fragment {
                float4 clip : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Fragment vert(Vertex v) {
                Fragment o;
                o.clip=UnityObjectToClipPos(v.position);
                o.direction=v.position.xyz;
                return o;
            }

            float hash(float2 p) {
                float3 f=frac(float3(p.xyx)*.1031);
                f+=dot(f,f.yzx+33.33);
                return frac((f.x+f.y)*f.z);
            }

            float noise(float2 p) {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                    lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }

            // Two distant rings behind the existing 3D apartment blocks.
            // Use an integer number of lots so the azimuth seam closes.
            float3 district(float3 sky,float azimuth,float elevation,float lots,float offset) {
                float u=frac(azimuth+offset)*lots;
                float plot=floor(u);
                float seed=hash(float2(plot,lots));
                float width=.34+.14*hash(float2(plot,offset));
                float x=frac(u)-.5;
                float height=.012+.18*seed*seed;
                float parapet=height+.014*step(abs(x+.14),.13);
                float edge=smoothstep(0,.009,width-abs(x))*(1-smoothstep(parapet-.0015,parapet+.0015,elevation));
                float2 grid=float2(x*11,(height-elevation)*52);
                float2 cell=abs(frac(grid)-.5);
                float lit=hash(floor(grid)+float2(plot*10,lots));
                float pane=(1-smoothstep(.13,.21,cell.x))*(1-smoothstep(.145,.235,cell.y));
                float3 windows=lerp(float3(.59,.38,.16),float3(.31,.43,.5),step(.974,lit));
                float3 block=float3(.031,.052,.074)+float3(.025,.032,.04)*seed;
                block+=windows*pane*step(.88,lit)*step(0,grid.y)*.73;
                return lerp(sky,block,edge*(lots>60?.56:.82));
            }

            fixed4 frag(Fragment i) : SV_Target {
                float3 ray=normalize(i.direction);
                float horizon=1-smoothstep(0,.69,max(ray.y,0));
                float3 color=lerp(float3(.011,.019,.043),float3(.14,.185,.23),horizon);
                float2 cloud=ray.xz/max(.11,ray.y+.22)*float2(2.1,3.2);
                cloud+=_Time.y*float2(.007,.002);
                float cover=noise(cloud)*.7+noise(cloud*2.4+11)*.3;
                float haze=smoothstep(.35,.74,cover)*smoothstep(-.09,.05,ray.y);
                color=lerp(color,float3(.12,.15,.195),haze*.43);
                float moonDot=dot(ray,normalize(float3(.75,.39,.52)));
                float halo=smoothstep(.984,1,moonDot);
                color+=float3(.20,.23,.26)*(halo*.12+smoothstep(.99965,.99984,moonDot)*.69)*(1-haze*.85);
                if(ray.y<.22) {
                    float yaw=atan2(ray.z,ray.x)*.15915494;
                    color=district(color,yaw,ray.y,83,.12);
                    color=district(color,yaw,ray.y+.057,49,.273);
                }
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
