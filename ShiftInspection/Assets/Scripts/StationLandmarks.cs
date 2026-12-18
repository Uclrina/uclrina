using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    internal static readonly string[] LandmarkNames={"配电间","泵房","屋顶继电间"};
    internal static readonly Color32[] LandmarkColors={
        new Color32(242,182,74,255),new Color32(88,216,190,255),new Color32(235,112,97,255)
    };

    Material lettering;
    readonly GameObject[] receipts=new GameObject[3];
    readonly Renderer[,] approach=new Renderer[3,2];
    readonly Material[] bayColors=new Material[3];
    readonly Renderer[] levers=new Renderer[3], bulbs=new Renderer[4];
    readonly Vector3[] leverZero=new Vector3[3];
    readonly int[] bayReadings={-2,-2,-2};
    readonly Transform[] switches=new Transform[3];
    readonly Transform[] cabinets=new Transform[3];
    readonly Vector3[] switchRest=new Vector3[3];
    readonly float[] keyDepth=new float[3], hold=new float[3];
    readonly string[] operators=new string[3];
    readonly bool[] wired=new bool[3];
    Transform needle;
    Quaternion zero;
    Vector3 dialAxis;
    Material bridge,done;
    MaterialPropertyBlock bayTint;

    // The same technician and packed readings as the desk repeater. No local
    // simulation or network traffic from these mechanical indicators.
    void UpdateBayReadings(StationPlayer[] players) {
        if(!needle) return;
        for(int i=0;i<3;i++) {
            int reading=-1;
            string technician=null;
            bool linked=false;
            foreach(var player in players) {
                if(player.panel==i+1 && reading<0) {
                    reading=player.reading;
                    technician=player.id;
                }
                if(player.link==i+1) linked=true;
            }
            if(linked!=wired[i]) {
                wired[i]=linked;
                SetTally(i,linked);
                for(int n=0;n<2;n++) approach[i,n].sharedMaterial=linked?bridge:bayColors[i];
            }
            int prior=bayReadings[i];
            if(operators[i]!=technician) hold[i]=0;
            else if(reading>=0 && prior>=0 && reading!=prior) {
                // Passive pressure loss and the relay demonstration aren't key presses.
                bool tap=i==0 || (i==1 && (reading%101>prior%101 || prior%101-reading%101>=4)) ||
                    (i==2 && (reading%4!=prior%4 || reading/4%6!=prior/4%6));
                if(tap) hold[i]=.19f;
            }
            operators[i]=technician;
            if(prior==reading) continue;
            bayReadings[i]=reading;
            if(i==0) {
                int loads=Mathf.Max(0,reading);
                for(int n=0;n<3;n++) {
                    levers[n].transform.localPosition=leverZero[n]+Vector3.up*(.099f*(loads%7));
                    loads/=7;
                    Tint(levers[n],Color.white*(reading>=0 && reading/343==n?1.4f:.73f));
                }
            } else if(i==1) {
                int value=reading<0?26:reading%101;
                needle.rotation=Quaternion.AngleAxis((value-50)*2.4f,dialAxis)*zero;
            } else {
                for(int n=0;n<4;n++) {
                    var light=reading%4==3?new Color(1.6f,.14f,.08f):
                        Color.white*(reading/24==n+1?.82f:.28f);
                    Tint(bulbs[n],light);
                }
            }
        }
    }
    void MoveSwitches(float dt) {
        for(int i=0;i<3;i++) {
            if(!switches[i] || (hold[i]<=0 && keyDepth[i]<=0)) continue;
            float previous=keyDepth[i];
            keyDepth[i]=Mathf.MoveTowards(previous,hold[i]>0?1:0,dt*10f);
            if(previous<.8f && keyDepth[i]>=.8f) CabinetContact(i);
            switches[i].position=switchRest[i]-cabinets[i].forward*(.021f*keyDepth[i]);
            hold[i]=Mathf.Max(0,hold[i]-dt);
        }
    }
    void Tint(Renderer part,Color color) {
        bayTint??=new MaterialPropertyBlock();
        bayTint.SetColor("_Tint",color);
        part.SetPropertyBlock(bayTint);
    }

    void InstallBay(int i,Transform marker,Material themed) {
        char key=(char)('A'+i);
        var kit=Object.Instantiate(Resources.Load<GameObject>("Folklore/Bay"+key),marker,false);
        var parts=kit.GetComponentsInChildren<Renderer>();
        foreach(var part in parts) part.sharedMaterial=themed;
        Renderer Find(string name)=>System.Array.Find(parts,p=>p.name==name)
            ??throw new System.InvalidOperationException("Missing instrument "+name);
        boxes[i]=Find("Record"+key).transform;
        cabinets[i]=marker;
        switches[i]=Find("Plunger"+key).transform;
        switchRest[i]=switches[i].position;
        if(i==0) {
            for(int n=0;n<3;n++) {
                levers[n]=Find("Load"+n);
                leverZero[n]=levers[n].transform.localPosition;
            }
        } else if(i==1) {
            needle=Find("Needle").transform;
            zero=needle.rotation;
            dialAxis=marker.forward;
            var arc=Find("SafeArc").transform;
            arc.rotation=Quaternion.AngleAxis((StationTaskPanel.PumpMinimum(layout.Seed)+6-50)*2.4f,dialAxis)*arc.rotation;
        } else for(int n=0;n<4;n++) bulbs[n]=Find("Key"+n);
        var receipt=receipts[i]=new GameObject("Recovered "+key);
        receipt.transform.SetParent(marker,false);
        receipt.transform.localPosition=new Vector3(0,.65f,.554f);
        Cube("Receipt short",new Vector3(.068f,0,0),new Vector3(.11f,.03f,.012f),done,receipt.transform)
            .transform.localRotation=Quaternion.Euler(0,0,44);
        Cube("Receipt long",new Vector3(-.031f,.028f,0),new Vector3(.199f,.03f,.012f),done,receipt.transform)
            .transform.localRotation=Quaternion.Euler(0,0,-44);
        receipt.SetActive(false);
    }

    void BuildLandmarks(Material themed) {
        var equipment=Resources.Load<Shader>("StationEnamel");
        if(equipment) {
            var enamel=new Material(equipment);
            enamel.SetColor("_Tint",themed.GetColor("_Tint"));
            previewMaterials.Add(enamel);
            themed=enamel;
        }
        bridge=PreviewMaterial("Connected to duty desk",new Color32(99,207,255,255),1.5f);
        done=PreviewMaterial("Record recovered",new Color32(104,246,143,255),1.3f);
        bayTint=new MaterialPropertyBlock();

        string[] buildings={"Transformer bay","Pump gallery","Relay vault"};
        for(int i=0;i<layout.Relays.Length;i++) {
            int tile=layout.Relays[i];
            Vector3 cell=Tile(tile,0f);
            var wall=layout.BackWall(tile);
            var outward=new Vector3(wall.x,0,-wall.y);
            var marker=new GameObject(((char)('A'+i))+" "+buildings[i]).transform;
            marker.SetParent(StoryFor(tile),false);
            marker.SetPositionAndRotation(cell+outward*1.25f,Quaternion.LookRotation(-outward));
            var signal=bayColors[i]=PreviewMaterial(buildings[i]+" signal",LandmarkColors[i],1f);
            var shell=PreviewMaterial(buildings[i]+" enamel",Color.Lerp(LandmarkColors[i],new Color(.065f,.073f,.068f),.66f));

            GameObject Part(string name,Vector3 at,Vector3 size,Material finish) =>
                Cube(name,at,size,finish,marker);

            Part("Equipment bay footing",new Vector3(0,.06f,-.06f),new Vector3(2.42f,.12f,.84f),rail);
            Part("Equipment bay bulkhead",new Vector3(0,1.13f,-.39f),new Vector3(2.42f,2.25f,.13f),shell);
            for(int side=-1;side<=1;side+=2) {
                float edge=side*1.15f;
                Part("Structural jamb",new Vector3(edge,1.13f,-.04f),new Vector3(.16f,2.25f,.76f),steel);
                approach[i,(side+1)/2]=Part("Approach light",new Vector3(edge,1.84f,.35f),new Vector3(.069f,.57f,.045f),signal).GetComponent<Renderer>();
            }
            Part("Bay header",new Vector3(0,2.17f,-.035f),new Vector3(2.42f,.20f,.79f),shell);
            Part("Letter plate",new Vector3(0,2.16f,.386f),new Vector3(.49f,.26f,.042f),dark);
            AddLandmarkLetter(marker,i,"Bay identification",new Vector3(0,2.16f,.412f),Quaternion.Euler(0,180,0));
            Part("Painted bay threshold",new Vector3(0,.012f,.98f),new Vector3(1.35f,.016f,.40f),dark);
            for(int side=-1;side<=1;side+=2)
                Part("Threshold stripe",new Vector3(side*.45f,.022f,.98f),new Vector3(.25f,.009f,.064f),signal);
            AddLandmarkLetter(marker,i,"Floor identification",new Vector3(0,.025f,.98f),
                Quaternion.LookRotation(Vector3.down,Vector3.back));

            InstallBay(i,marker,themed);

            // Look over the working arm while keeping the whole cabinet in view.
            const float bracket=-.97f;
            mounts[i]=cell-outward*1.20f+marker.right*bracket+Vector3.up*2.20f;
            targets[i]=cell+outward*.54f+Vector3.up*1.28f;
            if(i==2) {
                Part("Roof camera outrigger",new Vector3(bracket,2.61f,1.22f),new Vector3(.067f,.072f,2.55f),metal);
                Part("Outrigger foot",new Vector3(bracket,2.41f,0),new Vector3(.098f,.41f,.14f),rail);
            }
        }
        UpdateBayReadings(System.Array.Empty<StationPlayer>());
    }

    void AddLandmarkLetter(Transform marker,int index,string label,Vector3 position,Quaternion rotation) {
        var sign=new GameObject(label);
        sign.transform.SetParent(marker,false);
        sign.transform.SetLocalPositionAndRotation(position,rotation);
        var text=sign.AddComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if(!lettering) {
            var shader=Resources.Load<Shader>("StationSign");
            if(shader) {
                lettering=new Material(shader){mainTexture=text.font.material.mainTexture};
                previewMaterials.Add(lettering);
            }
        }
        text.GetComponent<MeshRenderer>().sharedMaterial=lettering?lettering:text.font.material;
        text.text=((char)('A'+index)).ToString();
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.fontSize=72;
        text.characterSize=.041f;
        text.color=LandmarkColors[index];
    }
}
}
