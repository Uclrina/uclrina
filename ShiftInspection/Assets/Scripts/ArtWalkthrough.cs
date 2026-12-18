using System;
using UnityEngine;

namespace ShiftInspection {
public sealed partial class ArtWalkthrough : MonoBehaviour {
    readonly bool[] recovered=new bool[StationLayout.TaskCount];
    readonly StationTaskPanel task=new StationTaskPanel();
    readonly StationSession session=new StationSession();
    static readonly Color TextColor=new Color32(205,231,224,255);
    static readonly Color Panel=new Color32(12,22,24,227);
    static readonly Color Mint=new Color32(137,189,162,255);
    float MouseSensitivity => multiplayerMenu.Preferences.Sensitivity;

    Station3D station;
    StationLayout layout;
    StationMessage appliedMatch;
    readonly StationRoute route=new StationRoute();
    string escortId;
    const float SealSeconds=2;
    float sealTime;
    readonly int[] distressTiles=new int[StationSession.MaxPlayers];
    int distressCount;
    StationMultiplayerMenu multiplayerMenu;
    StationHud hud;
    int position,channel,recordCount,sentHeading,mapFloor;
    int waitingFrom=-1,waitingRecord=-1;
    double moveDeadline,recordDeadline,nextHeadingSync,nextMoveAttempt,feedbackUntil;
    Vector2Int pendingMove;
    bool showMap,viewSecurity,submitted,pauseMenu,resultLogged;
    readonly StationSpeech speech=new StationSpeech();
    bool flashlightOn,sentLamp,sentRadio;
    bool lookMode,capturePending,capturedMouse;
    Font font,monitorFont;
    StationCondition condition;
    Texture2D stressVignette;
    StationFeedback feedback;

#if UNITY_EDITOR
    const string PreviewSeedKey="LastShift.StationArt.LayoutSeed";
    static readonly System.Random seedSource=new System.Random();

    public static void RollEditorLayout() {
        int previous=PreviewSeed(),seed;
        var previousLayout=StationLayout.Generate(previous);
        do { seed=NextSeed(previous); }
        while(StationLayout.Generate(seed).HasSamePlan(previousLayout));
        UnityEditor.SessionState.SetInt(PreviewSeedKey,seed);
    }

    public IDisposable CreateEditorOverview(out Bounds bounds,out Func<int,Bounds> selectFloor) {
        var overview=new Station3D(StationLayout.Generate(PreviewSeed()),transform);
        selectFloor=overview.SelectOverviewFloor;
        bounds=selectFloor(-1);
        return overview;
    }

    public static int EditorFloorCount => StationLayout.Floors;

    static int NextSeed(int previous=0) {
        int seed;
        do { seed=seedSource.Next(100000,1000000); } while(seed==previous);
        return seed;
    }

    static int PreviewSeed() {
        int seed=UnityEditor.SessionState.GetInt(PreviewSeedKey,0);
        if(seed!=0) return seed;
        seed=NextSeed();
        UnityEditor.SessionState.SetInt(PreviewSeedKey,seed);
        return seed;
    }
#endif

    void Awake() {
        font=Font.CreateDynamicFontFromOSFont(
            new[]{"Microsoft YaHei","PingFang SC","Noto Sans CJK SC"},20);
        monitorFont=Font.CreateDynamicFontFromOSFont(
            new[]{"Consolas","Menlo","DejaVu Sans Mono","Microsoft YaHei","PingFang SC","Noto Sans CJK SC"},24);
        multiplayerMenu=new StationMultiplayerMenu();
        multiplayerMenu.SetupPractice(gameObject,Click);
#if UNITY_STANDALONE && !UNITY_EDITOR
        multiplayerMenu.OpenInvitation(session,Environment.GetCommandLineArgs());
#endif
        hud=new StationHud();
        Application.runInBackground=true;
        var display=GetComponent<Camera>();
        if(display) display.cullingMask=0;
    }

    void ClearRun() {
        multiplayerMenu?.ResetPanels();
        speech.Enable(false);
        ResetCalibration();
        route.Reset();
        distressCount=0;
        station?.Dispose();
        station=null;
        RefreshLookMode();
        layout=null;
        condition=null;
        task.Close();
        waitingFrom=waitingRecord=-1;
        nextMoveAttempt=0;
        channel=recordCount=0;
        escortId=null;
        sealTime=0;
        pendingMove=Vector2Int.zero;
        Array.Clear(recovered,0,recovered.Length);
        deskPlan=showMap=viewSecurity=submitted=pauseMenu=resultLogged=false;
        feedback=StationFeedback.None;
    }

    void ApplyMatch() {
        var snapshot=session.Match;
        if(snapshot==appliedMatch) return;
        if(snapshot!=null && layout!=session.Layout && (pendingPlan!=session.Layout || pending?.Prepared!=true)) return;
        appliedMatch=snapshot;
        if(snapshot==null) {
            if(session.Phase==StationSessionPhase.Lobby) Debug.Log("Shift returned to lobby.");
            ClearRun();
            return;
        }

        var local=session.LocalPlayer;
        if(layout!=session.Layout) {
            ClearRun();
            layout=session.Layout;
            station=pending;
            pending=null;
            pendingPlan=null;
            station.BeginPlay();
            Debug.Log($"Shift entered seed={snapshot.seed} crew={snapshot.players.Length} records={snapshot.records}");
            position=local.tile;
            station.SetFacing(local.heading);
            sentHeading=local.heading;
            nextHeadingSync=0;
            flashlightOn=sentLamp=local.lamp;
            sentRadio=local.radio;
        } else if(position!=local.tile) {
            if(!layout.CanStep(position,local.tile) || !station.HasArrived(position)) station.SnapPlayerPosition();
            if(!showMap || mapFloor==StationLayout.Floor(position)) mapFloor=StationLayout.Floor(local.tile);
            waitingFrom=-1;
            position=local.tile;
            if(!AtConsole) viewSecurity=false;
            if(task.Active && layout.Relays[task.Index]!=position) task.Close();
        }
        station.SetPeers(snapshot.players,session.LocalId);
        station.SetShadow(snapshot.shadow);
        station.SetWatch(snapshot.watch,snapshot.coverage,snapshot.players);
        bool wasLost=Lost;
        condition=local.condition;
        if(snapshot.Finished || (Lost && !wasLost)) {
            task.Close();
            pendingMove=Vector2Int.zero;
            viewSecurity=showMap=pauseMenu=false;
            waitingFrom=waitingRecord=-1;
            speech.Stop();
            sentRadio=false;
            if(Lost) mapFloor=StationLayout.Floor(position);
        }
        station.SetDistress(snapshot,local);
        int count=0;
        if(!Lost) foreach(var player in snapshot.players)
            if(player.condition?.lost==true) distressTiles[count++]=player.tile;
        distressCount=count;
        route.Footstep(layout,Lost?-1:position,local.retreat);
        if(snapshot.records==(1<<recovered.Length)-1 && recordCount<recovered.Length &&
            !StationLayout.IsShelter(position) && route.Choice!=StationLayout.TaskCount)
            route.Choose(StationLayout.TaskCount,snapshot.records);
        if(!snapshot.Finished) {
            FollowHome(snapshot.players);
            station.RollCall(snapshot.players,position,snapshot.records==(1<<recovered.Length)-1,snapshot.absent);
        }
        GuideRoute();
        if(wasLost && !Lost) ShowFeedback(StationFeedback.Confirmed);

        recordCount=0;
        for(int i=0;i<recovered.Length;i++) {
            bool collected=(snapshot.records&(1<<i))!=0;
            if(collected!=recovered[i]) {
                station.SetRecordBoxVisible(i,!collected);
                if(collected) {
                    if(task.Index==i) task.Close();
                    ShowFeedback(StationFeedback.Confirmed);
                }
            }
            recovered[i]=collected;
            if(collected) recordCount++;
        }
        if(waitingRecord>=0 && recovered[waitingRecord]) waitingRecord=-1;
        if(snapshot.Finished && !submitted && !resultLogged) {
            resultLogged=true;
            Debug.Log($"Shift ended success={snapshot.submitted} records={snapshot.records} home={snapshot.checkedIn}/{snapshot.shiftSize}");
        }
        if(snapshot.submitted && !submitted) ShowFeedback(StationFeedback.Confirmed);
        submitted=snapshot.submitted;
    }

    void GuideRoute() {
        var snapshot=session.Match;
        route.Guide(layout,Lost?-1:position,snapshot.markUntil!=0?snapshot.markTile:-1,
            distressTiles.AsSpan(0,distressCount),snapshot.records,snapshot.Caution);
    }

    void SetDestination(int choice) {
        if(Lost || Finished || viewSecurity || task.Active || !showMap)return;
        route.Choose(choice,session.Match.records);
        GuideRoute();
    }

    int interruptions;
    void Update() {
        double now=Time.realtimeSinceStartupAsDouble;
        multiplayerMenu.Host.Tick(session,now);
        session.Tick(now);
        if(interruptions!=session.Interruptions) {
            // Even a pause and restart in one TCP read must release the
            // microphone, instrument and camera from the previous link.
            interruptions=session.Interruptions;
            if(station!=null)ClearRun();
            appliedMatch=null;
        }
        if(multiplayerMenu.Practicing) {
            float scale=InterfaceScale;
            Vector3 mouse=Input.mousePosition;
            multiplayerMenu.StepPractice(session,
                (new Vector2(mouse.x,Screen.height-mouse.y)-InterfaceOffset(scale))/scale);
        }
        PrepareScene();
        ApplyMatch();
        if(station==null) return;
        if(Finished) { RefreshLookMode(); return; }
        if(sealTime>0) HoldSeal(Input.GetKey(KeyCode.F) && Application.isFocused,Time.unscaledDeltaTime);
        if(!task.Active && Input.GetKeyDown(KeyCode.Escape)) {
            if(viewSecurity) Interact();
            else {
                multiplayerMenu.ResetPanels();
                pauseMenu=!pauseMenu;
                pendingMove=Vector2Int.zero;
            }
        }
        RefreshLookMode();
        UpdateMouseLook();
        if(Lost) { session.TakeNotice(); return; }
        int heading=station.GridHeading;
        if(heading!=sentHeading && now>=nextHeadingSync &&
            session.Send(new StationMessage{type="turn",heading=heading})) {
            sentHeading=heading;
            nextHeadingSync=now+.08;
        }
        string notice=session.TakeNotice();
        if(!string.IsNullOrEmpty(notice)) {
            ShowFeedback(StationFeedback.Blocked);
            waitingFrom=waitingRecord=-1;
        }
        if(waitingFrom>=0 && now>=moveDeadline) waitingFrom=-1;
        if(waitingRecord>=0 && now>=recordDeadline) {
            waitingRecord=-1;
            ShowFeedback(StationFeedback.Blocked);
        }
        if(viewSecurity && Input.GetKeyDown(KeyCode.R)) FollowCrew();
        else if(viewSecurity && channel>=3) {
            if(Input.GetKeyDown(KeyCode.Space)) Lens(NightWatch.Flash);
            else if(Input.GetKeyDown(KeyCode.Z)) Lens(NightWatch.Zoom);
            else if(Input.GetKeyDown(KeyCode.X)) Lens(NightWatch.Shutter);
            else if(Input.GetKeyDown(KeyCode.C)) Lens(NightWatch.Negative);
        }
        bool handsFree=!task.Active && !viewSecurity && !pauseMenu;
        int volume=speech.Poll(now,Application.isFocused && !pauseMenu && !submitted,!viewSecurity,session);
        if(volume>0) session.Send(new StationMessage{type="speech",tile=position,level=volume});
        if(handsFree && Application.isFocused) {
            if(Input.GetKeyDown(KeyCode.W)) Move(1,0);
            else if(Input.GetKeyDown(KeyCode.S)) Move(-1,0);
            else if(Input.GetKeyDown(KeyCode.A)) Move(0,-1);
            else if(Input.GetKeyDown(KeyCode.D)) Move(0,1);
        }
        if(handsFree && Input.GetKeyDown(KeyCode.T)) flashlightOn=!flashlightOn;
        bool probing=handsFree && capturedMouse && flashlightOn && !showMap && waitingFrom<0 &&
            station.HasArrived(position) && Input.GetMouseButtonDown(1) && station.BoostReady;
        bool radio=handsFree && (Input.GetKey(KeyCode.V) || speech.Transmitting);
        if((radio!=sentRadio || flashlightOn!=sentLamp) &&
            session.Send(new StationMessage{type="equipment",lamp=flashlightOn,radio=radio})) {
            sentLamp=flashlightOn;
            sentRadio=radio;
        }
        if(probing) FlashCall();
        if(task.Active) {
            float scale=InterfaceScale;
            Vector3 mouse=Input.mousePosition;
            var pointer=(new Vector2(mouse.x,Screen.height-mouse.y)-InterfaceOffset(scale))/scale;
            task.Linked=Linked(task.Index);
            task.Update(Time.unscaledDeltaTime,pointer);
            if(task.Completed) FinishTask(now);
        }
        UpdateCalibration(now);
    }

    void LateUpdate() {
        // Transport can tear down after Update and before this frame is drawn.
        if(station==null || session.Match==null) return;
        station.ConfigureView(multiplayerMenu.Preferences);
        station.Explore(position,channel,viewSecurity,!Lost && !Finished && !task.Active && !pauseMenu &&
            (Input.GetKey(KeyCode.V) || speech.Transmitting),
            flashlightOn && !Lost,condition?.running??false,condition?.san??100,task.Active,Lost);
        station.AnimatePeers(Time.unscaledDeltaTime);
        station.ShowTrail(route,!viewSecurity && !Lost && !Finished && !task.Active && !pauseMenu);
        station.ShowCaution(session.Match.Caution,position,!viewSecurity && !Finished);
        station.RefreshDesk(position,viewSecurity);
        if(Lost || Finished || pauseMenu || task.Active || viewSecurity || waitingFrom>=0 || !station.HasArrived(position) ||
            Time.realtimeSinceStartupAsDouble<nextMoveAttempt) return;
        if(pendingMove!=Vector2Int.zero) {
            TryMove(pendingMove);
            pendingMove=Vector2Int.zero;
        } else if(Application.isFocused) {
            int forward=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            int right=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            if(forward!=0) TryMove(station.Direction(forward,0));
            else if(right!=0) TryMove(station.Direction(0,right));
        }
    }

    void OnDestroy() {
        foreach(var clip in keys) if(clip) Destroy(clip);
        session.Dispose();
        multiplayerMenu?.Host.Dispose();
        DropPreparation();
        ClearRun();
        if(font) Destroy(font);
        if(monitorFont) Destroy(monitorFont);
        hud?.Dispose();
        if(stressVignette) Destroy(stressVignette);
    }

    void RefreshLookMode() {
        bool wanted=station!=null && !Finished && !task.Active && !viewSecurity && !pauseMenu;
        if(wanted==lookMode) return;
        lookMode=wanted;
        if(wanted) capturePending=true;
        else ReleaseMouse();
    }

    void UpdateMouseLook() {
        if(!lookMode || !Application.isFocused) return;
        if(capturedMouse && Cursor.lockState!=CursorLockMode.Locked) ReleaseMouse();
        if(!capturedMouse) {
            if(!capturePending && !Input.GetMouseButtonDown(0)) return;
            capturePending=false;
            Cursor.lockState=CursorLockMode.Locked;
            capturedMouse=Cursor.lockState==CursorLockMode.Locked;
            Cursor.visible=!capturedMouse;
            return;
        }
        station.LookBy(Input.GetAxisRaw("Mouse X")*MouseSensitivity,-Input.GetAxisRaw("Mouse Y")*MouseSensitivity);
    }

    void ReleaseMouse() {
        capturePending=false;
        if(!capturedMouse) return;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        capturedMouse=false;
    }

    void OnApplicationFocus(bool focused) {
        if(!focused) { speech.Stop(); ReleaseMouse(); }
    }

    void OnDisable() { speech.Stop(); ReleaseMouse(); }

    void Move(int forward,int right) {
        if(viewSecurity || task.Active || pauseMenu) return;
        var offset=station.Direction(forward,right);
        if(waitingFrom>=0 || !station.HasArrived(position) || Time.realtimeSinceStartupAsDouble<nextMoveAttempt) {
            pendingMove=offset;
            return;
        }
        TryMove(offset);
    }

    void TryMove(Vector2Int offset) {
        double now=Time.realtimeSinceStartupAsDouble;
        nextMoveAttempt=now+.18;
        int target=layout.Step(position,offset.x,offset.y);
        if(target>=0) {
            bool sprint=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if(session.Send(new StationMessage{type="move",fromTile=position,tile=target,run=sprint})) {
                waitingFrom=position;
                moveDeadline=now+2.5;
                feedback=StationFeedback.None;
            }
        } else {
            ShowFeedback(StationFeedback.Blocked);
        }
    }

    bool Lost => condition?.lost==true;
    bool Finished => session.Match?.Finished==true;
    bool AtConsole => position==StationLayout.SecurityConsole;

    void Interact() {
        if(task.Active || pauseMenu) return;
        if(!viewSecurity && (waitingFrom>=0 || !station.HasArrived(position))) return;
        if(viewSecurity || AtConsole) {
            sealTime=0;
            escortId=null;
            if(viewSecurity) CutLink();
            if(viewSecurity && channel>=3) Lens(-1);
            channel=0;
            viewSecurity=!viewSecurity;
            deskPlan=false;
            showMap=false;
            if(viewSecurity && recordCount==recovered.Length)
                foreach(var member in session.Roster) if(!StationCrew.Home(member)) {
                    Escort(member);
                    break;
                }
            return;
        }
        int index=Array.IndexOf(layout.Relays,position);
        if(index>=0 && !recovered[index]) {
            if(waitingRecord==index) return;
            showMap=false;
            pendingMove=Vector2Int.zero;
            task.Begin(index,layout.Seed);
        }
    }

    void FinishTask(double now) {
        int index=task.Index;
        task.Close();
        if(session.Send(new StationMessage{type="record",task=index,tile=position})) {
            waitingRecord=index;
            recordDeadline=now+8;
            ShowFeedback(StationFeedback.Waiting);
        } else {
            ShowFeedback(StationFeedback.Blocked);
        }
    }

    void SubmitRecords() {
        if(!CanSeal || sealTime>0) return;
        if(recordCount<recovered.Length) {
            ShowFeedback(StationFeedback.Blocked);
            return;
        }
        if(EveryoneBack) Seal(true);
        else sealTime=.001f;
    }

    bool EveryoneBack=>session.Match.absent==0 && StationCrew.AllHome(session.Roster);
    bool CanSeal=>AtConsole && !viewSecurity && !Lost && !Finished && !showMap && !pauseMenu &&
        session.Match.absent==0 && waitingFrom<0 && station.HasArrived(position);

    void HoldSeal(bool down,float elapsed) {
        if(!down || !CanSeal || recordCount!=recovered.Length) {sealTime=0;return;}
        sealTime+=Mathf.Min(.1f,elapsed);
        if(sealTime>=SealSeconds) Seal(false);
    }

    void Seal(bool together) {
        sealTime=0;
        if(session.Send(new StationMessage{type="submit",tile=position,together=together}))
            ShowFeedback(StationFeedback.Waiting);
    }

    void ShowFeedback(StationFeedback state) {
        station?.DuckAmbience();
        feedback=state;
        feedbackUntil=Time.realtimeSinceStartupAsDouble+2.5;
    }

    void Turn(int step) => station.Turn(step*90f);

    void Lens(int action) {
        if(channel<3 || !viewSecurity || session.Match?.watch==null) return;
        station.AdjustLens(action);
        if(action>0) return;
        session.Send(new StationMessage{type="lens",floor=channel-3,action=action});
    }

    void MarkView() {
        if(viewSecurity && !Finished && !Lost && session.Match.markUntil==0)
            session.Send(new StationMessage{type="mark",channel=channel});
    }

    void FlashCall() {
        int heading=station.GridHeading;
        if(sentHeading!=heading && session.Send(new StationMessage{type="turn",heading=heading}))
            sentHeading=heading;
        if(session.Send(new StationMessage{type="probe",tile=position,heading=heading})) station.BoostLamp();
    }

    void SendCue(int cue) {
        if(cue==NightWatch.Retreat && !session.RetreatAvailable)return;
        if(!viewSecurity || !AtConsole || channel<3 || Finished || Lost || pauseMenu) return;
        session.Send(new StationMessage{type="cue",floor=channel-3,action=cue});
    }

    void FollowCrew() {
        if(!viewSecurity || Finished || Lost || session.LocalPlayer?.link!=0)return;
        int next=station.SuggestedChannel(channel);
        if(next>=0) Tune(next);
    }

    void Escort(StationPlayer member) {
        if(StationCrew.Home(member) || !viewSecurity || recordCount!=recovered.Length)return;
        if(escortId==member.id) {escortId=null;return;}
        Tune(3+StationLayout.Floor(member.tile));
        escortId=member.id;
    }

    void FollowHome(StationPlayer[] team) {
        if(escortId==null)return;
        if(viewSecurity)foreach(var p in team)
            if(p.id==escortId && !StationCrew.Home(p)) {
                int next=3+StationLayout.Floor(p.tile);
                if(channel!=next) {
                    Tune(next);
                    escortId=p.id;
                }
                return;
            }
        escortId=null;
    }

    void Tune(int next) {
        escortId=null;
        if(next==channel || (next>=3 && session.Match?.watch==null)) return;
        CutLink();
        if(channel>=3 && next<3) Lens(-1);
        channel=next;
        if(channel>=3) Lens(0);
    }

    void HandleInput() {
        var e=Event.current;
        if(e.type!=EventType.KeyDown) return;
        if(pauseMenu) {
            e.Use();
            return;
        }
        if(Lost && e.keyCode!=KeyCode.Tab && e.keyCode!=KeyCode.PageUp && e.keyCode!=KeyCode.PageDown) return;
        if(viewSecurity) {
            switch(e.keyCode) {
                case KeyCode.Tab: if(channel>=3 && session.CanCaution)deskPlan=!deskPlan; break;
                case KeyCode.Q: if(channel>=3)SendCue(NightWatch.Wait);else ToggleLink(); break;
                case KeyCode.F: SendCue(NightWatch.Proceed); break;
                case KeyCode.H: SendCue(NightWatch.Retreat); break;
                case KeyCode.G: MarkView(); break;
                case KeyCode.Alpha1: Tune(0); break;
                case KeyCode.Alpha2: Tune(1); break;
                case KeyCode.Alpha3: Tune(2); break;
                case KeyCode.Alpha4: Tune(3); break;
                case KeyCode.Alpha5: Tune(4); break;
                case KeyCode.Alpha6: Tune(5); break;
                case KeyCode.Alpha7: Tune(6); break;
                case KeyCode.Alpha8: Tune(7); break;
                case KeyCode.Alpha9: Tune(8); break;
                case KeyCode.Alpha0: Tune(9); break;
                case KeyCode.E: Interact(); break;
                default: return;
            }
        } else {
            switch(e.keyCode) {
                case KeyCode.Q: Turn(-1); break;
                case KeyCode.R: Turn(1); break;
                case KeyCode.Alpha1 when showMap: SetDestination(0); break;
                case KeyCode.Alpha2 when showMap: SetDestination(1); break;
                case KeyCode.Alpha3 when showMap: SetDestination(2); break;
                case KeyCode.Alpha4 when showMap: SetDestination(3); break;
                case KeyCode.Alpha0 when showMap: SetDestination(-1); break;
                case KeyCode.E: Interact(); break;
                case KeyCode.F: if(Input.GetKeyDown(KeyCode.F))SubmitRecords(); break;
                case KeyCode.Tab:
                    showMap=!showMap;
                    if(showMap) mapFloor=StationLayout.Floor(position);
                    break;
                case KeyCode.PageUp when showMap:
                    mapFloor=Mathf.Min(mapFloor+1,StationLayout.Floors-1);
                    break;
                case KeyCode.PageDown when showMap:
                    mapFloor=Mathf.Max(mapFloor-1,0);
                    break;
                default: return;
            }
        }
        e.Use();
    }

    internal static void Fill(Rect rect,Color color) {
        Color previous=GUI.color;
        GUI.color=color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=previous;
    }

    static float InterfaceScale => Mathf.Min(Screen.width/1280f,Screen.height/720f);
    static Vector2 InterfaceOffset(float scale) =>
        new Vector2((Screen.width-1280*scale)*.5f,(Screen.height-720*scale)*.5f);

    void OnGUI() {
        if(station!=null && session.Match==null)return;
        if(station==null) {
            float menuScale=InterfaceScale;
            multiplayerMenu.Draw(session,font,monitorFont,menuScale,InterfaceOffset(menuScale),pending?.StoriesReady??0);
            return;
        }
        if(!Finished && !task.Active) HandleInput();
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),
            viewSecurity?station.SecurityVideo:station.EyeVideo,ScaleMode.ScaleAndCrop,false);
        if(!viewSecurity && condition!=null && condition.san<35) DrawStress(condition.san);
        if(task.Active || pauseMenu) Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.53f));

        var previous=GUI.matrix;
        float scale=InterfaceScale;
        Vector2 offset=InterfaceOffset(scale);
        var viewport=new Rect(-offset.x/scale,-offset.y/scale,Screen.width/scale,Screen.height/scale);
        GUI.matrix=Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
        if(Finished) {
            multiplayerMenu.DrawReport(session.Match,recordCount,viewport,font,monitorFont);
        } else if(pauseMenu) {
            if(multiplayerMenu.DrawSession(session,speech,font,monitorFont)) {
                pauseMenu=false;
                ApplyMatch();
            }
        } else if(task.Active) {
            task.DrawPanel(false);
        } else if(viewSecurity) {
            DrawCalibration(viewport);
            hud.DrawSecurity(viewport,channel,session.Match.watch,station,station.Optics,session.LocalPlayer?.link>0,Tune,Lens,SendCue,session.RetreatAvailable);
            if(recordCount==recovered.Length) hud.DrawReturn(viewport,session.Roster,escortId,Escort,session.Match.absent);
            else if(session.Match.absent!=0) hud.DrawMissing(viewport,session.Match.absent);
            var pin=new Rect(viewport.xMax-219,viewport.yMin+27,35,35);
            hud.Mark(pin,session.Match.markUntil!=0);
            if(GUI.Button(pin,GUIContent.none,GUIStyle.none)) MarkView();
            if(session.CanCaution)DrawDeskPlan(viewport);
            hud.DrawCondition(condition,viewport);
        } else {
            hud.DrawObjectives(viewport,recovered,submitted,session.Roster,session.LocalId,session.Match.absent);
            hud.DrawCondition(condition,viewport);
            hud.DrawEquipment(station.HeldEquipment,viewport);
            bool arrived=waitingFrom<0 && station.HasArrived(position);
            bool console=arrived && AtConsole;
            int repair=arrived?Array.IndexOf(layout.Relays,position):-1;
            if(repair>=0 && (recovered[repair] || waitingRecord==repair)) repair=-1;
            var visibleFeedback=Time.realtimeSinceStartupAsDouble<feedbackUntil?feedback:StationFeedback.None;
            if(!Lost) hud.DrawInteraction(viewport,console,console && session.Match.absent==0 && recordCount==recovered.Length && !submitted,repair,visibleFeedback,
                EveryoneBack,sealTime/SealSeconds);
            if(showMap) DrawMap(viewport);
            else if(session.Match.markUntil!=0) {
                int floor=StationLayout.Floor(session.Match.markTile);
                float top=viewport.yMin+103;
                hud.Mark(new Rect(viewport.xMin+27,top,24,24),true);
                for(int i=0;i<StationLayout.Floors;i++)
                    Fill(new Rect(viewport.xMin+59+i*16,top+5,11,14),
                        floor==i?new Color32(246,191,94,255):new Color32(52,66,67,240));
            }
        }
        if(!Finished && !pauseMenu && !Lost && !viewSecurity && !showMap)
            if(session.Match.Caution>=0 && StationLayout.Floor(position)==StationLayout.Floor(session.Match.Caution))
                WarningTime(viewport.xMin+182,viewport.yMin+99);
            hud.DrawWatchSignal(viewport,station,position,task.Active);
        if(!Finished && !pauseMenu && !Lost && !viewSecurity)
            hud.DrawFieldCue(viewport,session.LocalPlayer,station,task.Active || showMap);
        if(!Finished && !pauseMenu && !task.Active)
            hud.DrawDistress(viewport,session.Roster,session.LocalId,layout);
        if(!Finished && !pauseMenu && session.VoiceMode!=0)
            hud.DrawVoices(viewport,session,speech);
        GUI.matrix=previous;
        RefreshLookMode();
    }

    void DrawStress(int san) {
        if(!stressVignette) {
            const int edge=64;
            stressVignette=new Texture2D(edge,edge,TextureFormat.RGBA32,false);
            var pixels=new Color32[edge*edge];
            for(int y=0;y<edge;y++) for(int x=0;x<edge;x++) {
                float dx=(2f*x/(edge-1))-1f,dy=(2f*y/(edge-1))-1f;
                byte alpha=(byte)(243*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.48f,1.15f,dx*dx+dy*dy)));
                pixels[y*edge+x]=new Color32(34,9,13,alpha);
            }
            stressVignette.SetPixels32(pixels);
            stressVignette.Apply(false,true);
        }
        Color previous=GUI.color;
        GUI.color=new Color(1f,1f,1f,(1f-san/35f)*.62f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),stressVignette,ScaleMode.StretchToFill,true);
        GUI.color=previous;
    }

    void DrawMap(Rect viewport) {
        const int step=19;
        float left=viewport.xMax-24f-299f,top=viewport.yMin+24f;
        Fill(new Rect(left,top,299,198),Panel);
        float gridX=left+15f,gridY=top+14f;
        for(int y=0;y<StationLayout.H;y++) {
            for(int x=0;x<StationLayout.W;x++) {
                int tile=StationLayout.Id(x,y,mapFloor);
                int record=Array.IndexOf(layout.Relays,tile);
                Color color=layout.Open(tile)?new Color32(54,75,73,255):new Color32(14,24,26,255);
                if(record>=0) color=recovered[record]?
                    Color.Lerp(Station3D.LandmarkColors[record],color,.68f):Station3D.LandmarkColors[record];
                bool console=tile==StationLayout.SecurityConsole;
                if(console) color=new Color32(103,158,201,255);
                var cell=new Rect(gridX+x*step,gridY+y*step,17,17);
                if(tile==position) Fill(new Rect(cell.x-1,cell.y-1,19,19),Mint);
                Fill(cell,color);
                if(record>=0 || console) hud.DrawMapMarker(cell,record,record>=0 && recovered[record]?TextColor:Panel);
                int landing=StationLayout.StairDestination(tile);
                if(landing>=0) {
                    Rect marker=console?new Rect(cell.x+9,cell.y-3,13,13):cell;
                    hud.DrawStairMarker(marker,landing>tile,TextColor);
                }
            }
        }
        Color amber=new Color32(246,191,94,255);
        Color pathColor=route.Rescue?new Color32(251,121,102,255):route.Backtracking?StationHud.RetreatLight:
            route.Personal?new Color32(109,230,226,255):amber;
        for(int n=0;n<route.Count;n++) {
            int tile=route[n];
            if(StationLayout.Floor(tile)!=mapFloor) continue;
            float x=gridX+StationLayout.X(tile)*step+8.5f,y=gridY+StationLayout.Y(tile)*step+8.5f;
            if(n+1<route.Count && StationLayout.Floor(route[n+1])==mapFloor) {
                int dx=StationLayout.X(route[n+1])-StationLayout.X(tile);
                int dy=StationLayout.Y(route[n+1])-StationLayout.Y(tile);
                float pulse=Mathf.Repeat(Time.unscaledTime*1.6f,1);
                Fill(new Rect(x+dx*9.5f-(dx==0?1:9.5f),y+dy*9.5f-(dy==0?1:9.5f),
                    dx==0?2:19,dy==0?2:19),Color.Lerp(pathColor,Panel,.32f));
                Fill(new Rect(x+dx*step*pulse-2,y+dy*step*pulse-2,4,4),pathColor);
            } else {
                Fill(new Rect(x-8,y-8,16,2),pathColor);
                Fill(new Rect(x-8,y+6,16,2),pathColor);
            }
        }
        if(session.Match.markUntil!=0) {
            int marked=session.Match.markTile;
            int level=StationLayout.Floor(marked);
            if(level==mapFloor)
                hud.Mark(new Rect(gridX+StationLayout.X(marked)*step-3,gridY+StationLayout.Y(marked)*step-4,23,23),true);
            Fill(new Rect(left+289,top+29+(6-level)*142f/7,4,9),amber);
        }
        int avoid=session.Match.Caution;
        if(avoid>=0) {
            int level=StationLayout.Floor(avoid);
            if(level==mapFloor)
                CrossOut(gridX+StationLayout.X(avoid)*step+8.5f,gridY+StationLayout.Y(avoid)*step+8.5f,1);
            Fill(new Rect(left+282,top+29+(6-level)*142f/7,5,11),CautionInk);
        }
        foreach(var player in session.Roster) {
            if(StationLayout.Floor(player.tile)!=mapFloor) continue;
            float x=gridX+StationLayout.X(player.tile)*step,y=gridY+StationLayout.Y(player.tile)*step;
            int slot=StationCrew.Index(player,session.Roster,out int group);
            if(group>1) {
                // Eight lamps around the cell, leaving the centre clear for the distress cross.
                float a=slot*2*Mathf.PI/group;
                x+=Mathf.Cos(a)*7;
                y+=Mathf.Sin(a)*7;
            }
            Fill(new Rect(x+5,y+5,7,7),Panel);
            Fill(new Rect(x+6,y+6,5,5),StationCrew.Ink(player));
        }
        foreach(var player in session.Roster) {
            if(player.condition?.lost!=true || StationLayout.Floor(player.tile)!=mapFloor) continue;
            float x=gridX+StationLayout.X(player.tile)*step,y=gridY+StationLayout.Y(player.tile)*step;
            hud.DistressMarker(new Rect(x+2,y+2,13,13));
            if(player.condition.aid>0) Fill(new Rect(x,y+15,.17f*player.condition.aid,2),Mint);
        }
        if(StationLayout.Floor(position)==mapFloor) {
            var dir=station.Direction(1,0);
            float x=gridX+StationLayout.X(position)*step+8.5f,y=gridY+StationLayout.Y(position)*step+8.5f;
            for(int n=0;n<4;n++) {
                int w=dir.x==0?7-2*n:2,h=dir.x==0?2:7-2*n;
                Fill(new Rect(x+dir.x*(6+n)-w*.5f,y+dir.y*(6+n)-h*.5f,w,h),Color.white);
            }
        }
        hud.DrawMapFloors(new Rect(left+269f,top+29f,17,142),mapFloor,StationLayout.Floor(position),session.Roster);
        if(Lost)return;
        Fill(new Rect(left,top+201,299,38),Panel);
        for(int i=0;i<4;i++){
            float x=left+i*74f;
            bool spent=i<3 && recovered[i];
            Color ink=i==3?new Color32(141,189,236,255):Station3D.LandmarkColors[i];
            if(spent) ink=Color.Lerp(ink,Panel,.72f);
            hud.DrawMapMarker(new Rect(x+13,top+208,23,23),i==3?-1:i,ink);
            for(int j=0;j<=i;j++) Fill(new Rect(x+41+5*j,top+216,3,8),ink);
            if(i==route.Choice) {
                Fill(new Rect(x+6,top+234,62,3),Mint);
                int layer=StationLayout.Floor(i==3?StationLayout.SecurityConsole:layout.Relays[i]);
                Fill(new Rect(left+258,top+29+(6-layer)*142f/7,4,9),Mint);
            }
        }
    }
}
}
