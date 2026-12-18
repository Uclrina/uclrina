using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    // Coordinates are measured at the fixture centres in the seven Blender gate assemblies.
    // X runs to the operator's right, Y up, Z towards the gate's dedicated camera.
    static readonly Vector3[] fixtures={
        new(1.128f,2.11f,.086f),new(.45f,2.47f,.49f),new(-1.231f,1.96f,.15f),
        new(-1.39f,2.26f,.42f),new(.21f,2.27f,.06f),new(-.98f,1.99f,.16f),new(1.042f,2.015f,.2f)
    };
    static readonly Vector3[] spectralTint={
        new(1,.48f,.17f),new(.32f,.94f,.94f),new(1,.37f,.1f),
        new(.19f,.69f,.86f),new(1,.54f,.17f),new(.88f,.59f,.28f),new(1,.13f,.039f)
    };
    static readonly int LampPosition=Shader.PropertyToID("_HouseLamp");
    static readonly int LampSecond=Shader.PropertyToID("_HouseTwin");
    static readonly int LampColor=Shader.PropertyToID("_HouseRadiance");
    void SetPractical(int tile,int channel,bool monitor,float seconds) {
        int i=monitor?(channel<3?StationLayout.Floor(layout.Relays[channel]):channel-3):StationLayout.Floor(tile);
        var f=fixtures[i];
        var side=Vector3.Cross(sightLines[i],Vector3.up);
        var pivot=haunts[i]+sightLines[i]*f.z+Vector3.up*f.y;
        var tint=spectralTint[i];
        float gain=1;
        if(i==1) gain=1-.37f*Mathf.Pow(.5f+.5f*Mathf.Sin(seconds*1.13f),16);
        if(i==4) gain=.88f+.12f*Mathf.Sin(seconds*2.1f);
        if(i==0 || i==2 || i==6) gain=1+.044f*Mathf.Sin(seconds*3.4f)+.023f*Mathf.Sin(seconds*7.3f);
        if(watch?.Warning(i)==true) {
            float pulse=Mathf.Repeat(seconds*1.75f,1);
            gain*=pulse<.09f || (pulse>.21f && pulse<.27f)?.04f:.68f;
        }
        Shader.SetGlobalVector(LampPosition,pivot+side*f.x);
        Shader.SetGlobalVector(LampSecond,pivot-side*f.x);
        Shader.SetGlobalVector(LampColor,new Vector4(tint.x*gain,tint.y*gain,tint.z*gain,i==6?1:0));
    }
}
}
