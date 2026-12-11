using UnityEngine;

namespace ShiftInspection {
public sealed class NightShift : MonoBehaviour {
    readonly ShiftRules game = new ShiftRules();
    static readonly Color Ink = new Color32(12,19,22,255), Panel = new Color32(18,30,34,255),
        Floor = new Color32(35,54,56,255), Wall = new Color32(21,37,41,255),
        Teal = new Color32(111,233,195,255), Warm = new Color32(255,203,123,255),
        Red = new Color32(237,104,104,255), Pale = new Color32(226,237,228,255),
        Muted = new Color32(151,177,179,255);
    bool playing, sound;
    string feed = "";
    GUIStyle body, tiny, title, heading, button, center;
    AudioSource speaker;
    Font ui;
    Station3D station;
    bool tactical=true;
    AudioClip tick, alert;
    void Awake() {
        Application.targetFrameRate=45;
        ui=Resources.Load<Font>("ShiftConsole");
        station=new Station3D();
        speaker=gameObject.AddComponent<AudioSource>(); speaker.playOnAwake=false;
        tick=Tone("relay",0.13f,340f); alert=Tone("signal",0.45f,83f);
    }
    void LateUpdate() { if(station!=null) station.Tick(game); }
    void OnDestroy() { if(station!=null) station.Dispose(); if(tick) Destroy(tick); if(alert) Destroy(alert); }
    static AudioClip Tone(string n,float length,float hz) {
        const int rate=22050; int frames=(int)(length*rate);
        var c=AudioClip.Create(n,frames,1,rate,false); var data=new float[frames];
        for(int i=0;i<frames;i++) {
            float t=i/(float)rate, env=(1-t/length)*Mathf.Min(1,t*70);
            data[i]=env*(Mathf.Sin(6.283185f*t*hz)+0.23f*Mathf.Sin(6.283185f*t*hz*1.53f))*0.17f;
        }
        c.SetData(data,0); return c;
    }
    void HandleKeys() {
        var ev=Event.current;
        if(!playing || game.Outcome!=ShiftRules.Ending.Running || ev.type!=EventType.KeyDown) return;
        switch(ev.keyCode) {
            case KeyCode.W: case KeyCode.UpArrow: Relative(1,0); break;
            case KeyCode.S: case KeyCode.DownArrow: Relative(-1,0); break;
            case KeyCode.A: Relative(0,-1); break;
            case KeyCode.Q: case KeyCode.LeftArrow: station.Turn(-90); break;
            case KeyCode.D: Relative(0,1); break;
            case KeyCode.R: case KeyCode.RightArrow: station.Turn(90); break;
            case KeyCode.Tab: tactical=!tactical; break;
            case KeyCode.E: Act(); break;
            case KeyCode.Space: Report(game.Wait()); break;
            case KeyCode.Alpha1: game.Tune(0); break;
            case KeyCode.Alpha2: game.Tune(1); break;
            case KeyCode.Alpha3: game.Tune(2); break;
            case KeyCode.F: Report(game.Pulse()); break;
            default: return;
        }
        ev.Use();
    }
    void Relative(int forward,int right) { var d=station.Direction(forward,right); Move(d.x,d.y); }
    void Move(int x,int y) { Report(game.Move(x,y)); }
    void Act() { Report(game.Interact()); }
    void Report(string message) {
        if(!string.IsNullOrEmpty(message)) feed=message;
        else if(game.Remaining<=7) feed="备用电量不足。不要浪费下一步。";
        else if(game.Turn%7==0) feed="广播断了一拍。监控员，请确认走廊。";
        else if(game.Turn%7==4) feed="对讲机底噪里，好像还有一台对讲机。";
        if(sound) speaker.PlayOneShot(game.Outcome==ShiftRules.Ending.Running ? tick : alert,0.55f);
    }
    void StartShift() {
        game.Reset(); station.Reset(); tactical=true; playing=true;
        feed="值班室呼叫：先找任意一个记录盒。不要跟着你听见的第二串脚步。";
    }
    GUIStyle Style(int size,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft) {
        var s=new GUIStyle(GUI.skin.label){font=ui,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,
            alignment=anchor,wordWrap=true,richText=false};
        s.normal.textColor=Pale; return s;
    }
    void InitStyles() {
        if(title!=null) return;
        body=Style(19); tiny=Style(15); heading=Style(26,true); title=Style(66,true);
        center=Style(15,true,TextAnchor.MiddleCenter);
        button=new GUIStyle(GUI.skin.button){font=ui,fontSize=16,fontStyle=FontStyle.Bold,
            alignment=TextAnchor.MiddleCenter,wordWrap=true};
    }
    void RectFill(float x,float y,float w,float h,Color c) {
        var old=GUI.color; GUI.color=c; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=old;
    }
    void Label(float x,float y,float w,float h,string s,GUIStyle st,Color c) {
        st.normal.textColor=c; GUI.Label(new Rect(x,y,w,h),s,st);
    }
    bool Btn(float x,float y,float w,float h,string s) => GUI.Button(new Rect(x,y,w,h),s,button);
    void OnGUI() {
        InitStyles();
        HandleKeys();
        RectFill(0,0,Screen.width,Screen.height,Ink);
        float scale=Mathf.Min(Screen.width/1000f,Screen.height/680f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1000*scale)*0.5f,(Screen.height-680*scale)*0.5f,0),
            Quaternion.identity,new Vector3(scale,scale,1));
        Label(30,14,700,23,"夜间值班档案   /   02:17   /   B2 REPEATER",tiny,Teal);
        if(Btn(850,15,120,30,sound?"声音：开":"声音：关")) sound=!sound;
        RectFill(30,54,940,1,Floor);
        if(!playing) Intro(); else Board();
        GUI.matrix=old;
    }
    void Intro() {
        Label(32,80,860,100,"末班巡检",title,Pale);
        Label(35,181,920,50,"地下站早已清空，监控却比你多拍到一个人。",heading,Warm);
        RectFill(32,254,448,182,Panel); RectFill(520,254,448,182,Panel);
        Label(50,271,405,47,"01   巡检员",heading,Pale);
        Label(50,322,405,91,"用手电看走廊。WASD 移动，Q/R 转身，E 回收或撤离，空格等待。",body,Muted);
        Label(538,271,405,47,"02   监控员",heading,Teal);
        Label(538,322,405,91,"看监控和地图。1 / 2 / 3 切换摄像头与频道，F 预置干扰（两次）。",body,Muted);
        Label(34,453,925,73,"按任意顺序取回 A、B、C 三个记录盒，再回到出口按 E。移动、等待和成功回收才消耗电量；调频道不耗电。路线不计现实时间。",body,Pale);
        if(Btn(34,544,272,56,"开始巡检   /   START")) StartShift();
        Label(35,618,920,35,"两人共用一台电脑，建议各看一侧。一个人也能操作。无血腥画面。",tiny,Muted);
    }
    void Board() {
        Label(30,60,460,45,"巡检员 / 手电范围",heading,Pale);
        Label(520,60,450,45,"监控员 / B2 实时画面",heading,Teal);
        RectFill(30,110,450,306,Panel); RectFill(520,110,450,306,Panel);
        GUI.DrawTexture(new Rect(30,110,450,302),station.EyeVideo,ScaleMode.ScaleAndCrop,false);
        if(tactical) {
            DrawMap(520,110,true);
            GUI.DrawTexture(new Rect(843,59,127,46),station.SecurityVideo,ScaleMode.ScaleToFit,false);
        } else GUI.DrawTexture(new Rect(520,110,450,302),station.SecurityVideo,ScaleMode.ScaleToFit,false);
        RectFill(251,257,9,1,Muted); RectFill(255,253,1,9,Muted);
        Label(40,111,150,31,"朝向 "+station.Facing,tiny,Teal);
        Label(32,421,450,35,"WASD 移动　Q/R 转身　E 互动　空格 等待",tiny,Muted);
        Label(521,419,323,37,tactical?"红：影子　黄：下一格":"摄像头 "+(char)('A'+game.Selected)+"　/　实时画面",tiny,Muted);
        if(Btn(848,425,122,26,tactical?"放大监控":"显示地图")) tactical=!tactical;
        bool active=game.Outcome==ShiftRules.Ending.Running;
        GUI.enabled=active;
        if(Btn(30,463,45,34,"↑")) Relative(1,0);
        if(Btn(79,463,45,34,"↓")) Relative(-1,0);
        if(Btn(128,463,53,34,"左转")) station.Turn(-90);
        if(Btn(185,463,53,34,"右转")) station.Turn(90);
        if(Btn(244,463,110,34,"互动 E")) Act();
        if(Btn(360,463,120,34,"等待 空格")) Report(game.Wait());
        for(int r=0;r<3;r++) if(Btn(520+r*80,463,75,34,(game.Selected==r?"● ":"")+(char)('A'+r))) game.Tune(r);
        if(Btn(762,463,208,34,game.Armed?"干扰已预置":"预置干扰 F · "+game.Charge)) Report(game.Pulse());
        GUI.enabled=true;
        RectFill(30,516,940,2,Floor);
        Color level=game.Remaining<=10?Red:Teal;
        Label(30,527,350,38,"备用电量  "+game.Remaining.ToString("00")+"  /  "+ShiftRules.Limit,tiny,level);
        Label(380,527,310,38,"记录盒  "+game.Count+" / 3    频道 "+(char)('A'+game.Selected),tiny,Teal);
        for(int i=0;i<3;i++) RectFill(697+i*19,544,12,8,game.Recovered[i]?Teal:Floor);
        if(Btn(850,529,120,33,"重新开始")) StartShift();
        Label(30,579,932,40,feed,body,active?Warm:Red);
        if(!active) Label(30,619,900,43,game.Outcome==ShiftRules.Ending.Escaped?
            "已撤离  /  SIGNAL CLOSED":"巡检中断  /  SIGNAL LOST",heading,game.Outcome==ShiftRules.Ending.Escaped?Teal:Red);
        else Label(30,631,932,28,"同屏提示：巡检员看左边，监控员报方向和危险位置。",tiny,Muted);
    }
    void DrawMap(int x0,int y0,bool monitor) {
        const int cell=33;
        RectFill(x0,y0,450,306,Panel);
        for(int y=0;y<ShiftRules.H;y++) for(int x=0;x<ShiftRules.W;x++) {
            int id=ShiftRules.Id(x,y);
            int sx=x0+11+x*cell,sy=y0+5+y*cell;
            if(!monitor && !game.Seen.Contains(id)) { RectFill(sx,sy,31,31,Ink); continue; }
            bool open=ShiftRules.Open(x,y);
            var c=open?Floor:Wall;
            if(!monitor && Mathf.Max(Mathf.Abs(game.Position%ShiftRules.W-x),Mathf.Abs(game.Position/ShiftRules.W-y))>1)
                c=Color.Lerp(c,Ink,0.6f);
            RectFill(sx,sy,31,31,c);
            if(!open) continue;
            string glyph=id==ShiftRules.Exit?"门":"";
            Color fg=Muted;
            for(int r=0;r<3;r++) if(ShiftRules.Relays[r]==id) {
                glyph=game.Recovered[r]?"✓":((char)('A'+r)).ToString();
                fg=game.Recovered[r]?Teal:Warm;
            }
            if(monitor && id==game.NextGhost) { glyph="→"; fg=Warm; }
            if(monitor && id==game.Ghost) { glyph="影"; fg=Pale; RectFill(sx,sy,31,31,new Color32(124,49,48,255)); }
            if(id==game.Position) { glyph="你"; fg=Ink; RectFill(sx,sy,31,31,Teal); }
            if(glyph.Length>0) Label(sx,sy,31,31,glyph,center,fg);
        }
    }
}
}
