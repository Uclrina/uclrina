Shader "LastShift/Station Industrial" {
    Properties {
        _Color ("Surface tint", Color) = (1,1,1,1)
        _MainTex ("Base color", 2D) = "white" {}
        [HideInInspector] _InspectorCutHeight ("Local collar height", Float) = 10000
        _ClothNormal ("Tailoring", 2D) = "bump" {}
        _Roughness ("Roughness", 2D) = "white" {}
        _Glow ("Emission", Range(0,1)) = 0
        _WallPaint ("Lower wall paint", Range(0,1)) = 0
        _Floor ("Floor sheen", Range(0,1)) = 0
        [HideInInspector] _ResidentialFinish ("Residential finish", Float) = 0
        [HideInInspector] _WallEdges ("Wall edges", 2D) = "black" {}
        [HideInInspector] _Grain ("Noise lattice", 3D) = "" {}
        [HideInInspector] _GrainStep ("Noise texel", Vector) = (0,0,0,0)
        [HideInInspector] _StoryGrid ("Story grid", Vector) = (0,0,0,0)
        [HideInInspector] _EditorOverview ("Editor overview", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma multi_compile_local __ INSPECTOR_CLOTH RESIDENCE_GRAIN
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "StationPractical.cginc"
            #include "InspectionBeam.cginc"

            sampler2D _MainTex, _ClothNormal, _Roughness;
            float4 _MainTex_ST;
            float4 _Color;
            float _Glow, _WallPaint, _Floor, _StationPower, _EditorOverview, _ResidentialFinish;
            float _InspectorCutHeight;
            sampler2D _WallEdges;
            sampler3D _Grain;
            float4 _GrainStep;
            float4 _StoryGrid;

            struct Input { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 tangent : TANGENT; float2 gloveXY:TEXCOORD1; float2 gloveZCuff:TEXCOORD2; };
            struct Surface {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 tangent : TEXCOORD3;
                float4 glove : TEXCOORD4;
            };

            Surface vert(Input v) {
                Surface o;
                o.clip=UnityObjectToClipPos(v.pos);
                o.world=mul(unity_ObjectToWorld,v.pos).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tangent=float4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
                o.glove=float4(v.gloveXY,v.gloveZCuff);
                o.uv=TRANSFORM_TEX(v.uv,_MainTex);
                return o;
            }

            // World-space grain stays continuous across adjacent wall modules.
            float hash(float3 p) {
                p=frac(p*.3183099+float3(.11,.37,.73))*17;
                return frac(p.x*p.y*p.z*(p.x+p.y+p.z));
            }

            float noise(float3 p) {
                float3 a=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                #ifdef RESIDENCE_GRAIN
                return tex3Dlod(_Grain,float4((a+f+.5)*_GrainStep.xyz,0)).r;
                #else
                float low=lerp(lerp(hash(a),hash(a+float3(1,0,0)),f.x),
                    lerp(hash(a+float3(0,1,0)),hash(a+float3(1,1,0)),f.x),f.y);
                float high=lerp(lerp(hash(a+float3(0,0,1)),hash(a+float3(1,0,1)),f.x),
                    lerp(hash(a+float3(0,1,1)),hash(a+float3(1,1,1)),f.x),f.y);
                return lerp(low,high,f.z);
                #endif
            }

            fixed4 frag(Surface i) : SV_Target {
                float3 p=i.world, n=normalize(i.normal);
                #ifdef INSPECTOR_CLOTH
                clip(_InspectorCutHeight-p.y);
                float3 t=i.tangent.xyz;
                float3 detail=UnpackNormal(tex2D(_ClothNormal,i.uv));
                n=normalize(n+.62*(t*detail.x+cross(n,t)*i.tangent.w*detail.y));
                float rough=tex2D(_Roughness,i.uv).r;
                float3 cloth=tex2D(_MainTex,i.uv).rgb;
                // Glove coordinates are baked in millimetres in the held pose.
                float glove=smoothstep(.10,.16,i.glove.w);
                if(glove>0) {
                    float3 g=i.glove.xyz;
                    float2 yarn=float2(g.x+.62*g.y,g.z-.46*g.y+.22*g.x);
                    float2 cell=yarn/3.1;
                    float fade=1-smoothstep(.28,.95,max(fwidth(cell.x),fwidth(cell.y)));
                    float stitch=cos(6.283*(cell.x+.30*abs(frac(cell.y)-.5)));
                    float thread=sin(6.283*cell.y);
                    float dust=noise(g*.12);
                    float lint=hash(floor(g*.83));
                    float rib=step(i.glove.w,.74);
                    float seam=1-smoothstep(.018,.05,abs(i.glove.w-.63));
                    float3 canvas=lerp(float3(.355,.31,.225),float3(.225,.204,.16),rib);
                    canvas*=.65+.55*dust+fade*(.145*stitch+.083*thread+.24*(lint-.5));
                    canvas=lerp(canvas,float3(.63,.425,.18),seam);
                    cloth=lerp(cloth,canvas,glove);
                    rough=lerp(rough,.96,glove);
                    n=normalize(n+glove*fade*.13*(stitch*t+thread*cross(n,t)));
                }
                float3 v=normalize(_WorldSpaceCameraPos-p);
                float3 key=normalize(v+float3(-.42,1.15,.13));
                float rim=pow(1-saturate(dot(n,v)),3);
                float spec=pow(saturate(dot(n,normalize(v+key))),lerp(42,6,rough));
                float3 lit=cloth*(.44+.68*saturate(dot(n,key)))*float3(1,.94,.84);
                lit+=float3(.64,.81,.91)*(.092*rim+spec*(.09-.078*rough));
                if(_EditorOverview<.5) lit+=PracticalLight(p,n)*(cloth*1.08+.14)+Haze(p);
                if(_InspectionParams.z>.5 || _InspectionParams.w>0){
                    float3 ray;
                    lit+=InspectionLight(p,n,ray)*(cloth*1.48+.018);
                }
                return fixed4(lit*(_EditorOverview>.5?1:clamp(_StationPower,.42,1.16)),1);
                #endif
                float story=clamp(floor((p.y+.015)/3.2),0,6);
                float localY=p.y-story*3.2;
                float coarse=noise(p*2.8);
                float erosion=noise(p*11.2);
                float grit=hash(floor(p*79));
                float streak=noise(p*float3(9,.9,9));
                float chip=smoothstep(.56,.71,erosion*.61+streak*.39);
                float seam=smoothstep(.94,.995,max(frac((p.x+.04)*.54),frac((p.z+.04)*.54)));
                float mottled=.63+.19*coarse+.12*erosion+.12*grit;
                float paint=_WallPaint*(1-smoothstep(1.03,1.08,localY+(erosion-.5)*.045))*(1-chip*.62);
                float3 baseColor=_Color.rgb*tex2D(_MainTex,i.uv).rgb;
                float3 albedo=lerp(baseColor,baseColor*float3(.43,.57,.44),paint)*mottled;
                if(_WallPaint>.5 && abs(n.y)<.2) {
                    float3 band=story==1?float3(.21,.49,.52):story==2?float3(.5,.26,.22):float3(.41,.35,.23);
                    float edge=localY+.075*(coarse-.5)+.06*(erosion-.5);
                    float worn=smoothstep(.42,.72,streak*.42+erosion*.39+grit*.19);
                    float trim=1-smoothstep(.012,.025,abs(localY-1.165));
                    float fineLine=1-smoothstep(.002,.011,abs(localY-1.22));
                    albedo=lerp(baseColor,baseColor*band,(1-smoothstep(1.1,1.13,edge))*(1-worn*.73))*mottled;
                    albedo*=1-(trim*.58+fineLine*.38)*(1-worn);
                    albedo*=1-.31*pow(streak*erosion,1.13);
                }
                if(_ResidentialFinish>.5 && _ResidentialFinish<1.5) {
                    float2 joint=abs(frac(p.xz/.47+.14)-.5);
                    albedo*=1-.36*smoothstep(.47,.50,max(joint.x,joint.y));
                } else if(_ResidentialFinish<2.5 && _ResidentialFinish>1.5) {
                    float grain=noise(p*float3(3,1,68));
                    float band=floor(p.z/.22);
                    float plank=abs(frac(p.z/.22)-.5);
                    float end=abs(frac(p.x/1.58+band*.37)-.5);
                    albedo*=(.81+.23*grain+.13*hash(float3(band,0,4)))*(1-.4*smoothstep(.45,.50,max(plank,end)));
                } else if(_ResidentialFinish>2.5 && _ResidentialFinish<3.5) {
                    float wallX=abs(n.x)>abs(n.z)?p.z:p.x;
                    float2 joint=abs(frac(float2(wallX,localY)/.26)-.5);
                    albedo*=1-.43*smoothstep(.445,.50,max(joint.x,joint.y));
                } else if(_ResidentialFinish>4.5) {
                    float vein=noise(p*float3(61,2.2,61));
                    albedo*=float3(1.48,.92,.69)*(.73+.46*vein+.23*chip);
                } else if(_ResidentialFinish>3.5) {
                    albedo*=.84+.29*streak+.10*grit;
                } else {
                    albedo*=1-seam*_Floor*.19;
                }
                // Tide marks and worn skirting share a continuous world-space pattern.
                float damp=(1-smoothstep(.03,.25+.48*streak,localY))*(1-abs(n.y));
                albedo*=1-damp*(story==3?.49:.24);
                float occlusion=1;
                if(_StoryGrid.w>0) {
                    // Look just inside the wall to resolve the cell even at flush joins.
                    float2 plan=(p.xz+n.xz*.065)*float2(1,-1)/_StoryGrid.w;
                    float2 tile=floor(plan+.5);
                    float4 edges=tex2Dlod(_WallEdges,float4((tile+float2(.5,.5+_StoryGrid.z))*_StoryGrid.xy,0,0));
                    float2 local=(plan-tile)*_StoryGrid.w;
                    float4 dist=_StoryGrid.w*.5-float4(local.x,-local.x,local.y,-local.y);
                    float4 proximity=saturate(1-dist/.92);
                    float4 walls=step(.5,edges);
                    float4 side=walls*proximity*proximity;
                    float2 planes=float2(side.x+side.y,side.z+side.w)*(1-abs(n.xz));
                    float edge=saturate(planes.x+planes.y);
                    // Round the edge around a free-standing corner. On a vertical
                    // surface the supporting wall itself must not shade the whole face.
                    float4 corners=edges*3-2*walls;
                    float2 toward=step(0,local);
                    float2 selected=lerp(corners.zw,corners.xy,toward.x);
                    float diagonal=lerp(selected.y,selected.x,toward.y);
                    float radius=saturate(1-length(_StoryGrid.w*.5-abs(local))/.92);
                    edge=max(edge,diagonal*radius*radius*abs(n.y));
                    float high=story==6?0:1-smoothstep(0,.49,2.815-localY);
                    float skirting=1-smoothstep(.1,.58,localY);
                    occlusion=(1-.55*edge)*(1-(high*.46+skirting*.38)*(1-abs(n.y)));
                    albedo*=1-edge*(.05+.23*chip);
                    if(abs(n.y)<.2) {
                        // Water collects under a slab, then follows cracks in vertical runs.
                        float u=abs(n.x)>.5?p.z:p.x;
                        float run=noise(float3(u*28,localY*1.25,story+6.3));
                        float stain=smoothstep(.43,.69,.46*run+.38*streak+.16*grit);
                        float waterline=story==6?1.12:2.82;
                        float leak=1-smoothstep(.04,.36+stain*1.16,waterline-localY);
                        albedo*=1-stain*leak*float3(.42,.48,.54);
                        if(story==4) {
                            float stripes=abs(frac(u/.36)-.5);
                            float stripe=smoothstep(.24,.27,stripes)*(1-.83*chip);
                            float roll=1-smoothstep(.012,.024,abs(localY-1.03));
                            albedo*=lerp(float3(1.14,1.09,.96),float3(.73,.44,.51),stripe);
                            albedo+=roll*(1-.8*grit)*float3(.23,.16,.037);
                        }
                        if(story==5) {
                            float plank=frac((u+.154)/.27);
                            float cut=smoothstep(.44,.498,abs(plank-.5));
                            albedo*=float3(1.09,.86,.72)*(.80+.35*run+.17*streak)*(1-.54*cut);
                        }
                    }
                }
                if(_Floor>0 && story==0) {
                    float track=abs(p.z+3.5+(coarse-.5)*.42);
                    albedo*=1+.22*(1-smoothstep(.3,1.3,track))*(1-chip);
                }
                if(_EditorOverview>.5) {
                    float diffuse=saturate(dot(n,normalize(float3(-.6,.95,-.42))));
                    return fixed4(albedo*(.60+.50*diffuse)*occlusion+baseColor*_Glow*.52,1);
                }

                float3 incoming;
                float3 flashlight=InspectionLight(p,n,incoming);
                float3 view=normalize(_WorldSpaceCameraPos-p);
                float reflection=pow(saturate(dot(reflect(incoming,n),view)),17);
                float3 sheen=_Floor*flashlight*reflection*(.055+.067*coarse);

                float2 cell=round(p.xz/3.5);
                // Lamp spacing follows the overhead fixtures placed by Station3D.
                float lampColumn=round((p.x/3.5-3*cell.y)/4)*4+3*cell.y;
                float3 toFixture=float3(lampColumn*3.5,story*3.2+2.62,cell.y*3.5)-p;
                float lampFalloff=saturate(1-length(toFixture)/5.5);
                float practical=lampFalloff*lampFalloff*(.28+.72*saturate(dot(n,normalize(toFixture))));
                float3 lightTint=float3(1,.82,.63);
                float room=.29;
                if(story==1) { lightTint=float3(.85,1,.74); room=.25; }
                if(story==2) { lightTint=float3(1,.76,.57); room=.27; }
                if(story==3) { lightTint=float3(.58,.95,1); room=.29; }
                if(story==4) { lightTint=float3(1,.76,.47); room=.23; }
                if(story==5) { lightTint=float3(.70,.68,1); room=.16; }
                if(story==6) { lightTint=float3(.63,.82,1); room=.40; practical*=.18; }
                if(story==0) {
                    float3 desk=float3(3.5,2.31,-10.5)-p;
                    practical+=.86*saturate(1-length(desk)/4.6);
                }
                if(story==3) sheen+=float3(1,.74,.41)*_Floor*.23*practical*smoothstep(.38,.68,coarse)*(.4+.6*erosion);
                if(story==5) practical*=.53;
                float ambient=(room+.071*max(0,n.y)+.038*abs(n.x))*_StationPower;
                float3 color=albedo*(ambient*lerp(float3(.88,.96,.90),lightTint,.4)+lightTint*practical*.87);
                color*=occlusion;
                color+=albedo*flashlight*1.95*lerp(.59,1,occlusion)+sheen;
                color+=baseColor*_Glow*.81;
                if(story==6) color+=float3(.06,.095,.13)*saturate(dot(n,normalize(float3(.75,.39,.52))));
                if(story==0) {
                    // Narrow practical mounted over the entry mail slots.
                    float3 strip=p-float3(7,2.05,-2.28);
                    strip.x-=clamp(strip.x,-1.25,1.25);
                    float spill=saturate(1-length(strip)/2.45);
                    color+=float3(1,.71,.37)*spill*spill*(.32+albedo)*_StationPower;
                }
                if(story<6 && _Floor>.01) {
                    float pool=saturate(1-length(toFixture.xz)/2.8);
                    color+=lightTint*pool*pool*.064*_StationPower*occlusion;
                }
                float3 accentLight=PracticalLight(p,n);
                color+=accentLight*(albedo*1.68+.052)*_StationPower*lerp(.44,1,occlusion)+Haze(p);
                if(_Floor>.01 && n.y>.9) {
                    float3 mirror=reflect(-view,n);
                    float3 delta=normalize(_HouseLamp.xyz-p);
                    float gloss=pow(saturate(dot(mirror,delta)),18);
                    float wet=story==3?.56:story==1?.27:story==6?.21:.09;
                    color+=accentLight*gloss*wet*(.7+erosion);
                }
                float distanceFade=smoothstep(4,26,length(_WorldSpaceCameraPos-p));
                color+=float3(.019,.032,.04)*distanceFade;
                float fog=1-exp(-length(_WorldSpaceCameraPos-p)*.048);
                return fixed4(lerp(color,float3(.035,.052,.067),fog*.72),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
