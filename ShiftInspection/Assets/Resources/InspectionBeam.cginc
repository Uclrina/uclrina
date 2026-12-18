#ifndef INSPECTION_BEAM_INCLUDED
#define INSPECTION_BEAM_INCLUDED
sampler2D _InspectionDepth, _CrewDepth;
float4x4 _CrewProjection;
float4 _CrewEmitter;
float3 _CrewAim;
float4x4 _InspectionProjection;
float4 _InspectionParams; // inverse resolution, range, field-camera flag, crew texel
float3 _StationEye, _StationForward;
float _StationFlashlight;

float InspectionVisibility(float3 p,float incidence,sampler2D depth,float4x4 projection,float texel) {
    if (texel<=0) return 1;
    float4 q=mul(projection,float4(p,1));
    float2 uv=q.xy/max(.001,q.w);
    #if UNITY_UV_STARTS_AT_TOP
        uv.y=-uv.y;
    #endif
    uv=uv*.5+.5;

    // Scale the receiver bias with projected texel size at grazing angles.
    float bias=.003+q.w*texel*lerp(5.2,.78,saturate(incidence));
    float threshold=(q.w-bias)/_InspectionParams.y;
    float2 centre=uv/texel-.5;
    float2 t=frac(centre);
    float2 sampleUV=(floor(centre)+.5)*texel;
    float4 z;
    z.x=tex2Dlod(depth,float4(sampleUV,0,0)).r;
    z.y=tex2Dlod(depth,float4(sampleUV+float2(texel,0),0,0)).r;
    z.z=tex2Dlod(depth,float4(sampleUV+float2(0,texel),0,0)).r;
    z.w=tex2Dlod(depth,float4(sampleUV+texel,0,0)).r;
    float4 lit=step(threshold,z);
    return lerp(lerp(lit.x,lit.y,t.x),lerp(lit.z,lit.w,t.x),t.y);
}

// Warm reflected light spilling around the tighter, whiter centre.
float3 Cone(float3 p,float3 n,float3 ray,float3 axis,float power,sampler2D map,float4x4 projection,float texel) {
    float r2=max(.0036,dot(ray,ray));
    float3 incoming=ray*rsqrt(r2);
    float align=dot(incoming,axis);
    float facing=dot(n,-incoming);
    float3 response=0;
    UNITY_BRANCH if(power>0 && align>.855 && r2<441 && facing>-.05){
        float outer=smoothstep(.855,.958,align);
        float core=smoothstep(.963,.999,align);
        float3 lens=outer*float3(.64,.455,.28)+core*float3(.68,.61,.49);
        float energy=power*max(.045,facing)*(1-smoothstep(256,441,r2))/(1+.057*r2);
        response=lens*(energy*InspectionVisibility(p,facing,map,projection,texel));
    }
    return response;
}
float3 InspectionLight(float3 p,float3 n,out float3 incoming) {
    float3 ray=p-_StationEye;
    incoming=ray*rsqrt(max(.0036,dot(ray,ray)));
    float3 light=Cone(p,n,ray,_StationForward,_StationFlashlight,_InspectionDepth,_InspectionProjection,_InspectionParams.x);
    UNITY_BRANCH if(_InspectionParams.w>0) {
        float3 other=p-_CrewEmitter.xyz;
        light+=Cone(p,n,other,_CrewAim,.84*_CrewEmitter.w,_CrewDepth,_CrewProjection,_InspectionParams.w);
        if(_StationFlashlight<=0)incoming=other*rsqrt(max(.0036,dot(other,other)));
    }
    return light;
}
#endif
