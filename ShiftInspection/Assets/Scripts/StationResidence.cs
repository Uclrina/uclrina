using System;
using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    static readonly string[] StoryNames={
        "Votive lobby","Observation wing","Fox shrine apartments","Cistern galleries",
        "Abandoned carnival","Antler lodge","Wedding terrace"
    };
    static readonly Color32[] WallColors={
        new(178,159,131,255),new(107,136,148,255),new(183,123,98,255),new(131,170,166,255),
        new(169,118,105,255),new(103,123,114,255),new(144,75,77,255)
    };
    static readonly Color32[] FloorColors={
        new(136,129,108,255),new(79,96,105,255),new(136,100,75,255),new(106,136,132,255),
        new(137,120,97,255),new(89,88,100,255),new(102,121,133,255)
    };
    static readonly Color32[] AccentColors={
        new(99,75,58,255),new(53,76,83,255),new(126,77,51,255),new(59,102,104,255),
        new(123,42,49,255),new(73,57,47,255),new(105,27,35,255)
    };
    static readonly Color32[] FixtureColors={
        new(245,197,133,255),new(122,221,242,255),new(255,172,116,255),new(142,232,226,255),
        new(247,182,106,255),new(160,203,176,255),new(255,132,65,255)
    };

    readonly Transform[] stories=new Transform[StationLayout.Floors];
    Transform StoryFor(int tile) => stories[StationLayout.Floor(tile)];

    // One texel per grid cell. High bits store +X, -X, +Y, -Y walls.
    // Low bits store diagonal corners in ++, +-, -+, -- order.
    // Texture belongs to this instance, including a partially prepared lobby.
    Texture2D wallEdges;
    void BuildEdges() {
        const int w=StationLayout.W,h=StationLayout.H;
        var edges=new Color32[StationLayout.TileCount];
        for(int i=0;i<edges.Length;i++) {
            if(!layout.Open(i)) continue;
            int x=StationLayout.X(i),y=StationLayout.Y(i),f=StationLayout.Floor(i);
            int Solid(int u,int v) => layout.Open(x+u,y+v,f) || StationLayout.IsShaft(x+u,y+v)?0:1;
            byte Pair(int u,int v,int a,int b) => (byte)(170*Solid(u,v)+85*Solid(a,b));
            edges[i]=new Color32(Pair(1,0,1,1),Pair(-1,0,1,-1),Pair(0,1,-1,1),Pair(0,-1,-1,-1));
        }
        wallEdges=new Texture2D(w,h*StationLayout.Floors,TextureFormat.RGBA32,false,true){
            name="Residence wall edges",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
        };
        wallEdges.SetPixels32(edges);
        wallEdges.Apply(false,true);
    }

    static void PlaceKit(GameObject prefab,Transform parent,Vector3 position,Quaternion rotation,Material finish) {
        if(!prefab || !finish) return;
        var item=UnityEngine.Object.Instantiate(prefab,parent,false);
        item.transform.SetLocalPositionAndRotation(position,rotation*item.transform.localRotation);
        foreach(var part in item.GetComponentsInChildren<Renderer>()) part.sharedMaterial=finish;
    }

    System.Collections.Generic.IEnumerable<int> BuildResidence() {
        BuildEdges();
        var themedShader=Resources.Load<Shader>("FolkloreSkin");
        Material themed=null;
        if(themedShader) {
            themed=new Material(themedShader);
            themed.SetColor("_Tint",new Color(.77f,.74f,.72f));
            previewMaterials.Add(themed);
        }
        var stairs=PreviewMaterial("Worn stair concrete",new Color32(140,135,123,255));
        var treads=PreviewMaterial("Stair nosing",new Color32(174,152,108,255),.07f);
        var facadeGlass=PreviewMaterial("Unlit apartment window glass",new Color32(39,59,71,255),.08f);
        for(int level=0;level<StationLayout.Floors;level++) {
            var story=new GameObject((level+1)+"F "+StoryNames[level]).transform;
            story.SetParent(root.transform,false);
            stories[level]=story;
            var wall=PreviewMaterial(StoryNames[level]+" walls",WallColors[level]);
            var surface=PreviewMaterial(StoryNames[level]+" floor",FloorColors[level]);
            foreach(var skin in new[]{surface,wall}) {
                skin.SetTexture("_WallEdges",wallEdges);
                skin.SetVector("_StoryGrid",new Vector4(1f/StationLayout.W,1f/wallEdges.height,
                    level*StationLayout.H,Cell));
            }
            var accent=PreviewMaterial(StoryNames[level]+" trim",AccentColors[level]);
            var bulb=PreviewMaterial(StoryNames[level]+" fixtures",FixtureColors[level],.83f);
            // Plinth and paint only where the original plaster is exposed.
            if(level==0 || level==1 || level==2) wall.SetFloat("_WallPaint",1);
            if(level==1) accent.SetFloat("_ResidentialFinish",5);
            if(wall.HasProperty("_ResidentialFinish")) wall.SetFloat("_ResidentialFinish",level==3?3:level==4?4:0);
            if(surface.HasProperty("_ResidentialFinish"))
                surface.SetFloat("_ResidentialFinish",level==5 || level==2?2:level==4 || level==6?4:1);
            if(surface.HasProperty("_Floor")) surface.SetFloat("_Floor",level==3?.9f:.23f);

            var gate=Resources.Load<GameObject>("Folklore/Gate"+(level+1));
            var panelKit=Resources.Load<GameObject>("Folklore/Panel"+(level+1));
            var haunt=NightWatch.Site(layout,level);
            var towardCamera=(Tile(haunt.camera,0)-Tile(haunt.tile,0)).normalized;
            Transform furnishing=null;
            var bays=new System.Collections.Generic.List<(Transform bay,int style,int variant,float score,bool lamp)>();
            float bestWall=float.MaxValue;
            var dressing=new System.Random(unchecked(layout.Seed*397+level));
            bool roof=level==StationLayout.Floors-1;
            bool IsOpen(int x,int y) => layout.Open(x,y,level);
            for(int y=0;y<StationLayout.H;y++) for(int x=0;x<StationLayout.W;x++) {
                int tile=StationLayout.Id(x,y,level);
                var p=Tile(tile,0);
                int feature=(x*23+y*17+layout.Seed)&31;
                if(!IsOpen(x,y)) {
                    if(roof && x>0 && x<StationLayout.W-1 && y>0 && y<StationLayout.H-1 &&
                        !StationLayout.IsShaft(x,y))
                        Block("Roof service slab",p+Vector3.down*.13f,new Vector3(Cell,.26f,Cell),surface,story);
                    if(!roof && x>0 && x<StationLayout.W-1 && y>0 && y<StationLayout.H-1) {
                        if(x==1) BlankExterior(story,p,Vector3.left,level,feature,wall,accent,facadeGlass,bulb);
                        if(x==StationLayout.W-2) BlankExterior(story,p,Vector3.right,level,feature,wall,accent,facadeGlass,bulb);
                        if(y==1) BlankExterior(story,p,Vector3.forward,level,feature,wall,accent,facadeGlass,bulb);
                        if(y==StationLayout.H-2) BlankExterior(story,p,Vector3.back,level,feature,wall,accent,facadeGlass,bulb);
                    }
                    continue;
                }
                Block("Floor slab",p+Vector3.down*.13f,new Vector3(Cell,.26f,Cell),surface,story);
                bool reserved=StationLayout.IsShelter(tile) || StationLayout.StairDestination(tile)>=0 ||
                    Array.IndexOf(layout.Relays,tile)>=0;
                bool center=tile==haunt.tile;
                if(center) PlaceKit(gate,story,p,Quaternion.LookRotation(towardCamera),themed);
                if(roof && tile==haunt.camera && !reserved) {
                    var axis=towardCamera;
                    var carpet=Cube("Wedding runner",p+Vector3.up*.008f,new Vector3(1.812f,.012f,Cell),accent,story);
                    carpet.transform.localRotation=Quaternion.LookRotation(axis);
                    foreach(float edge in new[]{-.81f,.81f}) {
                        var hem=Cube("Gold hem",p+Vector3.up*.018f+Vector3.Cross(Vector3.up,axis)*edge,
                            new Vector3(.028f,.004f,Cell),brass,story);
                        hem.transform.localRotation=carpet.transform.localRotation;
                    }
                }
                if(!roof && !editorOverview)
                    Block("Plaster ceiling",p+Vector3.up*2.91f,new Vector3(Cell,.19f,Cell),wall,story);

                if(!center && ((x+3*y)%4==0 || tile==StationLayout.Exit)) {
                    if(!roof) {
                        float height=level==5?2.59f:2.72f;
                        var fitting=p+Vector3.up*height;
                        if(tile==haunt.camera)fitting+=Vector3.Cross(Vector3.up,towardCamera)*.72f;
                        Block("Ceiling light base",fitting,new Vector3(.87f,.12f,.33f),accent,story);
                        Block("Ceiling lamp diffuser",fitting+Vector3.down*.079f,new Vector3(.66f,.049f,.25f),bulb,story);
                    }
                }

                for(int side=0;side<4;side++) {
                    int dx=side==0?1:side==2?-1:0,dy=side==1?1:side==3?-1:0;
                    if(IsOpen(x+dx,y+dy)) continue;
                    if(StationLayout.IsShaft(x+dx,y+dy)) {
                        if(dx==0 && StationLayout.StairDestination(tile)<0)
                            ShaftGuard(story,p+new Vector3(0,0,-dy)*Cell*.49f,accent,treads);
                        continue;
                    }
                    var outward=new Vector3(dx,0,-dy);
                    bool exterior=x+dx==0 || x+dx==StationLayout.W-1 || y+dy==0 || y+dy==StationLayout.H-1;
                    bool roofEquipment=roof && x+dx>=5 && x+dx<=7 && (y+dy==2 || y+dy==6);
                    float height=roof?(exterior?1.06f:roofEquipment?.64f:2.55f):2.85f;
                    var bay=WallBay(story,p,outward);
                    Block(roof && exterior?"Roof parapet":"Plaster wall",new Vector3(0,height*.5f,0),
                        new Vector3(Cell+.15f,height,.16f),wall,bay);
                    Block(roof && exterior?"Parapet coping":"Skirting board",new Vector3(0,roof && exterior?height:.095f,.095f),
                        new Vector3(Cell+.10f,roof && exterior?.09f:.19f,.058f),accent,bay);
                    if(exterior && !roof)
                        DressFacade(level,bay,accent,facadeGlass,bulb,(feature+side)%5,tile==StationLayout.Exit && dx<0);
                    if(!reserved && !center && !roofEquipment) {
                        var offset=p-Tile(haunt.tile,0);
                        float score=offset.sqrMagnitude+Mathf.Abs(Vector3.Dot(towardCamera,outward))*5
                            +(tile==haunt.camera?-10:0)+((feature+side)%5)*.12f;
                        if(score<bestWall) { furnishing=bay; bestWall=score; }
                    }
                    bool entrance=level==0 && y==1 && x<=4;
                    bool low=roof && (exterior || roofEquipment);
                    // A single distinctive architectural feature per floor. Prefer the wall
                    // behind the encounter, away from either jamb, entrance and task bays.
                    bool candidate=!reserved && !entrance && !roofEquipment && (!roof || exterior) &&
                        (!center || Vector3.Dot(outward,towardCamera)<-.9f);
                    int style=(feature+side*7)%11;
                    bool door=style==0 || style==3 || style==8;
                    bool decorate=!low && !reserved && !center && bay!=furnishing;
                    bool lamp=low && (feature+side)%5==0;
                    if(candidate || decorate || lamp) {
                        var offset=(p-Tile(haunt.tile,0))/Cell+outward*.5f;
                        float along=Vector3.Dot(offset,towardCamera);
                        float score=offset.sqrMagnitude+Mathf.Max(0,along)*8+
                            Vector3.Dot(outward,towardCamera)*2+((feature+side)%5)*.09f;
                        bays.Add((bay,decorate && !door && !roof?style:-1,
                            decorate && door?dressing.Next(3):-1,candidate?score:float.PositiveInfinity,lamp));
                    }
                    if(!low) {
                        if(level==0 || level==3)
                            Block("Wainscot",new Vector3(0,.49f,.085f),new Vector3(Cell,.72f,.025f),accent,bay);
                        bool equipment=tile==StationLayout.SecurityConsole || Array.IndexOf(layout.Relays,tile)>=0;
                        if(!equipment && level==3) {
                            Block("Overhead return pipe",new Vector3(0,2.56f,.19f),new Vector3(Cell,.08f,.09f),accent,bay);
                            Block("Rusted saddle",new Vector3(.92f,2.56f,.18f),new Vector3(.075f,.15f,.21f),metal,bay);
                        }
                        if(level==5 && StationLayout.StairDestination(tile)>=0)
                            Block("Landing guide",new Vector3(0,.29f,.116f),new Vector3(.59f,.043f,.025f),bulb,bay);
                    }
                }
            }
            Transform reveal=null;
            float nearest=float.PositiveInfinity;
            foreach(var slot in bays) if(slot.bay!=furnishing && slot.score<nearest) {
                nearest=slot.score;
                reveal=slot.bay;
            }
            foreach(var slot in bays) {
                if(slot.bay==furnishing) continue;
                if(slot.bay==reveal)
                    PlaceKit(Resources.Load<GameObject>("Folklore/Reveal"+(level+1)),reveal,
                        new Vector3(0,0,level==0 || level==3?.126f:.09f),Quaternion.identity,themed);
                else if(slot.lamp) Block("Terrace marker light",new Vector3(0,.83f,.137f),new Vector3(.27f,.12f,.04f),bulb,slot.bay);
                else if(slot.variant>=0) DressResidentialWall(level,slot.bay,accent,bulb,slot.variant);
                else if(slot.style>=0) PeriodDetails(level,slot.bay,accent,bulb,slot.style);
            }
            if(furnishing) PlaceKit(panelKit,furnishing,new Vector3(0,0,.20f),Quaternion.identity,themed);
            foreach(int x in StationLayout.StairColumns) {
                var shaft=Tile(StationLayout.Id(x,4,level),0);
                for(int side=-1;side<=1;side+=2)
                    Block("Stairwell side wall",shaft+new Vector3(side*1.61f,StationLayout.FloorHeight*.5f,0),
                        new Vector3(.24f,StationLayout.FloorHeight,Cell+.08f),wall,story);
                foreach(int y in new[]{3,5}) {
                    int landing=StationLayout.Id(x,y,level),to=StationLayout.StairDestination(landing);
                    if(to<0) continue;
                    var towards=new Vector3(0,0,y-4);
                    var sign=Resources.Load<GameObject>("Folklore/Landing"+(level+1)+(StationLayout.Floor(to)+1));
                    PlaceKit(sign,story,Tile(landing,2.416f)+towards*1.675f,
                        Quaternion.LookRotation(-towards),themed);
                }
                if(!roof) BuildFlight(story,x,level,stairs,treads,accent,bulb);
                else Block("Stairwell roof slab",shaft+Vector3.up*2.91f,new Vector3(Cell,.19f,Cell),wall,story);
            }
            StoriesReady=level+1;
            yield return StoriesReady;
        }

        BuildResidenceAnchors(themed);
        if(!editorOverview) BuildSkyline();
        yield return StoriesReady;
        FinishMasonry();
        yield return StoriesReady;
        BuildLandmarks(themed);
        yield return StoriesReady;
    }

    void PeriodDetails(int level,Transform bay,Material frame,Material light,int style) {
        void Part(string name,float x,float h,float z,float width,float height,float depth,Material mat) =>
            Block(name,new Vector3(x,h,z),new Vector3(width,height,depth),mat,bay);
        switch(level) {
            case 0:
                Part("Walnut cap",0,.89f,.151f,Cell,.056f,.12f,frame);
                if(style==4 || style==9) {
                    Part("Porcelain fixture",.82f,2.06f,.153f,.19f,.38f,.14f,frame);
                    Part("Milk glass",.82f,2.06f,.243f,.13f,.24f,.06f,light);
                }
                break;
            case 1:
                Part("Ward handrail",0,.92f,.18f,Cell,.091f,.108f,frame);
                if(style==1 || style==5) {
                    Part("Inset hatch",-.411f,1.56f,.106f,1.46f,.83f,.051f,metal);
                    Part("Frosted glazing",-.411f,1.56f,.141f,1.328f,.696f,.031f,frame);
                }
                break;
            case 2:
                Part("Timber lintel",0,2.49f,.123f,Cell,.143f,.081f,frame);
                if(style%2==0) {
                    Part("Recessed sill",.31f,1.08f,.21f,1.56f,.081f,.29f,frame);
                    for(int k=0;k<5;k++) Part("Bamboo slat",-.39f+k*.342f,1.8f,.124f,.032f,1.394f,.045f,frame);
                }
                break;
            case 3:
                if(style%3==1) Part("Drain riser",-.84f,1.29f,.196f,.097f,2.58f,.11f,metal);
                break;
            case 4:
                if(style==2 || style==6) {
                    Part("Old notice case",-.32f,1.491f,.131f,.913f,1.233f,.084f,brass);
                    Part("Faded velvet backing",-.32f,1.491f,.182f,.834f,1.141f,.031f,frame);
                }
                if(style==1 || style==7) Part("Footlight",.65f,.25f,.156f,.233f,.074f,.059f,light);
                break;
            case 5:
                Part("Plank dado",0,.674f,.108f,Cell,1.173f,.051f,frame);
                for(int k=0;k<4;k++) Part("Plank reveal",0,.28f+k*.269f,.137f,Cell,.014f,.018f,dark);
                if(style%3==0) Part("Oak stud",.753f,1.401f,.162f,.167f,2.787f,.151f,frame);
                break;
        }
    }

    void ShaftGuard(Transform story,Vector3 at,Material frame,Material cap) {
        for(int i=-2;i<=2;i++)
            Block("Stair guard picket",at+new Vector3(i*.63f,.55f,0),new Vector3(.056f,1.1f,.06f),frame,story);
        Block("Stair guard rail",at+Vector3.up*1.09f,new Vector3(2.77f,.067f,.09f),cap,story);
    }

    static Transform WallBay(Transform story,Vector3 tile,Vector3 outward) {
        var bay=new GameObject("Wall bay").transform;
        bay.SetParent(story,false);
        bay.SetLocalPositionAndRotation(tile+outward*(Cell*.5f+.06f),Quaternion.LookRotation(-outward));
        return bay;
    }

    void BlankExterior(Transform story,Vector3 tile,Vector3 outward,int level,int pattern,
        Material wall,Material frame,Material glass,Material lamp) {
        var bay=WallBay(story,tile,outward);
        Block("Exterior wall",new Vector3(0,1.425f,0),new Vector3(Cell+.15f,2.85f,.16f),wall,bay);
        DressFacade(level,bay,frame,glass,lamp,pattern%5,false);
    }

    void DressFacade(int level,Transform bay,Material frame,Material glass,Material lamp,int variant,bool entry) {
        Block("Facade slab edge",new Vector3(0,2.96f,-.045f),new Vector3(Cell+.15f,.31f,.23f),frame,bay);
        float width=entry?2.68f:level==3?1.18f:1.82f;
        float height=entry?2.28f:level==0?1.69f:level==3?.65f:1.37f;
        float y=entry?1.16f:level==3?1.87f:1.56f;
        Block(entry?"Street entry frame":"Apartment window surround",new Vector3(0,y,-.115f),
            new Vector3(width+.12f,height+.12f,.106f),frame,bay);
        for(int side=-1;side<=1;side+=2)
            Block("Facade window pane",new Vector3(side*width*.25f,y,-.178f),
                new Vector3(width*.46f,height,.038f),level<3 && variant==0 && side>0?lamp:glass,bay);
        Block("Exterior window sill",new Vector3(0,y-height*.5f,-.18f),
            new Vector3(width+.27f,.085f,.26f),metal,bay);
        if(level==4 || level==5) {
            var panel=Cube("Exterior window board",new Vector3(0,y,-.219f),
                new Vector3(width+.16f,.155f,.04f),frame,bay);
            panel.transform.localRotation=Quaternion.Euler(0,0,level==4?14f:-18f);
        }
        if((level!=1 && level!=2) || variant%2!=0) return;
        Block("Apartment balcony base",new Vector3(0,.19f,-.58f),new Vector3(2.48f,.21f,.98f),frame,bay);
        Block("Apartment balcony cap",new Vector3(0,1.11f,-1.04f),new Vector3(2.48f,.065f,.075f),metal,bay);
        for(int i=-3;i<=3;i++)
            Block("Apartment balcony railing",new Vector3(i*.38f,.68f,-1.04f),new Vector3(.055f,.88f,.055f),metal,bay);
        for(int side=-1;side<=1;side+=2)
            Block("Apartment balcony return",new Vector3(side*1.225f,1.11f,-.60f),
                new Vector3(.075f,.065f,.93f),metal,bay);
    }

    void BuildFlight(Transform story,int x,int level,Material stairs,Material edges,Material frame,Material bulb) {
        int lower=StationLayout.Id(x,StationLayout.UpLandingY(x),level);
        int upper=StationLayout.StairDestination(lower);
        Vector3 origin=Tile(lower,0),end=Tile(upper,0);
        var along=new Vector3(0,0,Mathf.Sign(end.z-origin.z));
        Vector3 start=origin+along*StationLayout.LandingRun;
        const int steps=18;
        float rise=StationLayout.FloorHeight/steps,run=StationLayout.StairRun/steps;
        for(int i=0;i<steps;i++) {
            Vector3 step=start+along*((i+.5f)*run)+Vector3.up*(i*rise);
            Block("Concrete stair tread",step,new Vector3(2.83f,2*rise,run+.012f),stairs,story);
            Block("Worn stair nosing",step+Vector3.up*(rise+.004f)-along*(run*.37f),
                new Vector3(2.79f,.014f,.044f),edges,story);
        }
        Vector3 slope=along*StationLayout.StairRun+Vector3.up*StationLayout.FloorHeight;
        for(int side=-1;side<=1;side+=2) {
            Vector3 center=start+slope*.5f+new Vector3(side*1.27f,.93f,0);
            var handrail=Cube("Stair handrail",center,new Vector3(.073f,.077f,slope.magnitude+.22f),frame,story);
            handrail.transform.localRotation=Quaternion.LookRotation(slope);
            for(int i=1;i<=3;i++)
                Block("Stair handrail stanchion",start+slope*(i*.25f)+new Vector3(side*1.27f,.45f,0),
                    new Vector3(.05f,.88f,.05f),frame,story);
        }
        Block("Stairwell landing light",start+slope*.5f+new Vector3(-1.469f,1.25f,0),
            new Vector3(.04f,.17f,.46f),bulb,story);
    }

    void DressResidentialWall(int level,Transform bay,Material accent,Material bulb,int variant) {
        switch(level) {
            case 0:
                if(variant==0) Mailboxes(bay,accent);
                else Window(bay,accent,bulb,false);
                break;
            case 1:
            case 2:
                ApartmentDoor(bay,accent,level==2,false,variant);
                if(level==2) {
                    Block("Light under door",new Vector3(0,.038f,.27f),new Vector3(1.03f,.028f,.032f),bulb,bay);
                    Block("Light along jamb",new Vector3(.548f,1.04f,.259f),new Vector3(.012f,2f,.023f),bulb,bay);
                }
                if(variant==0) Planter(bay,new Vector3(1.13f,0,.66f),accent);
                if(level==2 && variant==1) Bicycle(bay,accent);
                break;
            case 3:
                Laundry(bay,accent,bulb,variant==0);
                break;
            case 4:
                Renovation(bay,accent);
                Block("Hanging flex",new Vector3(.9f,2.49f,.37f),new Vector3(.023f,.64f,.023f),dark,bay);
                Block("Site lamp hood",new Vector3(.9f,2.17f,.37f),new Vector3(.32f,.09f,.22f),metal,bay);
                Block("Site work light",new Vector3(.9f,2.10f,.37f),new Vector3(.24f,.06f,.16f),bulb,bay);
                break;
            case 5:
                ApartmentDoor(bay,accent,false,true);
                if(variant==0) Window(bay,accent,bulb,true);
                break;
            case 6:
                Block("Roof plant room door",new Vector3(0,1f,.17f),new Vector3(1.17f,2f,.145f),accent,bay);
                Block("Roof latch",new Vector3(.44f,1.02f,.26f),new Vector3(.14f,.044f,.049f),metal,bay);
                break;
        }
    }

    void Mailboxes(Transform bay,Material accent) {
        Block("Tenant mail cabinet",new Vector3(0,1.37f,.17f),new Vector3(2.64f,1.27f,.22f),accent,bay);
        for(int row=0;row<3;row++) for(int col=0;col<6;col++) {
            float x=(col-2.5f)*.42f,y=1.02f+row*.34f;
            Block("Mail flap",new Vector3(x,y,.297f),new Vector3(.36f,.275f,.035f),metal,bay);
            Block("Mail slot",new Vector3(x,y+.053f,.322f),new Vector3(.22f,.03f,.013f),dark,bay);
        }
    }

    void Window(Transform bay,Material frame,Material bulb,bool boarded) {
        Block("Window frame",new Vector3(0,1.58f,.14f),new Vector3(2.00f,1.27f,.12f),frame,bay);
        Block("Window glass",new Vector3(0,1.58f,.213f),new Vector3(1.84f,1.11f,.032f),dark,bay);
        Block("Street reflection",new Vector3(-.53f,1.69f,.235f),new Vector3(.24f,.86f,.012f),boarded?steel:bulb,bay);
        for(int i=-1;i<=1;i++)
            Block("Window mullion",new Vector3(i*.58f,1.58f,.25f),new Vector3(.052f,1.14f,.06f),frame,bay);
        Block("Window sill",new Vector3(0,.99f,.24f),new Vector3(2.1f,.075f,.31f),metal,bay);
        if(boarded) CrossBoards(bay,frame,new Vector3(0,1.45f,.29f));
    }

    void ApartmentDoor(Transform bay,Material wood,bool family,bool boarded,int variant=0) {
        Block("Apartment door frame",new Vector3(0,1.10f,.14f),new Vector3(1.28f,2.2f,.14f),rail,bay);
        Block(boarded?"Vacant apartment door":"Wood apartment door",
            new Vector3(0,1.06f,.224f),new Vector3(1.09f,2.08f,.08f),wood,bay);
        for(int i=0;i<2;i++)
            Block("Inset door panel",new Vector3(0,.61f+i*.89f,.267f),new Vector3(.73f,.60f,.025f),grime,bay);
        Block("Brass lever",new Vector3(.44f,.99f,.297f),new Vector3(.16f,.047f,.059f),brass,bay);
        Block("Peephole",new Vector3(0,1.64f,.281f),new Vector3(.06f,.063f,.022f),brass,bay);
        if(!boarded) {
            var mat=Cube("Door mat",new Vector3(.07f*(variant-1),.012f,.6f),
                new Vector3(.90f+.12f*variant,.025f,.52f),variant==0?grime:family?brass:wood,bay);
            mat.transform.localRotation=Quaternion.Euler(0,variant*4-3,0);
            for(int side=-1;side<=1;side+=2)
                Block("Coir border",new Vector3(0,.52f,side*.38f),new Vector3(.94f,.04f,.045f),dark,mat.transform);
        }
        if(boarded) CrossBoards(bay,steel,new Vector3(0,1.20f,.32f));
    }

    void CrossBoards(Transform bay,Material wood,Vector3 center) {
        for(int i=-1;i<=1;i+=2) {
            var plank=Cube("Board across opening",center+Vector3.up*i*.22f,
                new Vector3(1.69f,.17f,.051f),wood,bay);
            plank.transform.localRotation=Quaternion.Euler(0,0,i*22);
        }
    }

    void Planter(Transform parent,Vector3 at,Material pot) {
        Cylinder("Clay planter",at+Vector3.up*.19f,new Vector3(.38f,.19f,.37f),pot,Quaternion.identity,parent);
        for(int i=0;i<5;i++) {
            var leaf=Cube("Pot plant leaf",at+new Vector3((i-2)*.069f,.51f+i%2*.13f,0),
                new Vector3(.10f,.38f,.062f),olive,parent);
            leaf.transform.localRotation=Quaternion.Euler(i%2*24,0,(i-2)*20);
        }
    }

    void Bicycle(Transform bay,Material paint) {
        for(int i=-1;i<=1;i+=2) {
            var axle=new Vector3(i*.47f,.29f,.53f);
            Cylinder("Bicycle tire",axle,new Vector3(.55f,.033f,.55f),boots,Quaternion.Euler(90,0,0),bay);
            Cylinder("Bicycle wheel",axle+Vector3.forward*.037f,new Vector3(.46f,.007f,.46f),metal,Quaternion.Euler(90,0,0),bay);
        }
        for(int i=-1;i<=1;i+=2) {
            var tube=Cube("Bicycle frame",new Vector3(i*.23f,.5f,.59f),new Vector3(.56f,.047f,.045f),paint,bay);
            tube.transform.localRotation=Quaternion.Euler(0,0,-i*42f);
        }
        Block("Bicycle seat",new Vector3(-.23f,.74f,.59f),new Vector3(.34f,.075f,.09f),boots,bay);
        Block("Bicycle handlebar",new Vector3(.37f,.85f,.59f),new Vector3(.30f,.05f,.065f),metal,bay);
    }

    void Laundry(Transform bay,Material accent,Material bulb,bool machines) {
        if(machines) {
            for(int i=-1;i<=1;i+=2) {
                float x=i*.53f;
                Block("Washer cabinet",new Vector3(x,.53f,.48f),new Vector3(.88f,1.06f,.77f),metal,bay);
                var drum=new Vector3(x,.52f,.895f);
                Cylinder("Washer drum rim",drum,new Vector3(.62f,.045f,.62f),accent,Quaternion.Euler(90,0,0),bay);
                Cylinder("Washer drum glass",drum+Vector3.forward*.053f,new Vector3(.47f,.023f,.47f),dark,Quaternion.Euler(90,0,0),bay);
                Block("Washer switch",new Vector3(x+.23f,.96f,.879f),new Vector3(.19f,.042f,.027f),bulb,bay);
            }
        } else {
            for(int i=-1;i<=1;i+=2) {
                float x=i*.47f;
                Cylinder("Exposed water pipe",new Vector3(x,1.32f,.27f),new Vector3(.12f,1.26f,.12f),accent,Quaternion.identity,bay);
                Cylinder("Pipe valve wheel",new Vector3(x,.99f,.38f),new Vector3(.29f,.049f,.29f),brass,Quaternion.Euler(90,0,0),bay);
            }
            Block("Water pipe bridge",new Vector3(0,1.83f,.29f),new Vector3(1.18f,.095f,.12f),metal,bay);
        }
    }

    void Renovation(Transform bay,Material wood) {
        for(int i=-2;i<=2;i++)
            Block("Exposed wall stud",new Vector3(i*.63f,1.37f,.16f),new Vector3(.076f,2.72f,.14f),wood,bay);
        for(int i=0;i<3;i++) {
            var sheet=Cube("Leaning renovation sheet",new Vector3(-.71f+i*.68f,.66f,.39f+i*.055f),
                new Vector3(.70f,1.32f,.064f),i==1?metal:wood,bay);
            sheet.transform.localRotation=Quaternion.Euler(-13f,0,0);
        }
    }

    void BuildResidenceAnchors(Material themed) {
        var entry=stories[0];
        var doors=new GameObject("Street entrance").transform;
        doors.SetParent(entry,false);
        doors.SetLocalPositionAndRotation(Tile(StationLayout.Exit,0)+Vector3.left*1.78f,Quaternion.Euler(0,90,0));
        var lobbyWood=PreviewMaterial("Lobby walnut",AccentColors[0]);
        var pavement=PreviewMaterial("Street reflection",new Color32(123,150,140,255),.26f);
        Block("Vestibule frame",new Vector3(0,1.17f,.17f),new Vector3(2.89f,2.37f,.18f),metal,doors);
        for(int i=-1;i<=1;i+=2) {
            float x=i*.69f;
            Block("Street door glazing",new Vector3(x,1.29f,.275f),new Vector3(1.28f,1.73f,.038f),pavement,doors);
            Block("Street door kickplate",new Vector3(x,.278f,.295f),new Vector3(1.28f,.32f,.04f),lobbyWood,doors);
            Block("Street door handle",new Vector3(i*.18f,1.01f,.33f),new Vector3(.25f,.05f,.095f),metal,doors);
        }
        var mail=new GameObject("Entrance mailbox bank").transform;
        mail.SetParent(entry,false);
        mail.SetLocalPositionAndRotation(Tile(StationLayout.Id(2,1,0),0)+Vector3.forward*1.70f,Quaternion.Euler(0,180,0));
        Mailboxes(mail,lobbyWood);
        Planter(entry,Tile(StationLayout.Id(3,1,0),0)+new Vector3(.81f,0,1.21f),lobbyWood);
        var bench=Tile(StationLayout.Id(4,1,0),0)+Vector3.forward*1.16f;
        Block("Lobby waiting bench",bench+Vector3.up*.44f,new Vector3(2.15f,.14f,.47f),lobbyWood,entry);
        for(int i=-1;i<=1;i+=2)
            Block("Bench foot",bench+new Vector3(.80f*i,.19f,0),new Vector3(.09f,.38f,.45f),metal,entry);
        var duty=PreviewMaterial("Duty lamp",new Color32(255,194,112,255),1.15f);
        Block("Mailbox light hood",new Vector3(0,2.13f,.31f),new Vector3(2.71f,.11f,.45f),metal,mail);
        Block("Mailbox strip",new Vector3(0,2.055f,.48f),new Vector3(2.57f,.042f,.091f),duty,mail);
        for(int i=0;i<5;i++)
            Cube("Uncollected envelope",new Vector3(-.84f+i*.42f,1.06f+(i%3)*.34f,.361f),
                new Vector3(.165f,.011f,.13f),pavement,mail).transform.localRotation=Quaternion.Euler(22,0,0);
        var concierge=Tile(StationLayout.SecurityConsole,0)+Vector3.left*1.12f;
        if(themed) {
            var arrow=Resources.Load<GameObject>("Folklore/DeskGuide");
            PlaceKit(arrow,entry,Tile(StationLayout.Exit,2.326f)+new Vector3(2.15f,0,.36f),
                Quaternion.LookRotation(Vector3.left),themed);
            PlaceKit(arrow,entry,Tile(StationLayout.SecurityConsole,2.326f)+new Vector3(-.99f,0,1.03f),
                Quaternion.identity,themed);
            var strip=PreviewMaterial("Duty path enamel",new Color32(87,185,148,255),.39f);
            var origin=Tile(StationLayout.Exit,.012f)+Vector3.right*.47f;
            float span=2*StationLayout.TileMeters;
            for(int i=0;i<20;i++) {
                var point=origin+Vector3.back*((i+.5f)*span/20);
                Block("Duty path",point,new Vector3(.088f,.012f,span/20-.016f),strip,entry);
            }
            Block("Duty path return",origin+Vector3.back*span+Vector3.left*.51f,
                new Vector3(1.1f,.012f,.09f),strip,entry);
            for(int j=1;j<=4;j++) for(int side=-1;side<=1;side+=2) {
                var point=origin+Vector3.back*(j*1.55f)+Vector3.right*(side*.102f);
                Cube("Duty chevron",point,new Vector3(.062f,.012f,.254f),strip,entry)
                    .transform.localRotation=Quaternion.Euler(0,side*45,0);
            }
            var enamel=new Material(themed);
            enamel.SetVector("_DutyLight",concierge+new Vector3(.065f,1.372f,-.663f));
            previewMaterials.Add(enamel);
            PlaceKit(Resources.Load<GameObject>("Folklore/PanelDuty"),entry,concierge,
                Quaternion.LookRotation(Vector3.right),enamel);
            InstallBoard(entry,concierge,enamel);
        }
        InstallDeskScreen(entry,concierge);
        var roof=stories[StationLayout.Floors-1];
        var tankBase=Tile(StationLayout.Id(6,2,StationLayout.Floors-1),0);
        var tank=PreviewMaterial("Rain-darkened water tank",new Color32(69,97,115,255));
        Cylinder("Communal water tank",tankBase+Vector3.up*1.47f,new Vector3(2.7f,1.37f,2.7f),tank,Quaternion.identity,roof);
        Cylinder("Water tank cap",tankBase+Vector3.up*2.88f,new Vector3(2.78f,.092f,2.78f),metal,Quaternion.identity,roof);
        for(int ring=0;ring<4;ring++)
            Cylinder("Water tank collar",tankBase+Vector3.up*(.45f+ring*.63f),new Vector3(2.75f,.043f,2.75f),metal,Quaternion.identity,roof);
        var beacon=PreviewMaterial("Tank warning lens",new Color32(244,80,52,255),1.2f);
        Block("Tank vent",tankBase+Vector3.up*3.41f,new Vector3(.13f,.92f,.13f),metal,roof);
        Block("Tank beacon",tankBase+Vector3.up*3.93f,new Vector3(.14f,.14f,.14f),beacon,roof);
        for(int side=-1;side<=1;side+=2)
            Block("Tank ladder rail",tankBase+new Vector3(side*.24f,1.65f,1.42f),new Vector3(.05f,3.3f,.05f),metal,roof);
        for(int i=0;i<10;i++)
            Block("Tank ladder rung",tankBase+new Vector3(0,.27f+i*.30f,1.42f),new Vector3(.48f,.04f,.04f),metal,roof);
        var clothes=Tile(StationLayout.Id(6,6,StationLayout.Floors-1),0);
        for(int i=-1;i<=1;i+=2)
            Block("Roof clothesline post",clothes+new Vector3(1.1f*i,1.02f,0),new Vector3(.095f,2.04f,.095f),metal,roof);
        Block("Roof clothesline",clothes+Vector3.up*1.94f,new Vector3(2.27f,.022f,.022f),metal,roof);
        Block("Forgotten laundry sheet",clothes+new Vector3(.22f,1.47f,.012f),new Vector3(1.05f,.92f,.037f),pavement,roof);
    }

    void BuildSkyline() {
        var casing=PreviewMaterial("Distant neighboring buildings",new Color32(51,69,82,255),.12f);
        var window=PreviewMaterial("Distant apartment windows",new Color32(191,159,99,255),.57f);
        var rng=new System.Random(79041);
        for(int side=0;side<4;side++) for(int i=0;i<6;i++) {
            bool horizontal=side<2;
            float along=i*10.4f+rng.Next(-3,4);
            float radial=(side%2==0?-1:1)*rng.Next(25,34);
            var pos=new Vector3(21+(horizontal?along-25:radial),0,-14+(horizontal?radial:along-25));
            float height=rng.Next(11,24);
            Block("Neighbor tower",pos+Vector3.up*(height*.5f),new Vector3(7.3f,height,7.3f),casing,root.transform);
            for(int row=0;row<3;row++) for(int col=0;col<3;col++) {
                if(rng.Next(3)==0) continue;
                float width=(col-1)*1.74f,y=height-1.65f-2.35f*row;
                var at=horizontal?new Vector3(width,y,-Mathf.Sign(radial)*3.68f):new Vector3(-Mathf.Sign(radial)*3.68f,y,width);
                Block("Neighbor window",pos+at,horizontal?new Vector3(.59f,.67f,.047f):new Vector3(.047f,.67f,.59f),window,root.transform);
            }
        }
    }

    void SetNightSky() {
        var sky=Resources.Load<Shader>("ResidentialNightSky");
        if(!sky || !sky.isSupported) return;
        var material=new Material(sky){name="Clouded residential night"};
        previewMaterials.Add(material);
        foreach(var camera in new[]{eye,cctv}) {
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.gameObject.AddComponent<Skybox>().material=material;
        }
    }
}
}
