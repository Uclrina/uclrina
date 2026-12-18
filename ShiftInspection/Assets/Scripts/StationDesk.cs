using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    const int MonitorSurfaceLayer=25;
    Camera entrance;
    RenderTexture entranceImage;
    Material crt;
    Vector3 screenCentre;
    float refresh;
    readonly Renderer[] badges=new Renderer[8],lenses=new Renderer[8];
    int rosterMask,homeMask,lossMask,absentMask;
    bool recall;

    void InstallBoard(Transform parent,Vector3 desk,Material enamel) {
        var kit=Object.Instantiate(Resources.Load<GameObject>("Folklore/ReturnBoard"),parent,false);
        kit.transform.SetLocalPositionAndRotation(desk+new Vector3(.092f,1.533f,0),
            Quaternion.LookRotation(Vector3.right)*kit.transform.localRotation);
        foreach(var part in kit.GetComponentsInChildren<Renderer>()) {
            part.sharedMaterial=enamel;
            // The front of the imported instrument faces +Z, reversing its X axis.
            if(part.name.StartsWith("Glass")) lenses[8-int.Parse(part.name.Substring(5))]=part;
            else if(part.name.StartsWith("Badge")) badges[8-int.Parse(part.name.Substring(5))]=part;
            else continue;
            Tint(part,Color.gray*.11f);
        }
    }

    internal void RollCall(StationPlayer[] team,int localTile,bool complete,int absent=0) {
        int present=absent,home=0,lost=0;
        foreach(var p in team) {
            int bit=1<<p.badge;
            present|=bit;
            if(StationCrew.Home(p)) home|=bit;
            if(p.condition?.lost==true) lost|=bit;
        }
        // Only an existing teammate losing or regaining the carrier makes
        // noise. A late join or an expired seat must never sound like a return.
        if((absent&rosterMask&~absentMask)!=0) PlayHardware(15,.29f,.135f);
        else if((absentMask&present&~absent)!=0) PlayHardware(16,.29f,.14f);
        if(recall && (home&rosterMask&~homeMask&~absentMask)!=0 && StationLayout.IsShelter(localTile))
            PlayHardware(home==present?8:7,0,.19f);
        if(complete && !recall)PlayHardware(9,0,.18f);
        recall=complete;
        if(present==rosterMask && home==homeMask && lost==lossMask && absent==absentMask)return;
        absentMask=absent;
        rosterMask=present;homeMask=home;lossMask=lost;
        for(int i=0;i<8;i++) {
            int bit=2<<i;
            if(!lenses[i] || !badges[i])continue;
            Color off=Color.gray*.11f;
            Color band=StationCrew.Ink(i+1);
            Tint(badges[i],(present&bit)==0?off:new Color(.57f*band.r,.62f*band.g,.74f*band.b));
            Tint(lenses[i],(present&bit)==0?off:(absent&bit)!=0?new Color(.25f,.36f,.76f):(lost&bit)!=0?new Color(1,.045f,.018f):
                (home&bit)!=0?new Color(.06f,.81f,.38f):new Color(1,.33f,.025f));
        }
    }

    void InstallDeskScreen(Transform parent,Vector3 desk) {
        var surface=Resources.Load<Shader>("StationTube");
        if(!surface)return;
        screenCentre=desk+new Vector3(.25f,1.289f,0);
        var quad=new GameObject("Duty desk CCTV glass");
        quad.transform.SetParent(parent,false);
        quad.transform.localPosition=screenCentre;
        var w=Vector3.forward*.258f;
        var h=Vector3.up*.177f;
        var mesh=new Mesh {
            name="Recessed glass",
            vertices=new[]{-w-h,-w+h,w+h,w-h},
            triangles=new[]{0,1,2,0,2,3},
            uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}
        };
        mesh.RecalculateBounds();
        meshes.Add(mesh);
        quad.AddComponent<MeshFilter>().sharedMesh=mesh;
        crt=new Material(surface);
        previewMaterials.Add(crt);
        quad.AddComponent<MeshRenderer>().sharedMaterial=crt;
        var aim=Tile(StationLayout.SecurityConsole,1.08f)+Vector3.forward*.32f;
        var mount=desk+new Vector3(-.175f,2.58f,-1.23f);
        Block("Entrance camera arm",mount+Vector3.left*.155f,new Vector3(.4f,.064f,.08f),rail,parent);
        var facing=Quaternion.LookRotation(aim-mount);
        var casework=Cube("Entrance camera housing",mount,new Vector3(.216f,.15f,.31f),metal,parent);
        casework.transform.localRotation=facing;
        var lens=Cube("Entrance lens",mount+facing*Vector3.forward*.166f,new Vector3(.133f,.094f,.04f),dark,parent);
        lens.transform.localRotation=facing;
        Block("Recording lamp",mount+facing*new Vector3(.078f,0,.163f),Vector3.one*.022f,led,parent);
        if(!editorOverview) quad.layer=MonitorSurfaceLayer;
    }

    // Only the physical screen receives the lobby picture. Never reveal its actors
    // through the eye camera, nor sample a render target while writing to it.
    internal void RefreshDesk(int tile,bool monitor) {
        if(!crt || monitor || StationLayout.Floor(tile)!=0 || Time.unscaledTime<refresh)return;
        var to=screenCentre-eye.transform.position;
        if(to.sqrMagnitude>120 || Vector3.Dot(to.normalized,eye.transform.forward)<.32f)return;
        if(!entrance) {
            entranceImage=new RenderTexture(384,264,16){name="Lobby analogue feed"};
            entrance=Cam("Entrance recorder",entranceImage,67);
            entrance.enabled=false;
            entrance.cullingMask=(1<<0)|(1<<StoryLayer)|(1<<SecurityOnlyLayer);
            entrance.farClipPlane=21;
            var mount=Tile(StationLayout.SecurityConsole,2.58f)+new Vector3(-1.295f,0,-1.23f);
            var focus=Tile(StationLayout.SecurityConsole,1.08f)+Vector3.forward*.32f;
            var orientation=Quaternion.LookRotation(focus-mount);
            entrance.transform.SetPositionAndRotation(mount+orientation*Vector3.forward*.205f,orientation);
            crt.mainTexture=entranceImage;
            crt.SetFloat("_Online",1);
        }
        refresh=Time.unscaledTime+.1f;
        fieldRig?.SetBodyView(false,0);
        try { entrance.Render(); }
        finally { fieldRig?.SetBodyView(true,inspector.position.y); }
    }
}
}
