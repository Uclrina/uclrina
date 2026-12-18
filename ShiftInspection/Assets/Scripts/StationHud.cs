using System;
using UnityEngine;

namespace ShiftInspection {
internal enum StationFeedback { None, Blocked, Waiting, Confirmed }

internal sealed class StationHud : IDisposable {
    static readonly Color Ink=new Color32(11,20,22,241);
    static readonly Color Frame=new Color32(98,131,120,175);
    static readonly Color Inactive=new Color32(48,67,65,214);
    static readonly Color StaminaColor=new Color32(219,190,126,255);
    static readonly Color SanColor=new Color32(124,199,189,255);
    static readonly Color DangerColor=new Color32(232,122,100,255);
    static readonly Color Text=new Color32(220,237,226,255);
    readonly Texture2D lamp=Resources.Load<Texture2D>("StationHud/Flashlight");
    readonly Texture2D radio=Resources.Load<Texture2D>("StationHud/Radio");
    Texture2D plate,edge,seam,segment,shard;
    Texture2D eye,person,recordBox,camera,upload,warning,clock,check,up,down;
    Texture2D[] landmarks;

    byte[] masks;
    int cursor;
#if UNITY_EDITOR
    System.Collections.Generic.List<byte> output;
    [UnityEditor.MenuItem("Last Shift/Bake HUD masks")]
    public static void BakeMasks() {
        using var hud=new StationHud();
        hud.output=new System.Collections.Generic.List<byte>();
        hud.CreateShapes();
        System.IO.File.WriteAllBytes("Assets/Resources/StationHud/Shapes.bytes",hud.output.ToArray());
        UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/StationHud/Shapes.bytes");
        Debug.Log("Baked HUD masks "+hud.output.Count);
    }
#endif
    internal void Prepare() {
        if(plate) return;
        masks=Resources.Load<TextAsset>("StationHud/Shapes")?.bytes;
        CreateShapes();
        masks=null;
    }
    void CreateShapes() {
        var fractured=new Vector2[] {
            new(8,0),new(245,0),new(257,7),new(295,7),new(318,20),new(311,34),
            new(316,47),new(305,59),new(309,73),new(298,91),new(275,94),new(260,89),
            new(243,98),new(12,98),new(0,86),new(0,15)
        };
        (plate,edge)=Plate(320,100,fractured);
        var bar=new Vector2[] {new(4,0),new(20,0),new(16,12),new(0,12)};
        segment=Raster(20,12,(x,y)=>PolygonAlpha(new Vector2(x,y),bar,false));
        shard=Raster(25,10,(x,y)=>Mathf.Clamp01(1f-y/10f-x/25f));
        seam=Raster(290,7,(x,y)=>{
            float height=x<224f?3.5f:x<246f?Mathf.Lerp(3.5f,1f,(x-224f)/22f):Mathf.Lerp(1f,5.5f,(x-246f)/44f);
            return Mathf.Clamp01(1.2f-Mathf.Abs(y-height));
        });

        landmarks=new[] {
            Outline(new Vector2[] {new(18,4),new(8,18),new(15,18),new(14,28),new(24,14),new(17,14),new(18,4)}),
            Outline(new Vector2[] {new(16,5),new(9,15),new(8,20),new(10,25),new(16,28),new(22,25),new(24,20),new(23,15),new(16,5)}),
            Outline(new Vector2[] {new(4,18),new(10,18),new(13,9),new(17,24),new(21,12),new(24,18),new(28,18)})
        };
        eye=Outline(
            new Vector2[] {new(4,16),new(9,11),new(16,8),new(23,11),new(28,16),new(23,21),new(16,24),new(9,21),new(4,16)},
            new Vector2[] {new(16,12),new(20,16),new(16,20),new(12,16),new(16,12)});
        person=Outline(
            new Vector2[] {new(16,4),new(21,7),new(21,12),new(16,15),new(11,12),new(11,7),new(16,4)},
            new Vector2[] {new(7,27),new(7,22),new(12,18),new(20,18),new(25,22),new(25,27)});
        recordBox=Outline(
            new Vector2[] {new(5,9),new(27,9),new(27,24),new(5,24),new(5,9)},
            new Vector2[] {new(10,15),new(22,15),new(22,19),new(10,19),new(10,15)});
        camera=Outline(
            new Vector2[] {new(4,9),new(21,9),new(21,23),new(4,23),new(4,9)},
            new Vector2[] {new(21,14),new(28,10),new(28,22),new(21,18)});
        upload=Outline(
            new Vector2[] {new(16,5),new(16,21)}, new Vector2[] {new(10,11),new(16,5),new(22,11)},
            new Vector2[] {new(6,20),new(6,26),new(26,26),new(26,20)});
        warning=Outline(
            new Vector2[] {new(16,5),new(28,26),new(4,26),new(16,5)},
            new Vector2[] {new(16,12),new(16,18)},new Vector2[] {new(16,22),new(16,23)});
        clock=Outline(
            new Vector2[] {new(16,5),new(24,8),new(27,16),new(24,24),new(16,27),new(8,24),new(5,16),new(8,8),new(16,5)},
            new Vector2[] {new(16,10),new(16,16),new(21,19)});
        check=Outline(new Vector2[] {new(6,17),new(13,23),new(26,9)});
        up=Outline(new Vector2[] {new(6,21),new(16,11),new(26,21)});
        down=Outline(new Vector2[] {new(6,11),new(16,21),new(26,11)});
    }

    void DrawStatusPlate(Rect area) {
        Draw(area,plate,Ink);
        Draw(area,edge,new Color32(98,131,120,102));
    }

    internal void DrawObjectives(Rect viewport,bool[] recovered,bool submitted,StationPlayer[] team,string localId,int absent=0) {
        Prepare();
        float x=viewport.xMin+24f,y=viewport.yMin+24f;
        DrawStatusPlate(new Rect(x,y,154,65));
        for(int i=0;i<recovered.Length;i++) {
            Color tint=recovered[i]?Station3D.LandmarkColors[i]:Frame;
            Draw(new Rect(x+13+i*31,y+6,25,25),recordBox,tint);
        }
        if(submitted) Draw(new Rect(x+112,y+6,25,25),check,SanColor);
        Draw(new Rect(x+14,y+35,21,21),person,Text);
        for(int i=0;i<team.Length;i++) {
            var member=team[i];
            float left=x+42+(member.badge>0?member.badge-1:i)*12;
            Draw(new Rect(left,y+43,9,7),segment,StationCrew.Ink(member));
            if(member.id==localId) Draw(new Rect(left,y+52,9,2),segment,Text);
            if(member.condition?.lost==true) DistressMarker(new Rect(left-1,y+41,11,11));
        }
        for(int b=1;b<=8;b++)if((absent&(1<<b))!=0)
            SplitBand(x+42+(b-1)*12,y+43,9,7,b);
    }

    void SplitBand(float x,float y,float width,float height,int badge) {
        var color=StationCrew.Ink(badge);
        color.a=.66f+.24f*Mathf.Sin(Time.unscaledTime*5);
        Draw(new Rect(x,y,width/3,height),segment,color);
        Draw(new Rect(x+width*2/3,y,width/3,height),segment,color);
    }

    internal void DrawMissing(Rect viewport,int absent) {
        float left=viewport.center.x-96,y=viewport.yMin+24;
        for(int b=1;b<=8;b++)if((absent&(1<<b))!=0) {
            float x=left+(b-1)*24;
            DrawStatusPlate(new Rect(x,y,24,27));
            SplitBand(x+4,y+5,16,16,b);
        }
    }

    internal void DrawVoices(Rect viewport,StationSession session,StationSpeech speech) {
        Prepare();
        double now=Time.realtimeSinceStartupAsDouble;
        float x=viewport.xMin+24,y=viewport.yMin+146;
        foreach(var p in session.Roster) {
            bool self=p.id==session.LocalId;
            bool blocked=self && (speech.NoAudience || (speech.Failed && session.VoiceMode==2));
            if(self?!blocked && !speech.Transmitting:!session.Speaking(p.badge,now)) continue;
            Color color=blocked?DangerColor:StationCrew.Ink(p);
            DrawStatusPlate(new Rect(x,y,87,38));
            Draw(new Rect(x+7,y+5,26,26),blocked?warning:person,color);
            for(int i=0;i<5;i++) {
                float h=blocked?3:6+(1-Mathf.Abs(i-2)*.32f)*(11+6*Mathf.Sin(Time.unscaledTime*17+i*2));
                Draw(new Rect(x+37+8*i,y+18-h*.5f,5,h),segment,color);
            }
            if(self) Draw(new Rect(x+10,y+31,20,2),segment,Text);
            y+=41;
        }
    }

    void Tally(float x,float y,int stage) {
        if(stage==4) {
            Draw(new Rect(x,y,13,26),segment,DangerColor);
            return;
        }
        for(int k=0;k<3;k++)
            Draw(new Rect(x,y+18-k*9,13,7),segment,k<stage?StaminaColor:Frame);
    }

    internal void DrawWatchSignal(Rect viewport,Station3D station,int tile,bool servicing) {
        int floor=StationLayout.Floor(tile);
        if(!station.Watching(floor) || !station.InReach(tile)) return;
        Prepare();
        float x=viewport.xMin+24,y=viewport.yMax-(servicing?72:176);
        bool timed=NightWatch.Timed(floor);
        int stage=station.Countdown(floor);
        DrawStatusPlate(new Rect(x,y,timed?82:56,46));
        Draw(new Rect(x+11,y+6,34,34),camera,station.FloorAlert(floor)?DangerColor:stage>0 && stage<4?StaminaColor:SanColor);
        if(timed) Tally(x+54,y+10,stage);
    }

    static readonly Color CallLight=new Color32(114,226,255,255);
    static readonly Color MoveLight=new Color32(131,245,170,255);
    internal static readonly Color RetreatLight=new Color32(202,162,255,255);
    void CueGlyph(Rect rect,int cue,bool lit) {
        float x=rect.center.x,y=rect.center.y;
        if(cue==NightWatch.Retreat) {
            Draw(new Rect(x-17,y-23,34,34),down,lit?RetreatLight:Frame);
            Draw(new Rect(x-17,y-12,34,34),down,lit?RetreatLight:Frame);
        } else if(cue==NightWatch.Wait) {
            for(int k=-1;k<=1;k+=2)
                Draw(new Rect(x-4+k*7,y-12,8,24),segment,lit?DangerColor:Frame);
        } else {
            Draw(new Rect(x-17,y-21,34,34),up,lit?MoveLight:Frame);
            Draw(new Rect(x-17,y-11,34,34),up,lit?MoveLight:Frame);
        }
    }

    internal void DrawFieldCue(Rect viewport,StationPlayer field,Station3D station,bool busy) {
        if(field==null || field.signal==0) return;
        Prepare();
        // Keep the desk's advice distinct from automatic danger on the left.
        bool calling=field.signal==NightWatch.Call;
        float x=viewport.center.x-58,y=busy?viewport.yMax-75:viewport.yMin+27;
        DrawStatusPlate(new Rect(x,y,116,54));
        bool watching=station.Watching(StationLayout.Floor(field.tile));
        Draw(new Rect(x+12,y+8,39,38),camera,watching?CallLight:Frame);
        if(calling) {
            Draw(new Rect(x+67,y+4,42,42),lamp,CallLight);
            for(int n=0;n<3;n++) Draw(new Rect(x+49+6*n,y+23,4,5),segment,
                watching || n==(int)(Time.unscaledTime*6)%3?CallLight:Frame);
        } else CueGlyph(new Rect(x+61,y+6,44,40),field.Cue,true);
    }

    internal void DrawSecurity(Rect viewport,int channel,StationWatch state,Station3D station,int optics,bool linked,Action<int> tune,Action<int> lens,Action<int> cue,bool retreat=false) {
        Prepare();
        float x=viewport.xMax-177f,y=viewport.yMin+24f;
        DrawStatusPlate(new Rect(x,y,153,41));
        Draw(new Rect(x+12,y+7,27,27),camera,Text);
        for(int i=0;i<landmarks.Length;i++) {
            Color tint=i==channel?Station3D.LandmarkColors[i]:Frame;
            var area=new Rect(x+51+i*27,y+8,25,25);
            Draw(area,landmarks[i],tint);
            if(GUI.Button(area,GUIContent.none,GUIStyle.none)) tune(i);
        }
        if(state==null) return;
        float left=viewport.xMax-72;
        int suggested=linked?-1:station.SuggestedChannel(channel);
        for(int i=0;i<7;i++) {
            var button=new Rect(left,y+70+(6-i)*43,38,38);
            DrawStatusPlate(button);
            int stage=station.Countdown(i);
            Draw(button,camera,state.Danger(i)?DangerColor:station.CrewNear(i) && stage>0?StaminaColor:
                station.Watching(i)?SanColor:Frame);
            int calls=station.Calls(i);
            int falling=station.Falling(i),critical=station.Critical(i);
            if(station.CrewNear(i) || calls!=0) {
                var dot=new Rect(left-83,button.y+2,74,34);
                DrawStatusPlate(dot);
                if(calls!=0) Draw(new Rect(dot.x+2,dot.y+1,29,30),lamp,CallLight);
                else Draw(new Rect(dot.x+4,dot.y+4,24,26),falling!=0?eye:person,falling!=0?DangerColor:Text);
                int bands=station.NearbyBands(i);
                for(int badge=1;badge<=8;badge++) {
                    int slot=badge-1;
                    var cell=new Rect(dot.x+30+(slot%4)*10,dot.y+8+slot/4*10,8,8);
                    bool requesting=(calls&(1<<badge))!=0;
                    Draw(cell,segment,requesting || (bands&(1<<badge))!=0?StationCrew.Ink(badge):Inactive);
                    if(requesting) Draw(new Rect(cell.x,cell.y-2,8,2),segment,CallLight);
                    if((falling&(1<<badge))!=0) {
                        bool fast=(critical&(1<<badge))!=0;
                        float height=fast?4:2;
                        Draw(new Rect(cell.x,cell.y+7,8,height),segment,DangerColor);
                    }
                }
                if(falling!=0) {
                    float pulse=Mathf.Repeat(Time.unscaledTime*(critical==0?1.2f:2.15f),1);
                    var vitals=new Rect(dot.x-69,dot.y,52,34);
                    DrawStatusPlate(vitals);
                    for(int k=0;k<10;k++) {
                        float phase=Mathf.Repeat(pulse-k*.069f,1);
                        float h=2+Mathf.Max(0,1-Mathf.Abs(phase-.22f)*7)*(critical!=0?22:13);
                        Draw(new Rect(vitals.x+6+k*4,vitals.y+17-h*.5f,3,h),segment,DangerColor);
                    }
                    if(GUI.Button(vitals,GUIContent.none,GUIStyle.none))tune(i+3);
                }
                if(suggested==3+i && channel!=suggested) {
                    Draw(new Rect(dot.x-6,dot.y+4,3,26),segment,StaminaColor);
                    Draw(new Rect(dot.x-11,dot.y+8,3,18),segment,StaminaColor);
                }
                if(GUI.Button(dot,GUIContent.none,GUIStyle.none)) tune(i+3);
            }
            if(NightWatch.Timed(i)) {
                DrawStatusPlate(new Rect(left+40,button.y,24,38));
                Tally(left+45,button.y+6,stage);
            }
            if(channel==3+i) Draw(new Rect(left-6,button.y+4,3,30),segment,StaminaColor);
            if(GUI.Button(button,GUIContent.none,GUIStyle.none)) tune(i+3);
        }
        if(channel<3) return;
        float cx=viewport.center.x,cy=viewport.yMax-67;
        int seen=station.ActiveCue(channel-3);
        for(int k=0;k<(retreat?3:2);k++) {
            int order=k==0?NightWatch.Wait:k==1?NightWatch.Proceed:NightWatch.Retreat;
            var button=new Rect(cx+(k==0?-188:k==1?128:-255),cy-9,60,58);
            DrawStatusPlate(button);
            CueGlyph(button,order,true);
            if(seen==order) Draw(new Rect(button.x+9,button.yMax-9,41,4),segment,CallLight);
            if(GUI.Button(button,GUIContent.none,GUIStyle.none))cue(order);
        }
        DrawStatusPlate(new Rect(cx-118,cy-9,236,58));
        for(int action=1;action<=4;action++) {
            var area=new Rect(cx-110+(action-1)*56,cy,42,39);
            var color=optics==action?StaminaColor:Frame;
            Draw(area,action==1?landmarks[0]:action==2?eye:action==3?recordBox:landmarks[2],color);
            if(GUI.Button(area,GUIContent.none,GUIStyle.none)) lens(action);
        }
    }

    internal void Mark(Rect area,bool focus) {
        Prepare();
        Draw(area,warning,focus?StaminaColor:Frame);
    }

    internal void DrawMapMarker(Rect cell,int landmark,Color tint) {
        Prepare();
        Draw(cell,landmark>=0?landmarks[landmark]:camera,tint);
    }

    internal void DrawStairMarker(Rect area,bool ascending,Color tint) {
        Prepare();
        Draw(area,ascending?up:down,tint);
    }

    internal void DrawMapFloors(Rect area,int shownFloor,int playerFloor,StationPlayer[] roster) {
        Prepare();
        float step=area.height/StationLayout.Floors;
        for(int floor=0;floor<StationLayout.Floors;floor++) {
            float y=area.y+(StationLayout.Floors-1-floor)*step;
            Draw(new Rect(area.x,y,area.width,9),segment,floor==shownFloor?SanColor:Frame);
            int slot=0;
            foreach(var p in roster) {
                if(StationLayout.Floor(p.tile)!=floor) continue;
                if(p.condition?.lost==true) Draw(new Rect(area.x-6,y,5,9),segment,DangerColor);
                Draw(new Rect(area.x+slot%4*4.4f,y+10+slot/4*4,3.5f,3.5f),segment,StationCrew.Ink(p));
                slot++;
            }
            if(floor==playerFloor) Draw(new Rect(area.x+6,y+2,5,5),segment,Text);
        }
    }

    internal void DistressMarker(Rect target) {
        Prepare();
        Draw(target,segment,Ink);
        Draw(new Rect(target.center.x-2,target.y+2,4,target.height-4),segment,DangerColor);
        Draw(new Rect(target.x+2,target.center.y-2,target.width-4,4),segment,DangerColor);
    }

    internal void DrawDistress(Rect viewport,StationPlayer[] roster,string localId,StationLayout layout) {
        Prepare();
        int floors=0;
        bool lost=false;
        foreach(var p in roster) {
            if(p.condition?.lost!=true) continue;
            floors|=1<<StationLayout.Floor(p.tile);
            if(p.id==localId) lost=true;
        }
        if(floors==0) return;
        int contact=StationCrew.LocalAid(roster,localId,layout);
        float y=viewport.yMin+28,x=viewport.center.x-98;
        Color tint=Color.Lerp(DangerColor,Text,.24f+.23f*Mathf.Sin(Time.unscaledTime*4));
        if(lost) {
            float alpha=.17f+.04f*Mathf.Sin(Time.unscaledTime*2);
            ArtWalkthrough.Fill(viewport,new Color(.06f,.018f,.02f,alpha));
        }
        DrawStatusPlate(new Rect(x,y,196,52));
        Draw(new Rect(x+13,y+8,29,29),lost?eye:person,tint);
        DistressMarker(new Rect(x+35,y+19,17,17));
        for(int i=0;i<StationLayout.Floors;i++)
            Draw(new Rect(x+62+i*17,y+12,14,19),segment,(floors&(1<<i))!=0?tint:Inactive);
        for(int i=0;i<3;i++) {
            float sx=x+15+i*56;
            Draw(new Rect(sx,y+39,52,5),segment,Inactive);
            float amount=Mathf.Clamp01(contact*.03f-i);
            if(amount>0)Draw(new Rect(sx,y+39,52*amount,5),segment,new Color32(255,184,69,255));
        }
    }

    internal void DrawCondition(StationCondition condition,Rect viewport) {
        if(condition==null) return;
        Prepare();
        float x=viewport.xMin+24,y=viewport.yMax-122;
        var area=new Rect(x,y,320,100);
        Draw(area,plate,Ink);
        Draw(area,edge,Frame);
        Draw(new Rect(x+9,y+11,26,2),segment,StaminaColor);
        Draw(new Rect(x+10,y+48,278,7),seam,new Color32(113,145,132,125));
        Draw(new Rect(x+251,y+98,25,9),shard,new Color32(112,141,128,134));
        Draw(new Rect(x+283,y+95,14,6),shard,new Color32(94,128,118,106));
        Meter(x,y+17,landmarks[0],condition.stamina,condition.exhausted?DangerColor:StaminaColor);
        Meter(x,y+57,eye,condition.san,condition.straining || condition.san<35?DangerColor:SanColor);
        // One second per contact. These lamps belong to the revived player alone.
        if(condition.grace>0) for(int i=0;i<5;i++) {
            float left=Mathf.Clamp01(condition.grace*.2f-i);
            Draw(new Rect(x+61+i*46,y+83,42,5),segment,Inactive);
            if(left>0) Draw(new Rect(x+61+i*46,y+83,42*left,5),segment,
                condition.grace>5?new Color32(95,246,186,255):new Color32(255,188,92,255));
        }
    }

    void Meter(float x,float y,Texture2D icon,int number,Color tint) {
        Draw(new Rect(x+18,y+1,28,28),icon,tint);
        const int segments=10;
        float filled=number*segments/100f;
        for(int i=0;i<segments;i++) {
            var cell=new Rect(x+61+i*23f,y+8,22,12);
            Draw(cell,segment,Inactive);
            float width=Mathf.Clamp01(filled-i);
            if(width<=0f) continue;
            Color previous=GUI.color;
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(new Rect(cell.x,cell.y,cell.width*width,cell.height),
                segment,new Rect(0,0,width,1));
            GUI.color=previous;
        }
    }

    internal void DrawEquipment((bool lampHeld,bool lampLit,bool radioHeld,bool radioPressed) equipment,Rect viewport) {
        const float iconSize=76f;
        float x=viewport.xMax-102f,y=viewport.yMax-100f;
        if(equipment.radioHeld) {
            Gear(new Rect(x,y,iconSize,iconSize),radio,equipment.radioPressed);
            y-=70f;
        }
        if(equipment.lampHeld) Gear(new Rect(x,y,iconSize,iconSize),lamp,equipment.lampLit);
    }

    static void Gear(Rect area,Texture icon,bool active) {
        if(icon) Draw(area,icon,active?new Color(.86f,.96f,.93f,.64f):new Color(.77f,.85f,.83f,.40f));
    }

    internal void DrawReturn(Rect viewport,StationPlayer[] team,string escort,Action<StationPlayer> select,int absent=0) {
        Prepare();
        int slots=team.Length;
        foreach(var member in team)slots=Mathf.Max(slots,member.badge);
        for(int b=1;b<=8;b++)if((absent&(1<<b))!=0)slots=Mathf.Max(slots,b);
        float origin=viewport.center.x-slots*21,y=viewport.yMin+23;
        DrawStatusPlate(new Rect(origin-7,y,slots*42+14,55));
        for(int b=1;b<=8;b++)if((absent&(1<<b))!=0)
            SplitBand(origin+42*(b-1)+9,y+13,24,27,b);
        for(int i=0;i<team.Length;i++) {
            var p=team[i];
            float x=origin+42*(p.badge>0?p.badge-1:i);
            var button=new Rect(x,y+1,42,53);
            var cell=new Rect(x+5,y+4,32,32);
            bool home=StationCrew.Home(p);
            if(p.condition?.lost==true) DistressMarker(cell);
            else Draw(cell,home?check:person,home?SanColor:StationCrew.Ink(p));
            Draw(new Rect(x+9,y+38,24,5),segment,StationCrew.Ink(p));
            if(p.id==escort) Draw(new Rect(x+4,y+47,34,3),segment,Text);
            if(!home && GUI.Button(button,GUIContent.none,GUIStyle.none))select(p);
        }
    }

    internal void DrawInteraction(Rect viewport,bool atConsole,bool canUpload,int repair,StationFeedback feedback,bool together=true,float progress=0) {
        bool hasFeedback=feedback!=StationFeedback.None;
        int count=(atConsole?1:0)+(canUpload?1:0)+(repair>=0?1:0)+(hasFeedback?1:0);
        if(count==0) return;
        Prepare();
        const float step=41;
        var area=new Rect(viewport.center.x-((count-1)*step+32f)*.5f,viewport.yMax-61f,32,32);
        if(atConsole) {
            Draw(area,camera,Text);
            area.x+=step;
        }
        if(canUpload) {
            Draw(area,upload,together?SanColor:StaminaColor);
            if(!together || progress>0) {
                float cx=viewport.center.x;
                DrawStatusPlate(new Rect(cx-101,area.y-60,202,49));
                Draw(new Rect(cx-95,area.y-52,32,32),warning,DangerColor);
                Draw(new Rect(cx-63,area.y-52,32,32),person,StaminaColor);
                Draw(new Rect(cx-22,area.y-38,108,6),segment,Frame);
                if(progress>0) Draw(new Rect(cx-22,area.y-38,108*progress,6),segment,DangerColor);
            }
            area.x+=step;
        }
        if(repair>=0) {
            Draw(area,landmarks[repair],Station3D.LandmarkColors[repair]);
            area.x+=step;
        }
        if(hasFeedback) {
            Texture2D icon=feedback==StationFeedback.Blocked?warning:feedback==StationFeedback.Waiting?clock:check;
            Color tint=feedback==StationFeedback.Blocked?DangerColor:feedback==StationFeedback.Waiting?StaminaColor:SanColor;
            Draw(area,icon,tint);
        }
    }

    static void Draw(Rect area,Texture texture,Color color) {
        Color previous=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(area,texture,ScaleMode.StretchToFill,true);
        GUI.color=previous;
    }

    (Texture2D fill,Texture2D outline) Plate(int width,int height,Vector2[] points) => (
        Raster(width,height,(x,y)=>PolygonAlpha(new Vector2(x,y),points,false)),
        Raster(width,height,(x,y)=>PolygonAlpha(new Vector2(x,y),points,true))
    );

    Texture2D Outline(params Vector2[][] paths) => Raster(32,32,(x,y)=>{
        var point=new Vector2(x,y);
        float distanceSq=float.PositiveInfinity;
        foreach(var path in paths)
            for(int i=1;i<path.Length;i++)
                distanceSq=Mathf.Min(distanceSq,DistanceToSegmentSquared(point,path[i-1],path[i]));
        return Mathf.Clamp01(1.65f-Mathf.Sqrt(distanceSq));
    });

    Texture2D Raster(int width,int height,Func<float,float,float> alpha) {
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) {
            wrapMode=TextureWrapMode.Clamp,
            filterMode=FilterMode.Bilinear,
            hideFlags=HideFlags.DontSave
        };
        var data=new Color32[width*height];
        if(masks!=null && cursor+data.Length<=masks.Length) {
            for(int i=0;i<data.Length;i++) data[i]=new Color32(255,255,255,masks[cursor++]);
        } else {
            for(int y=0;y<height;y++) for(int x=0;x<width;x++) {
                byte opacity=(byte)Mathf.RoundToInt(alpha(x+.5f,y+.5f)*255);
                data[(height-1-y)*width+x]=new Color32(255,255,255,opacity);
            }
#if UNITY_EDITOR
            if(output!=null) foreach(var pixel in data) output.Add(pixel.a);
#endif
        }
        texture.SetPixels32(data);
        texture.Apply(false,true);
        return texture;
    }

    static float PolygonAlpha(Vector2 point,Vector2[] points,bool edgeOnly) {
        bool inside=false;
        float distanceSq=float.PositiveInfinity;
        for(int i=0,j=points.Length-1;i<points.Length;j=i++) {
            Vector2 a=points[j],b=points[i];
            if((a.y>point.y)!=(b.y>point.y) && point.x<a.x+(b.x-a.x)*(point.y-a.y)/(b.y-a.y)) inside=!inside;
            distanceSq=Mathf.Min(distanceSq,DistanceToSegmentSquared(point,a,b));
        }
        float distance=Mathf.Sqrt(distanceSq);
        return edgeOnly?Mathf.Clamp01(1.25f-distance):Mathf.Clamp01(.5f+(inside?distance:-distance));
    }

    static float DistanceToSegmentSquared(Vector2 point,Vector2 a,Vector2 b) {
        Vector2 line=b-a;
        Vector2 nearest=a+line*Mathf.Clamp01(Vector2.Dot(point-a,line)/line.sqrMagnitude);
        return (point-nearest).sqrMagnitude;
    }

    static void Release(Texture2D part) {
        if(!part)return;
        if(Application.isPlaying) UnityEngine.Object.Destroy(part);
        else UnityEngine.Object.DestroyImmediate(part);
    }
    public void Dispose() {
        foreach(var texture in new[]{plate,edge,seam,segment,shard,eye,person,recordBox,camera,upload,warning,clock,check,up,down})
            Release(texture);
        if(landmarks!=null)
            foreach(var texture in landmarks) Release(texture);
    }
}
}
