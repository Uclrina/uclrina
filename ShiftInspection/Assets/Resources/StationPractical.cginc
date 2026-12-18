#ifndef STATION_PRACTICAL
#define STATION_PRACTICAL
float4 _HouseLamp, _HouseTwin, _HouseRadiance;

float Sconce(float3 p,float3 n,float3 toLight) {
    float r2=dot(toLight,toLight);
    float outer=saturate(1-r2/14.4);
    float incidence=saturate(dot(n,toLight)*rsqrt(max(.002,r2)));
    // Keep the light on its own storey even near open stairwells.
    float level=step(abs(floor((p.y+.015)/3.2)-floor(_HouseLamp.y/3.2)),.1);
    return level*outer*outer*(.24+.76*incidence)/(1+.67*r2);
}
float3 PracticalLight(float3 p,float3 n) {
    float response=Sconce(p,n,_HouseLamp.xyz-p);
    if(_HouseRadiance.w>.5) response+=Sconce(p,n,_HouseTwin.xyz-p);
    return _HouseRadiance.rgb*response;
}
// Dust illuminated along a visible line segment to a surface, occluded by the surface.
float Aureole(float3 dir,float depth,float3 centre) {
    float3 offset=centre-_WorldSpaceCameraPos;
    float along=dot(dir,offset);
    float3 delta=offset-dir*along;
    float radius2=dot(delta,delta);
    float visible=saturate((depth-along+.23)*4)*saturate(along*.66);
    return visible*(.20*exp2(-radius2*5.8)+.31*exp2(-radius2*31));
}
float3 Haze(float3 p) {
    float3 v=p-_WorldSpaceCameraPos;
    float depth=max(.01,length(v));
    float halo=Aureole(v/depth,depth,_HouseLamp.xyz);
    if(_HouseRadiance.w>.5) halo+=Aureole(v/depth,depth,_HouseTwin.xyz);
    return _HouseRadiance.rgb*halo;
}
#endif
