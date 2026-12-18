using UnityEngine;

namespace ShiftInspection {
// Local presentation only. No microphone permission or session state is persisted.
internal sealed class StationPreferences {
    internal enum Setting { Detail, Frames, Bob, Sensitivity, Volume }
    static readonly int[] Heights={0,540,720,1080};
    static readonly int[] Rates={-1,60,90,120,-1};
    static readonly int[] Defaults={0,0,2,6,10};
    static readonly int[] Maxima={3,4,2,14,10};
    static readonly string[] Keys={"view.height","view.rate","view.bob","input.look","audio.level"};
    readonly int[] values=new int[Defaults.Length];

    internal StationPreferences(){
        for(int i=0;i<values.Length;i++)
            values[i]=Mathf.Clamp(PlayerPrefs.GetInt(Keys[i],Defaults[i]),0,Maxima[i]);
        Apply();
    }

    internal int this[Setting key]=>values[(int)key];
    internal float Sensitivity=>(this[Setting.Sensitivity]+2)*.25f;
    internal float Bob=>this[Setting.Bob]*.5f;
    internal int Height(int width,int height){
        int fixedHeight=Heights[this[Setting.Detail]];
        // ScaleAndCrop covers the window even on non-16:9 displays.
        return fixedHeight!=0 ? fixedHeight : 9*Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(width/16f,height/9f)),60,120);
    }

    internal void Set(Setting key,int value,bool save=true){
        int i=(int)key;
        values[i]=Mathf.Clamp(value,0,Maxima[i]);
        if(save){
            PlayerPrefs.SetInt(Keys[i],values[i]);
            PlayerPrefs.Save();
        }
        if(key==Setting.Frames || key==Setting.Volume)Apply();
    }

    internal void Reset(){
        for(int i=0;i<values.Length;i++){
            values[i]=Defaults[i];
            PlayerPrefs.DeleteKey(Keys[i]);
        }
        PlayerPrefs.Save();
        Apply();
    }

    void Apply(){
        AudioListener.volume=this[Setting.Volume]*.1f;
        if(Application.isEditor || Application.isBatchMode)return;
        QualitySettings.maxQueuedFrames=1;
        int rate=this[Setting.Frames];
        QualitySettings.vSyncCount=rate==0?1:0;
        Application.targetFrameRate=Rates[rate];
    }
}

internal sealed partial class Station3D {
    int pendingHeight;
    float resizeAfter;
    internal float CameraBob { get; private set; }=1f;

    internal void ConfigureView(StationPreferences prefs){
        CameraBob=prefs.Bob;
        int height=prefs.Height(Screen.width,Screen.height);
        if(pendingHeight!=height) {
            resizeAfter=pendingHeight==0?0:Time.unscaledTime+.22f;
            pendingHeight=height;
        }
        if(EyeVideo.height==height || Time.unscaledTime<resizeAfter)return;
        // Detach before reallocating. Keep the object reference used by IMGUI.
        eye.targetTexture=null;
        EyeVideo.Release();
        EyeVideo.width=height/9*16;
        EyeVideo.height=height;
        eye.targetTexture=EyeVideo;
    }
}

internal sealed partial class StationMultiplayerMenu {
    internal readonly StationPreferences Preferences=new StationPreferences();
    bool preferencesOpen,confirmExit;
    internal void ResetPanels(){ preferencesOpen=confirmExit=false; }
    static readonly string[] Details={"自动","540p","720p","1080p"};
    static readonly string[] Rates={"同步","60","90","120","不限"};
    static readonly string[] Movement={"关闭","轻微","标准"};
    static readonly string[] ChannelModes={"关闭","只听","按住 B 发言"};

    void Choice(int y,string text,StationPreferences.Setting key,string[] options){
        GUI.Label(new Rect(337,y,155,39),text,label);
        float width=455f/options.Length;
        for(int i=0;i<options.Length;i++){
            bool active=Preferences[key]==i;
            if(Button(new Rect(495+i*width,y,width-5,39),options[i],active?Signal:Field,active?primary:secondary))
                Preferences.Set(key,i);
        }
    }
    void Meter(int y,string text,StationPreferences.Setting key,int steps,int percent){
        GUI.Label(new Rect(337,y,154,39),text,label);
        int value=Preferences[key];
        float dx=270f/steps;
        for(int j=1;j<=steps;j++)
            Fill(new Rect(548+(j-1)*dx,y+14,dx-4,11),j<=value?Signal:Line);
        if(Button(new Rect(495,y,40,39),"−",Field,secondary))Preferences.Set(key,value-1);
        if(Button(new Rect(825,y,40,39),"+",Field,secondary))Preferences.Set(key,value+1);
        GUI.Label(new Rect(881,y,70,39),percent+"%",numeric);
    }

    void DrawPreferences(){
        Fill(new Rect(295,80,690,560),Card);
        Fill(new Rect(295,80,690,3),Signal);
        GUI.Label(new Rect(337,112,320,45),"画面与操作",title);
        int h=Preferences.Height(Screen.width,Screen.height);
        GUI.Label(new Rect(759,122,200,30),$"VIEW   {h/9*16} × {h}",numeric);
        Fill(new Rect(337,178,608,1),Line);
        Choice(201,"现场画质",StationPreferences.Setting.Detail,Details);
        Choice(260,"帧率上限",StationPreferences.Setting.Frames,Rates);
        Choice(319,"走动起伏",StationPreferences.Setting.Bob,Movement);
        Meter(378,"鼠标灵敏度",StationPreferences.Setting.Sensitivity,14,Mathf.RoundToInt(Preferences.Sensitivity*50));
        Meter(437,"游戏音量",StationPreferences.Setting.Volume,10,Preferences[StationPreferences.Setting.Volume]*10);
        GUI.Label(new Rect(337,492,620,30),"自动画质跟随窗口，最高 1080p。监控保留原有分辨率。",caption);
        if(Button(new Rect(337,548,194,49),"恢复默认",Field,secondary))Preferences.Reset();
        if(Button(new Rect(720,548,225,49),"完成",Signal,primary))preferencesOpen=false;
    }

    internal bool DrawSession(StationSession session,StationSpeech speech,Font font,Font mono){
        if(title==null)PrepareStyles(font,mono);
        if(preferencesOpen){DrawPreferences();return false;}
        Fill(new Rect(361,58,558,604),Card);
        Fill(new Rect(361,58,558,3),Signal);
        GUI.Label(new Rect(405,86,430,46),"巡检会话",title);
        GUI.Label(new Rect(405,136,466,29),session.Endpoint,caption);
        Fill(new Rect(405,175,470,1),Line);
        if(confirmExit){
            GUI.Label(new Rect(424,261,435,64),Host.Active?"关闭房间会断开所有队员，本班进度将丢失。":"离开会清除你的个人状态。剩余不足两人时，队伍将返回大厅。",incident);
            if(Button(new Rect(424,362,432,48),"继续巡检",Signal,primary)){confirmExit=false;return true;}
            if(Button(new Rect(424,429,432,48),Host.Active?"确认关闭房间":"确认离开",Field,secondary)){
                ConfirmLeave(session);
                return true;
            }
            return false;
        }
        GUI.Label(new Rect(405,188,165,35),"队内语音",label);
        if(session.VoiceAvailable) {
            int count=0;
            foreach(var player in session.Roster)
                if(player.id!=session.LocalId && (session.Listeners&(1<<player.badge))!=0) count++;
            GUI.Label(new Rect(672,189,209,34),session.VoiceMode==0?"每班默认关闭":$"正在收听的队友    {count} 人",caption);
            for(int i=0;i<3;i++){
                bool selected=session.VoiceMode==i;
                if(Button(new Rect(405+159*i,232,151,42),ChannelModes[i],selected?Signal:Field,selected?primary:secondary))
                    session.Listen(i);
            }
        } else GUI.Label(new Rect(405,232,470,42),"该服务端不支持队内语音。",caption);
        GUI.Label(new Rect(405,283,474,26),"按住 B 时，服务器将声音转给频道内队友。建议戴耳机。",caption);
        GUI.Label(new Rect(405,310,474,26),"通话未加密，只在可信房间使用。现场发言可能惊动异客。",caption);
        Fill(new Rect(405,351,470,1),Line);
        string mic=speech.Failed?"麦克风不可用 · 点击重试持续听声":speech.Enabled?"持续听声 · 已开启":"持续听声 · 已关闭";
        if(Button(new Rect(405,369,470,40),mic,Field,secondary))speech.Enable(!speech.Enabled);
        GUI.Label(new Rect(405,417,474,27),"另行开启后，现场不按 B 也会检测声音，只发音量档位。",caption);
        Fill(new Rect(405,463,470,1),Line);
        if(Button(new Rect(405,482,470,42),"画面与操作",Field,secondary))preferencesOpen=true;
        if(Button(new Rect(405,534,470,46),"返回巡检",Signal,primary))return true;
        if(Button(new Rect(405,590,470,40),Host.Active?"关闭房间":"断开连接",Field,secondary))confirmExit=true;
        return false;
    }

    internal void ConfirmLeave(StationSession session){
        if(!confirmExit)return;
        session.Disconnect("已离开巡检会话。");
        ResetPanels();
    }
}
}
