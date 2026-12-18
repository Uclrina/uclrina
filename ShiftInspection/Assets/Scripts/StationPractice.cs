using System;
using UnityEngine;

namespace ShiftInspection {
// This menu owns a separate panel. Its inputs never call StationSession.Send
// or read the upcoming room seed, including while a lobby is being built.
internal sealed partial class StationMultiplayerMenu {
    const float PracticeScale=.89f;
    static readonly Vector2 PanelOrigin=new Vector2(48,171);
    static readonly string[] Pages={"配电柜","泵房","继电器","听音回信"};
    static readonly string[] Steps={
        "按 1、2、3 选路，A 降低，D 升高。也能点滑块上下的按钮。让三路进入绿区，右侧总量对齐三角，再按回车。",
        "按住 D 加压，A 泄压。也能按住仪表两侧按钮。指针在绿色弧线内保持 2.6 秒，离开绿区会重新计时。",
        "按空格听五个灯音，记住亮灯顺序。等下方灯条变绿，按从左到右的 1–4 复现。也能直接点灯。",
        "值守员在楼层镜头发信。听一遍，选出现场队员收到的建议。答对后看现场画面。"
    };
    static readonly string[] Help={
        "接通后，青色三角指向建议刻度。",
        "接通后，松手时泄压变慢。",
        "接通后，青色图案提示下一键。"
    };
    static readonly string[] Cues={"Q   停","F   走","H   撤"};
    static readonly string[] Replies={
        "一声低音，橙色双杠。先停下观察。",
        "两声上行，绿色双箭头。队友建议通过，镜头仍有盲区。",
        "三声下行，紫色双箭头。沿紫灯往回走，最多提示三步。"
    };
    static readonly string[] Photos={"wait","proceed","retreat","desk"};
    static readonly string[] CueFiles={"Wait","Go","Retreat"};
    readonly Texture2D[] practiceImages=new Texture2D[4];
    readonly System.Random deck=new System.Random();
    readonly StationTaskPanel practice=new StationTaskPanel();
    readonly int[] order={0,1,2};
    int lesson=-1,passed,previousReading,clipNumber;
    bool answered,wrong,heard;
    Action<int> strike;
    AudioSource practiceSpeaker;
    internal bool Practicing=>lesson>=0;

    internal void SetupPractice(GameObject owner,Action<int> click) {
        strike=click;
        practiceSpeaker=owner.AddComponent<AudioSource>();
        practiceSpeaker.playOnAwake=false;
        practiceSpeaker.spatialBlend=0;
        practiceSpeaker.volume=.31f;
    }
    bool CanPractice(StationSession s)=>!Host.Starting && (s.Phase==StationSessionPhase.Offline ||
        (s.Phase==StationSessionPhase.Lobby && s.LocalPlayer?.ready==false));
    void EndPractice() {
        practiceSpeaker.Stop();
        practice.Close();
        lesson=-1;
    }
    void StartPractice(int page) {
        EndPractice();
        notified=false;
        lesson=page;
        if(lesson<3) {
            practice.Begin(lesson,deck.Next(100000,1000000));
            previousReading=practice.Reading;
            strike(4);
        } else {
            for(int i=2;i>0;i--) {
                int j=deck.Next(i+1);
                (order[i],order[j])=(order[j],order[i]);
            }
            clipNumber=0;
            PlayExample();
        }
    }
    void PlayExample() {
        answered=wrong=false;
        practiceSpeaker.clip=Resources.Load<AudioClip>("NightAudio/Foley"+CueFiles[order[clipNumber]]);
        heard=practiceSpeaker.clip;
        if(heard)practiceSpeaker.Play();
    }
    void Answer(int choice) {
        if(answered || !heard)return;
        wrong=order[clipNumber]!=choice;
        if(wrong)return;
        answered=true;
        if(clipNumber==2)passed|=8;
    }
    void LinkPractice() {
        if(!practice.Active || practice.Completed)return;
        practice.Linked=!practice.Linked;
        strike(practice.Linked?5:6);
    }
    internal void StepPractice(StationSession session,Vector2 point) {
        if(!CanPractice(session)) { EndPractice();return; }
        // DrawPractice consumes Escape, so the same event cannot leave the lobby.
        if(Input.GetKeyDown(KeyCode.Escape))return;
        if(lesson==3) {
            if(!answered) {
                if(Input.GetKeyDown(KeyCode.Space))PlayExample();
                if(Input.GetKeyDown(KeyCode.Q))Answer(0);
                else if(Input.GetKeyDown(KeyCode.F))Answer(1);
                else if(Input.GetKeyDown(KeyCode.H))Answer(2);
            }
            return;
        }
        if(!practice.Active){EndPractice();return;}
        if(Input.GetKeyDown(KeyCode.Q))LinkPractice();
        practice.Update(Time.unscaledDeltaTime,(point-PanelOrigin)/PracticeScale+new Vector2(190,90));
        int reading=practice.Reading;
        if(previousReading!=reading) {
            if(lesson==0)strike(4);
            if(lesson==2 && reading/24>0 && reading/24!=previousReading/24)strike(reading/24-1);
            previousReading=reading;
        }
        if(practice.Completed && !notified) {
            passed|=1<<lesson;
            strike(5);
            notified=true;
        }
    }
    bool notified;
    void AdvanceExample() {
        if(clipNumber==2)EndPractice();
        else { clipNumber++;PlayExample(); }
    }
    void DrawPractice(StationSession session) {
        if(EscapePressed()) {EndPractice();return;}
        GUI.Label(new Rect(48,27,354,53),"班前试机",title);
        GUI.Label(new Rect(246,34,744,39),session.Phase==StationSessionPhase.Lobby?
            $"大厅有 {session.Roster.Length} 人    /    你尚未准备，练习不会提交到房间":"本机练习    /    随时切换设备，按 Esc 返回",caption);
        if(Button(new Rect(1055,32,178,42),session.Phase==StationSessionPhase.Lobby?"返回大厅":"返回主菜单",Card,secondary)) {
            EndPractice();return;
        }
        for(int i=0;i<Pages.Length;i++) {
            float left=48+298*i;
            bool active=lesson==i;
            if(Button(new Rect(left,98,291,48),Pages[i],active?Signal:Card,active?primary:secondary) && !active) {
                StartPractice(i);return;
            }
            Fill(new Rect(left+19,118,8,8),(passed&(1<<i))!=0?new Color32(75,212,141,255):active?Night:Line);
        }
        Fill(new Rect(869,171,364,481),Card);
        Fill(new Rect(869,171,364,3),lesson<3?Station3D.LandmarkColors[lesson]:Signal);
        GUI.Label(new Rect(895,192,309,46),lesson==3?$"辨认信号    {clipNumber+1} / 3":Pages[lesson],title);
        if(wrapped==null)wrapped=new GUIStyle(label){wordWrap=true,alignment=TextAnchor.UpperLeft};
        GUI.Label(new Rect(895,254,312,127),Steps[lesson],wrapped);
        if(lesson==3){DrawListening();return;}
        var prior=GUI.matrix;
        var at=PanelOrigin-PracticeScale*new Vector2(190,90);
        GUI.matrix=prior*Matrix4x4.TRS(at,Quaternion.identity,new Vector3(PracticeScale,PracticeScale,1));
        bool enabled=GUI.enabled;
        GUI.enabled=!practice.Completed;
        practice.DrawPanel(false);
        GUI.enabled=enabled;
        GUI.matrix=prior;
        if(!practice.Active){EndPractice();return;}
        Fill(new Rect(895,390,311,1),Line);
        GUI.Label(new Rect(895,402,313,38),practice.PracticeHint,label);
        GUI.Label(new Rect(895,448,312,31),Help[lesson],caption);
        if(!practice.Completed) {
            if(Button(new Rect(895,502,312,48),practice.Linked?"Q   断开模拟对表":"Q   模拟值守员对表",Field,secondary))LinkPractice();
        } else if(Button(new Rect(895,502,312,48),"下一项",Signal,primary)) { StartPractice(lesson+1);return; }
        if(Button(new Rect(895,572,312,48),"换一道题",Field,secondary))StartPractice(lesson);
        GUI.Label(new Rect(48,664,1110,35),"正式巡检中，现场按 E 开始检修。值守员切到对应的 1–3 号机位，按 Q 接通，切镜会断开。",caption);
    }
    GUIStyle wrapped;
    void DrawListening() {
        int image=answered?order[clipNumber]:3;
        if(!practiceImages[image])practiceImages[image]=Resources.Load<Texture2D>("StationHud/Practice-"+Photos[image]);
        Fill(new Rect(48,171,801,481),Card);
        GUI.DrawTexture(new Rect(48,186,801,450),practiceImages[image]);
        GUI.Label(new Rect(48,664,1140,35),answered?"现场回放    /    提示只持续三秒，遇险先看周围。":
            "监控回放    /    红色波形表示有人正在掉 SAN，越急促越危险。按 R 可切到建议机位。",caption);
        if(answered) {
            GUI.Label(new Rect(895,383,311,140),Replies[image],wrapped);
            if(Button(new Rect(895,555,311,50),clipNumber==2?"完成练习":"下一条信号",Signal,primary) || ConfirmPressed())AdvanceExample();
            return;
        }
        if(Button(new Rect(895,370,311,48),"空格   重听",Field,secondary))PlayExample();
        for(int k=0;k<3;k++)
            if(Button(new Rect(895+106*k,443,99,55),Cues[k],Signal,primary))Answer(k);
        if(!heard || wrong)GUI.Label(new Rect(895,524,312,82),heard?"再听一次。注意音调和短音的次数。":"音频未加载，请检查游戏文件。",incident);
    }
}
}
