using UnityEngine;

namespace ShiftInspection {
internal sealed partial class StationMultiplayerMenu {
    static readonly Color Night=new Color32(8,14,15,255);
    static readonly Color Card=new Color32(12,23,24,246);
    static readonly Color Line=new Color32(51,75,70,255);
    static readonly Color Field=new Color32(17,32,32,255);
    static readonly Color Mist=new Color32(161,187,177,255);
    static readonly Color White=new Color32(223,239,231,255);
    static readonly Color Signal=new Color32(145,218,183,255);
    static readonly Color Alert=new Color32(244,159,131,255);
    readonly Texture2D backdrop=Resources.Load<Texture2D>("StationMenuBackdrop");
    string address=StationAddress.Local,port="7777",name="巡检员";
    string bindAddress=StationAddress.Local,bindPort="7777",entryNote="";
    bool creating,closingRoom;
    double copiedUntil;
    System.Threading.Tasks.Task<string[]> candidates;
    GUIStyle hero,title,label,caption,numeric,edit,primary,secondary,incident;

    internal readonly StationHost Host=new StationHost();
    int page;
    static readonly string[][] Notes={
        new[]{"第一班怎么分工","一人沿绿线到值班台，按 E 看监控。另一人上楼按 E 检修。","三箱齐，现场沿青灯返回。人齐后退出监控，按 F 交班。"},
        new[]{"最后一趟","监控点上方人形跟看队员，手动切镜解除。绿勾表示已归队。","台上黄灯表示有人未归。此时长按 F 两秒会提前交班。"},
        new[]{"手电求援","离开入口安全区，打开手电，右键打强光呼叫值守员。","朝墙闪也有效。直射异客有风险，尤其别连续照小丑。"},
        new[]{"监控回信","看到手电求援，点它切到该层。Q 示意停，F 示意走。","现场看到橙色双杠或绿色双箭头。队友也可能判断失误。"},
        new[]{"听见自己的心跳","红色波形表示有人正在失去理智。点波形切到这一层。","按 H 发回撤建议。听到三声下降音，沿紫灯退回刚走过的路。"},
        new[]{"楼梯与路线","开地图后按 1–3 选检修点，4 回安保台，0 取消。地面青灯引路。","黄灯是监控标点，红灯优先去接应。路线只绕开手动红叉。"},
        new[]{"安保值守","一楼蓝格按 E 进入监控。1–3 看任务点，4–0 看各层。","G 给队友标路线。检修图标闪烁时切到对应机位，按 Q 对表。"},
        new[]{"跟看队友","人形旁的彩灯对应靠近异客的队友。点人形切到该层。","按 R 切到双黄线标出的机位。对表中先按 Q 断开。"},
        new[]{"双人对表","值守员按 Q 接通，切镜断开。现场看左上灯，青色代表已连通。","配电显示精确刻度，泵房减缓泄压，继电器显示下一个灯形。"},
        new[]{"配电与泵房","配电用 1–3 选路，A / D 调到绿区，总量对齐右侧三角后按回车。","泵房按 D 加压、A 泄压。在绿弧内保持到灯条亮满。"},
        new[]{"屋顶继电器","按空格播放五个灯形，等下方小灯亮起后按 1–4 复现。","也可用鼠标操作仪表，输错重播。Esc 收起仪表，稍后再来。"},
        new[]{"遇险接应","红十字表示失神。地图红点引路，背包光带对应队员颜色。","到同格或相邻通道，等队友起身再走。全员失神则撤回。"},
        new[]{"随身装备","T 开关手电。六楼留灯，七楼新娘回头前关灯。","按 Esc 选择队内语音，按住 B 发言。现场说话可能引来异客。"},
        new[]{"对讲机与影子","V 只做举机动作。B 通话时自动举机，三楼尽量保持安静。","影子只有监控能看到。如果过道被挡，先停下等它离开。"},
        new[]{"绕开那一格","值守员按 4–0 看楼层，按 Tab 打开平面图，点通道画红叉。","再点撤销，八秒后自动消失。没岔路时引路灯停在叉前。"}
    };

    internal void DrawReport(StationMessage result,int records,Rect screen,Font font,Font mono) {
        if(title==null) PrepareStyles(font,mono);
        Fill(screen,new Color(.01f,.02f,.025f,.74f));
        if(result.ledger?.Length>0) {
            DrawJournal(result,false);
            return;
        }
        Fill(new Rect(334,173,612,376),Card);
        Fill(new Rect(334,173,612,3),result.failed?Alert:Signal);
        GUI.Label(new Rect(378,208,520,28),"值班交接     /     "+result.seed,caption);
        bool tally=result.shiftSize>0;
        int away=result.shiftSize-result.checkedIn;
        string ending=!tally?"记录已归档，巡检完成":away==0?"人齐了，交班吧":"提前交班，有人未归";
        GUI.Label(new Rect(378,246,530,51),result.failed?"全员失神，巡检中止":ending,title);
        Fill(new Rect(378,317,524,1),Line);
        GUI.Label(new Rect(378,339,522,37),$"回收   {records} / 3       接应   {result.rescues} 次       用时   {result.seconds/60:00}:{result.seconds%60:00}",label);
        string note="三处设备均已复核。下一班可在大厅重新准备。";
        if(tally) note=$"归队   {result.checkedIn} / {result.shiftSize}      "+(away==0?"最后一盏灯亮了。三箱记录已归档。":
            result.missing+(away>1?$" 等 {away} 人":"")+"还在楼里。三箱记录已归档。");
        GUI.Label(new Rect(378,393,532,35),result.failed?"下次留人值守。发现红色十字，尽快到现场接应。":note,caption);
        GUI.Label(new Rect(378,476,500,28),"正在返回巡检大厅…",caption);
    }

    void Briefing() {
        var note=Notes[page];
        Fill(new Rect(84,441,559,139),Card);
        Fill(new Rect(84,441,3,139),Signal);
        GUI.Label(new Rect(108,452,349,34),note[0],label);
        GUI.Label(new Rect(108,493,525,27),note[1],caption);
        GUI.Label(new Rect(108,524,525,27),note[2],caption);
        if(Button(new Rect(496,453,123,32),$"{page+1} / {Notes.Length}    下一页",Field,secondary)) page=(page+1)%Notes.Length;
    }

    void PrepareStyles(Font font,Font mono) {
        GUIStyle Style(int size,Color color,Font typeface,TextAnchor alignment=TextAnchor.MiddleLeft) {
            var style=new GUIStyle(GUI.skin.label) {
                font=typeface,fontSize=size,alignment=alignment,padding=new RectOffset(0,0,0,0),
                clipping=TextClipping.Clip,richText=false
            };
            style.normal.textColor=color;
            style.hover.textColor=color;
            style.active.textColor=color;
            return style;
        }
        hero=Style(78,White,font);
        hero.fontStyle=FontStyle.Bold;
        title=Style(32,White,font);
        label=Style(19,White,font);
        caption=Style(15,Mist,font);
        numeric=Style(17,Signal,mono);
        incident=Style(15,Alert,font);
        incident.wordWrap=true;
        primary=Style(19,Night,font,TextAnchor.MiddleCenter);
        secondary=Style(16,Mist,font,TextAnchor.MiddleCenter);
        secondary.hover.textColor=White;
        edit=new GUIStyle(GUI.skin.textField) {
            font=font,fontSize=19,padding=new RectOffset(14,14,9,9),richText=false
        };
        foreach(GUIStyleState state in new[]{edit.normal,edit.hover,edit.active,edit.focused}) {
            state.background=null;
            state.textColor=White;
        }
    }

    internal void Draw(StationSession session,Font font,Font mono,float scale,Vector2 offset,int storiesReady=0) {
        if(title==null) PrepareStyles(font,mono);
        var screen=new Rect(0,0,Screen.width,Screen.height);
        Fill(screen,Night);
        if(backdrop) GUI.DrawTexture(screen,backdrop,ScaleMode.ScaleAndCrop,false);
        Fill(screen,new Color(.018f,.038f,.038f,.40f));
        var previous=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
        if(session.Phase!=StationSessionPhase.Lobby) {
            closingRoom=false;
            copiedUntil=0;
        }
        if(closingRoom && Host.Active) {
            Fill(new Rect(355,230,570,260),Card);
            Fill(new Rect(355,230,570,3),Alert);
            GUI.Label(new Rect(392,260,490,48),"关闭房间？",title);
            GUI.Label(new Rect(392,319,490,43),"所有队员都会断开连接，本次交班记录也会清除。",label);
            if(Button(new Rect(392,397,223,50),"继续等候",Signal,primary) || EscapePressed())closingRoom=false;
            else if(Button(new Rect(634,397,252,50),"确认关闭房间",Field,secondary)) {
                closingRoom=false;
                session.Disconnect();
            }
            GUI.matrix=previous;
            return;
        }
        if(session.Phase!=StationSessionPhase.Lobby || session.PreviousResult==null)journalOpen=false;
        if(journalOpen) {
            DrawJournal(session.PreviousResult,true);
            GUI.matrix=previous;
            return;
        }
        if(session.Restoring) {
            DrawRecovery(session);
            GUI.matrix=previous;
            return;
        }
        if(session.Phase==StationSessionPhase.Playing) {
            // A quick start or late join can overtake lobby construction.
            // Use the seven storeys as a progress indicator, with no text HUD.
            Fill(new Rect(491,325,298,70),Card);
            for(int i=0;i<StationLayout.Floors;i++) {
                float h=12+4*i;
                Fill(new Rect(514+37*i,378-h,30,h),i<storiesReady?Signal:Line);
            }
            GUI.matrix=previous;
            return;
        }
        if(Practicing) {
            DrawPractice(session);
            GUI.matrix=previous;
            return;
        }
        if(preferencesOpen){
            DrawPreferences();
            if(EscapePressed())preferencesOpen=false;
            GUI.matrix=previous;
            return;
        }
        Fill(new Rect(86,222,44,3),Signal);
        GUI.Label(new Rect(86,237,430,40),"01–07  /  居民楼巡检",numeric);
        GUI.Label(new Rect(80,269,613,109),"末班巡检",hero);
        GUI.Label(new Rect(87,389,580,39),"与队友巡查七层居民楼，回收巡检记录。",label);
        Briefing();
        if(CanPractice(session) && Button(new Rect(387,626,164,40),"班前试机",Signal,primary)) {
            GUI.FocusControl(null);
            StartPractice(0);
        }
        if(Button(new Rect(214,626,156,40),"画面与操作",Card,secondary)){
            GUI.FocusControl(null);
            preferencesOpen=true;
        }
        if(Button(new Rect(77,626,121,40),"退出游戏",Card,secondary)) {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
        if(session.Phase==StationSessionPhase.Lobby) {
            DrawLobby(session);
            if(session.Upcoming!=null)
                for(int i=0;i<StationLayout.Floors;i++)
                    Fill(new Rect(1010+20*i,129,14,5),i<storiesReady?Signal:Line);
        }
        else DrawJoin(session);
        GUI.matrix=previous;
    }

    void DrawRecovery(StationSession session) {
        bool waiting=session.Phase==StationSessionPhase.Waiting;
        int left=waiting?session.WaitingSeconds:session.RetrySeconds;
        Fill(new Rect(342,161,596,398),Card);
        Fill(new Rect(342,161,596,4),waiting?Signal:Alert);
        GUI.Label(new Rect(385,193,490,52),waiting?"等待队友恢复连接":"正在重连原班次",title);
        GUI.Label(new Rect(386,258,500,34),waiting?"在线人数不足，巡检已暂停。":"请保持游戏开启，正在尝试回到原来的位置。",label);
        GUI.Label(new Rect(386,306,500,28),waiting?"等待超时后会回到大厅。":"若仍有两人在线，巡检和危险会继续。",caption);
        for(int i=0;i<20;i++)Fill(new Rect(387+i*25,353,21,6),i<left?Signal:Line);
        GUI.Label(new Rect(386,367,500,33),$"剩余 {left} 秒    /    重连后需重新开启语音",caption);
        GUI.Label(new Rect(386,412,180,30),"已回收的记录",caption);
        for(int i=0;i<3;i++)Fill(new Rect(548+38*i,419,30,14),
            (session.HeldRecords&(1<<i))!=0?Station3D.LandmarkColors[i]:Line);
        if(Button(new Rect(386,469,503,49),Host.Active?"关闭房间并离开":"离开本次巡检",Field,secondary)) {
            if(Host.Active && !confirmExit){confirmExit=true;return;}
            session.Disconnect("已离开本次巡检。");
            confirmExit=false;
        }
        if(confirmExit)GUI.Label(new Rect(386,522,500,26),"再点一次确认关闭房间，所有队员都将离开。",incident);
    }

    void DrawJoin(StationSession session) {
        bool busy=Host.Starting || session.Phase!=StationSessionPhase.Offline;
        bool canHost=Host.Available;
        if(!canHost)creating=false;
        DrawCard(78,564);
        GUI.Label(new Rect(755,105,386,44),"巡检组队",title);
        GUI.Label(new Rect(1025,117,127,24),"2–8 名玩家",caption);
        if(canHost) {
            bool before=GUI.enabled;
            GUI.enabled=!busy;
            if(Button(new Rect(755,166,192,40),"加入房间",creating?Field:Signal,creating?secondary:primary) && creating)
                ChangeMode(session,false);
            if(Button(new Rect(955,166,192,40),"创建房间",creating?Signal:Field,creating?primary:secondary) && !creating)
                ChangeMode(session,true);
            GUI.enabled=before;
        } else GUI.Label(new Rect(755,166,400,40),"输入服务器 IP 和 TCP 端口。",caption);
        bool confirm=!busy && ConfirmPressed();
        if(busy && EscapePressed()) { Host.Dispose(); session.Disconnect(); }
        bool local=creating?Loopback(bindAddress):Loopback(address);
        if(creating) {
            var hosts=candidates?.Status==System.Threading.Tasks.TaskStatus.RanToCompletion?candidates.Result:null;
            if(!busy && Button(new Rect(755,226,112,35),"仅本机",local?Line:Field,secondary)) {
                ClearMessage(session);
                bindAddress=StationAddress.Local;
            }
            if(!busy && Button(new Rect(877,226,160,35),hosts?.Length>1?"切换局域网 IP":"使用局域网",local?Field:Line,secondary)) {
                ClearMessage(session);
                if(hosts?.Length>0)bindAddress=hosts[(System.Array.IndexOf(hosts,bindAddress)+1)%hosts.Length];
                else entryNote=hosts==null && candidates?.IsCompleted==false?"正在读取网卡，请稍后再选。":"未找到局域网 IPv4，可手填本机地址或刷新。";
            }
            if(!busy && Button(new Rect(1047,226,100,35),"刷新",Field,secondary))ChangeMode(session,true);
        } else {
            GUI.Label(new Rect(755,225,258,36),"填房主发来的地址和端口。",caption);
            if(!busy && Button(new Rect(1014,226,133,35),"粘贴地址",Field,secondary))
                Paste(session,GUIUtility.systemCopyBuffer);
        }
        GUI.Label(new Rect(756,280,263,25),creating?"本机 IPv4":"房间地址",caption);
        GUI.Label(new Rect(1024,280,128,25),"TCP 端口",caption);
        if(creating) {
            bindAddress=InputBox(new Rect(755,309,253,43),"bind-ip",bindAddress,15,busy);
            bindPort=InputBox(new Rect(1024,309,123,43),"bind-port",bindPort,5,busy);
        } else {
            address=InputBox(new Rect(755,309,253,43),"server-address",address,96,busy);
            port=InputBox(new Rect(1024,309,123,43),"server-port",port,5,busy);
        }
        GUI.Label(new Rect(756,370,370,25),"巡检员呼号    /    v"+StationSession.ProtocolVersion+
            (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("LASTSHIFT_PIN"))?"   局域网":"   TLS 专服"),caption);
        name=InputBox(new Rect(755,400,392,43),"operator-name",name,16,busy);
        string status=Host.Starting?"正在创建房间…":session.Phase==StationSessionPhase.Connecting?"正在建立 TCP 连接…":
            session.Phase==StationSessionPhase.Handshake?"正在验证服务器协议…":!string.IsNullOrEmpty(entryNote)?entryNote:session.Notice;
        if(!string.IsNullOrEmpty(status))
            GUI.Label(new Rect(756,451,392,54),status,busy?caption:incident);
        else GUI.Label(new Rect(756,451,392,54),local?"这个地址只能让同一台电脑上的玩家加入。":
            creating?"只在可信局域网建房。多张网卡请选队友所在的网络。":"粘贴完整地址时，会采用地址中附带的端口。",caption);
        var action=new Rect(755,516,392,49);
        if(busy) {
            if(Button(action,"取消连接",Field,secondary)) { Host.Dispose(); session.Disconnect(); }
        } else if(Button(action,creating?(local?"创建同机房间":"在此地址建房"):"加入巡检",Signal,primary) || confirm) {
            ClearMessage(session);
            if(creating)Host.Start(session,bindAddress,bindPort,name,Time.realtimeSinceStartupAsDouble);
            else Join(session);
        }
        GUI.Label(new Rect(756,581,395,29),creating?"进大厅后可复制地址。房主离开会关闭房间。":"等人时可以在左侧练习仪表和监控回信。",caption);
    }

    string lastAddress;
    bool lastLocal;
    bool Loopback(string value) {
        if(value!=lastAddress) {
            lastAddress=value;
            lastLocal=StationAddress.TryRead(value,"7777",out var ip,out _) && System.Net.IPAddress.IsLoopback(ip.Address);
        }
        return lastLocal;
    }

    internal void OpenInvitation(StationSession session,string[] args) {
        int index=System.Array.IndexOf(args,"-shiftJoin");
        if(index<0)return;
        int who=System.Array.IndexOf(args,"-shiftName");
        if(who>=0 && who+1<args.Length && !args[who+1].StartsWith("-")) {
            name=args[who+1];
            if(name.Length>16)name=name.Substring(0,16);
        }
        if(!StationAddress.TryRead(index+1<args.Length?args[index+1]:null,null,out var endpoint,out entryNote))return;
        address=endpoint.Address.ToString();
        port=endpoint.Port.ToString();
        session.Join(address,port,name,Time.realtimeSinceStartupAsDouble);
    }

    void ClearMessage(StationSession session) {
        GUI.FocusControl(null);
        session.TakeNotice();
        entryNote="";
    }

    void ChangeMode(StationSession session,bool host) {
        ClearMessage(session);
        creating=host;
        if(host)candidates=System.Threading.Tasks.Task.Run(StationAddress.Candidates);
    }

    void Paste(StationSession session,string text) {
        ClearMessage(session);
        if(!StationAddress.TryRead(text,null,out var endpoint,out entryNote))return;
        address=endpoint.Address.ToString();
        port=endpoint.Port.ToString();
    }

    void DrawLobby(StationSession session) {
        DrawCard(82,554);
        GUI.Label(new Rect(755,111,386,46),"巡检大厅",title);
        GUI.Label(new Rect(756,157,255,30),session.Endpoint,caption);
        if(Button(new Rect(1011,151,136,36),Time.realtimeSinceStartupAsDouble<copiedUntil?"已复制":"复制地址",Field,secondary)) {
            GUIUtility.systemCopyBuffer=session.Endpoint;
            copiedUntil=Time.realtimeSinceStartupAsDouble+2;
        }
        GUI.Label(new Rect(756,595,392,29),(Loopback(session.Endpoint)?"仅同机可用。":"只把地址发给可信队友。")+
            (Host.Active?"房主离开会关闭房间。":""),caption);
        int count=session.Roster.Length;
        int ready=0;
        foreach(var player in session.Roster) if(player.ready) ready++;
        GUI.Label(new Rect(756,203,392,30),$"队员 {count}    已准备 {ready} / {count}",label);
        for(int i=0;i<count;i++) {
            var player=session.Roster[i];
            float y=244+i*29;
            Fill(new Rect(755,y,392,26),Field);
            Fill(new Rect(767,y+8,10,10),StationCrew.Ink(player));
            string suffix=player.id==session.LocalId?"  ·  你":"";
            GUI.Label(new Rect(789,y,player.volunteer?203:262,26),player.name+suffix,caption);
            if(player.volunteer) {
                Fill(new Rect(999,y+4,2,18),Signal);
                GUI.Label(new Rect(1009,y,51,26),"值守",caption);
            }
            GUI.Label(new Rect(1066,y,74,26),player.ready?"已准备":"未准备",caption);
        }
        var local=session.LocalPlayer;
        if(session.PreviousResult!=null && Button(new Rect(567,626,132,40),"上次交班",Card,secondary))
            journalOpen=true;
        if(local!=null && session.CanVolunteer &&
            Button(new Rect(1011,199,136,36),local.volunteer?"撤回值守":"我来值守",Field,secondary))
            session.Send(new StationMessage{type="volunteer",volunteer=!local.volunteer});
        string status=!string.IsNullOrEmpty(session.Notice)?session.Notice:
            count<StationSession.MinimumPlayers?"等待其他队员加入，至少需要两人。":
            ready<count?"队伍齐备，等待队员准备。":"全员已准备，等待服务器开始巡检。";
        GUI.Label(new Rect(756,482,390,46),status,string.IsNullOrEmpty(session.Notice)?caption:incident);
        if(local!=null && Button(new Rect(755,542,242,45),local.ready?"取消准备":"准备就绪",Signal,primary))
            session.Send(new StationMessage{type="ready",ready=!local.ready});
        if(Button(new Rect(1011,542,136,45),Host.Active?"关闭房间":"离开大厅",Field,secondary) || EscapePressed()) {
            if(Host.Active)closingRoom=true;
            else session.Disconnect();
        }
    }

    static void DrawCard(float y,float height) {
        Fill(new Rect(722,y,458,height),Card);
        Fill(new Rect(722,y,458,2),Signal);
    }

    string InputBox(Rect area,string control,string text,int limit,bool disabled) {
        Fill(area,GUI.GetNameOfFocusedControl()==control?Signal:Line);
        Fill(new Rect(area.x+1,area.y+1,area.width-2,area.height-2),Field);
        GUI.SetNextControlName(control);
        var previous=GUI.enabled;
        GUI.enabled=!disabled;
        string result=GUI.TextField(area,text,limit,edit);
        GUI.enabled=previous;
        return result;
    }

    static bool ConfirmPressed() {
        var e=Event.current;
        if(e.type!=EventType.KeyDown || (e.keyCode!=KeyCode.Return && e.keyCode!=KeyCode.KeypadEnter)) return false;
        if(!string.IsNullOrEmpty(Input.compositionString)) return false;
        e.Use();
        return true;
    }

    static bool EscapePressed() {
        var e=Event.current;
        if(e.type!=EventType.KeyDown || e.keyCode!=KeyCode.Escape) return false;
        e.Use();
        return true;
    }

    void Join(StationSession session) {
        GUI.FocusControl(null);
        if(!StationAddress.TryRead(address,port,out var endpoint,out entryNote))return;
        address=endpoint.Address.ToString();
        port=endpoint.Port.ToString();
        session.Join(address,port,name,Time.realtimeSinceStartupAsDouble);
    }

    static void Fill(Rect rect,Color color) => ArtWalkthrough.Fill(rect,color);

    static bool Button(Rect rect,string text,Color color,GUIStyle style) {
        Fill(rect,rect.Contains(Event.current.mousePosition)?Color.Lerp(color,White,.12f):color);
        return GUI.Button(rect,text,style);
    }
}
}
