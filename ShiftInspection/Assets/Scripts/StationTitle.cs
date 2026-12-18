using UnityEngine;

namespace ShiftInspection {
internal sealed partial class StationMultiplayerMenu {
    static readonly Color Vermilion=new Color32(221,51,34,255);
    static readonly Color Paper=new Color32(235,231,210,255);
    static readonly string[] entries={"加入巡检","创建房间","班前试机","巡检手册","画面与操作","退出游戏"};
    bool joining,manual;
    int cursor;
    Vector2 lastPointer;
    Material receiver;
    Texture2D wear;
    RenderTexture transmission;
    GUIStyle option,selected,channelText;
    AudioSource hum,tap;
    float sampleAt;
    string timecode;
    int second=-1;
    internal void InstallTitle(GameObject owner) {
        var shader=Resources.Load<Shader>("StationLanding");
        wear=Resources.Load<Texture2D>("StationInk");
        if(shader) {
            receiver=new Material(shader);
            receiver.SetTexture("_Glass",Resources.Load<Texture2D>("StationGlass"));
        }
        hum=owner.AddComponent<AudioSource>();
        hum.playOnAwake=false; hum.loop=true;
        hum.clip=Resources.Load<AudioClip>("NightAudio/Motor");
        hum.volume=.135f;
        tap=owner.AddComponent<AudioSource>();
        tap.playOnAwake=false;
        tap.clip=Resources.Load<AudioClip>("NightAudio/FoleySnap");
        tap.volume=.135f;
    }
    internal void TitleSound(bool active) {
        if(!hum || !hum.clip)return;
        if(active && !hum.isPlaying)hum.Play();
        if(!active && hum.isPlaying)hum.Stop();
        if(!active && transmission) { transmission.Release(); Object.Destroy(transmission); transmission=null; }
    }
    internal void ReleaseTitle() {
        if(receiver) Object.Destroy(receiver);
        if(transmission) { transmission.Release(); Object.Destroy(transmission); }
    }

    void PaintLanding(Rect screen,bool cover) {
        Fill(screen,Night);
        if(!backdrop || Event.current.type!=EventType.Repaint)return;
        if(receiver && (transmission==null || Time.unscaledTime>=sampleAt)) {
            if(!transmission)transmission=new RenderTexture(1920,1080,0){name="Night shift standby"};
            sampleAt=Time.unscaledTime+.0333f;
            receiver.SetFloat("_Clock",Time.unscaledTime);
            receiver.SetFloat("_Damage",cover?1f:.25f);
            var target=RenderTexture.active;
            Graphics.Blit(backdrop,transmission,receiver);
            RenderTexture.active=target;
        }
        GUI.DrawTexture(screen,transmission?(Texture)transmission:backdrop,ScaleMode.ScaleAndCrop,false);
    }

    void TitleStyles() {
        option=new GUIStyle(label){fontSize=23};
        option.normal.textColor=new Color32(174,180,168,255);
        selected=new GUIStyle(option){fontStyle=FontStyle.Bold,fontSize=25};
        selected.normal.textColor=Paper;
        channelText=new GUIStyle(numeric){fontSize=16,wordWrap=false,alignment=TextAnchor.MiddleRight};
        channelText.normal.textColor=new Color32(204,216,207,218);
    }

    void StandbyClock() {
        if(option==null)TitleStyles();
        int now=(int)Time.unscaledTime;
        if(second!=now) {
            second=now;
            timecode=System.DateTime.Now.ToString("HH:mm:ss");
        }
        var dim=new Color(.85f,.92f,.87f,.54f);
        Fill(new Rect(1232,36,21,2),dim);Fill(new Rect(1251,36,2,21),dim);
        Fill(new Rect(1232,682,21,2),dim);Fill(new Rect(1251,663,2,21),dim);
        Fill(new Rect(28,36,21,2),dim);Fill(new Rect(28,36,2,21),dim);
        Fill(new Rect(28,682,21,2),dim);Fill(new Rect(28,663,2,21),dim);
        if(Mathf.Repeat(Time.unscaledTime,1.8f)<1.25f)Fill(new Rect(1072,54,9,9),Vermilion);
        GUI.Label(new Rect(1086,45,143,26),"REC   "+timecode,channelText);
        GUI.Label(new Rect(981,647,245,28),"CAM 01   /   STANDBY",channelText);
    }

    void TitleScreen(StationSession session) {
        StandbyClock();
        if(manual) {
            DrawCard(141,410);
            var note=Notes[page];
            GUI.Label(new Rect(752,171,390,41),"巡检手册",title);
            GUI.Label(new Rect(753,235,390,35),note[0],label);
            var copy=new GUIStyle(caption){wordWrap=true,alignment=TextAnchor.UpperLeft};
            GUI.Label(new Rect(754,286,390,129),note[1]+"\n\n"+note[2],copy);
            if(Button(new Rect(754,433,114,43),"上一条",Field,secondary))page=(page+Notes.Length-1)%Notes.Length;
            if(Button(new Rect(885,433,114,43),"下一条",Field,secondary))page=(page+1)%Notes.Length;
            if(Button(new Rect(1016,433,130,43),"收起",Signal,primary) || EscapePressed()) manual=false;
            return;
        }
        if(wear)GUI.DrawTextureWithTexCoords(new Rect(64,91,480,144),wear,new Rect(0,.25f,1,.75f));
        else GUI.Label(new Rect(85,94,570,144),"LAST SHIFT",hero);
        var ev=Event.current;
        int old=cursor;
        bool activate=false;
        if(ev.type==EventType.KeyDown) {
            if(ev.keyCode==KeyCode.DownArrow || ev.keyCode==KeyCode.S) cursor=(cursor+1)%entries.Length;
            if(ev.keyCode==KeyCode.UpArrow || ev.keyCode==KeyCode.W) cursor=(cursor+entries.Length-1)%entries.Length;
            if(ev.keyCode==KeyCode.Return || ev.keyCode==KeyCode.KeypadEnter || ev.keyCode==KeyCode.Space)activate=true;
            if(cursor!=old || activate)ev.Use();
        }
        if(ev.type==EventType.Repaint && lastPointer!=ev.mousePosition) {
            lastPointer=ev.mousePosition;
            for(int i=0;i<entries.Length;i++) if(Row(i).Contains(lastPointer))cursor=i;
        }
        int chosen=activate?cursor:-1;
        for(int i=0;i<entries.Length;i++) {
            var row=Row(i);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none))chosen=i;
            if(i==cursor) {
                float x=row.x+Mathf.Sin(Time.unscaledTime*3)*1.6f;
                if(wear)GUI.DrawTextureWithTexCoords(new Rect(x-3,row.y-3,460,53),wear,new Rect(0,0,1,.25f));
                Fill(new Rect(x+1,row.y+10,3,28),Vermilion);
                Fill(new Rect(x+17,row.y+21,13,2),Paper);
                Fill(new Rect(x+11,row.y+21,3,2),Paper);
            }
            row.x+=i==cursor?43:31;
            GUI.Label(row,entries[i],i==cursor?selected:option);
        }
        if(cursor!=old || chosen>=0) { tap.pitch=chosen>=0?.75f:1.23f; tap.Play(); }
        if(!string.IsNullOrWhiteSpace(session.Notice))
            GUI.Label(new Rect(90,590,452,50),session.Notice,incident);
        GUI.Label(new Rect(91,641,460,34),"↑  ↓   选择       Enter   确认       /       "+Application.version,caption);
        switch(chosen) {
            case 0: case 1: joining=true; ChangeMode(session,chosen==1);break;
            case 2: StartPractice(0);break;
            case 3: manual=true;break;
            case 4: preferencesOpen=true;break;
            case 5:
#if UNITY_EDITOR
                UnityEditor.EditorApplication.ExitPlaymode();
#else
                Application.Quit();
#endif
                break;
        }
    }
    static Rect Row(int i)=>new Rect(85,279+47*i+(i>=4?16:0),300,44);
}
}
