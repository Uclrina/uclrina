using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace ShiftInspection {
[DefaultExecutionOrder(100)]
public class ShiftRun:MonoBehaviour {
    ArtWalkthrough app;
    StationSession session;
    UnityEngine.UIElements.IMGUIContainer overlay;
    RenderTexture surface;
    bool rendering;
    Action drawGame,renderPanel;
    Action<Event> repaint;
    Event paint;
    Vector2 testMouse;
    // Hidden players can skip the OS swap chain. Render the game's own OnGUI
    // into a private UI Toolkit target on the same frame as the camera sample.
    void PaintOverlay(){
        if(!surface){
            surface=new RenderTexture(Screen.width,Screen.height,24);
            surface.Create();
            var settings=ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>();
            settings.targetTexture=surface;
            settings.clearColor=true;
            var doc=gameObject.AddComponent<UnityEngine.UIElements.UIDocument>();
            doc.panelSettings=settings;
            drawGame=(Action)app.GetType().GetMethod("OnGUI",Flags).CreateDelegate(typeof(Action),app);
            overlay=new UnityEngine.UIElements.IMGUIContainer(()=>{
                if(!rendering)return;
                if(!Event.current.isMouse){drawGame();return;}
                // IMGUI clips reset the batch cursor to screen (0,0). Offset
                // the outer menu only, preserving nested panel transforms.
                float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                var offset=new Vector2((Screen.width-1280*scale)*.5f,(Screen.height-720*scale)*.5f);
                if(role=="guide" && View!=null) {
                    var previous=GUI.matrix;
                    GUI.matrix=Matrix4x4.TRS(offset-testMouse,Quaternion.identity,new Vector3(scale,scale,1));
                    Do(app,"DrawDeskPlan",new Rect(0,0,1280,720));
                    GUI.matrix=previous;
                    return;
                }
                Get<StationMultiplayerMenu>(app,"multiplayerMenu").Draw(session,Get<Font>(app,"font"),
                    Get<Font>(app,"monitorFont"),scale,offset-testMouse);
            });
            overlay.style.flexGrow=1;
            doc.rootVisualElement.Add(overlay);
        }
        if(renderPanel==null){
            var panel=overlay.panel;
            repaint=(Action<Event>)panel.GetType().GetMethod("Repaint",Flags,null,new[]{typeof(Event)},null).CreateDelegate(typeof(Action<Event>),panel);
            renderPanel=(Action)panel.GetType().GetMethod("Render",Flags,null,Type.EmptyTypes,null).CreateDelegate(typeof(Action),panel);
            paint=new Event();
        }
        rendering=true;
        try{
            paint.type=EventType.Repaint;
            overlay.MarkDirtyRepaint();
            repaint(paint);
            renderPanel();
        }finally{rendering=false;}
    }
    void CaptureOverlay(string name){
        PaintOverlay();
        var last=RenderTexture.active;
        RenderTexture.active=surface;
        var frame=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);
        frame.Apply();
        File.WriteAllBytes(Path.Combine(dir,role+"-"+round+"-"+name+"-ui.jpg"),frame.EncodeToJPG(95));
        Destroy(frame);
        RenderTexture.active=last;
    }
    string dir,role;
    bool running,calibration;
    bool wayfinding;
    bool profile;
    readonly FrameTiming[] timings=new FrameTiming[1];
    int eyeFrames,monitorFrames;
    readonly List<Vector4> metrics=new List<Vector4>(48000);
    void CountCamera(Camera cam){
        if(View==null)return;
        if(cam.targetTexture==View.EyeVideo)eyeFrames++;
        if(cam.targetTexture==View.SecurityVideo)monitorFrames++;
    }
    void OnDestroy(){Camera.onPostRender-=CountCamera;EndRecording();}
    // Optional two-client evidence. Each client records its own Unity audio
    // and timestamps. Neither client drives the other's camera or clock.
    BinaryWriter mix;
    StreamWriter timestamps;
    Texture2D still;
    int recorded;
    void BeginRecording(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-witness")<0)return;
        if(!FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
        Time.captureFramerate=30;
        if(!AudioRenderer.Start())throw new Exception("Mixer capture unavailable");
        still=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        mix=new BinaryWriter(File.Create(Path.Combine(dir,role+".pcm")));
        timestamps=new StreamWriter(Path.Combine(dir,role+".csv"));
    }
    void RecordFrame(){
        if(session.Roster.Length==2)MeasureLamp();
        long utc=DateTime.UtcNow.Ticks;
        var last=RenderTexture.active;
        try{
            RenderTexture.active=surface;
            still.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0,false);
            File.WriteAllBytes(Path.Combine(dir,$"{role}_{recorded:D4}.jpg"),still.EncodeToJPG(92));
        }finally{RenderTexture.active=last;}
        int count=AudioRenderer.GetSampleCountForCaptureFrame();
        timestamps.WriteLine($"{recorded++},{utc},{mix.BaseStream.Position/8},{session.Match.watch.tick}");
        if(count>0){
            using var data=new Unity.Collections.NativeArray<float>(2*count,Unity.Collections.Allocator.Temp);
            if(!AudioRenderer.Render(data))throw new Exception("No mixer output");
            for(int i=0;i<data.Length;i++)mix.Write(data[i]);
        }
    }
    void EndRecording(){
        if(mix==null)return;
        AudioRenderer.Stop();
        timestamps.Dispose();mix.Dispose();mix=null;
        Time.captureFramerate=0;
        Destroy(still);
        Debug.Log($"WITNESS frames={recorded} rate={AudioSettings.outputSampleRate}");
    }
    void Report(){
        if(Application.isBatchMode && running && eyeFrames+monitorFrames<metrics.Count*.98)
            throw new Exception("Camera missing from frame profile");
        using(var output=new StreamWriter(Path.Combine(dir,role+"-frames.csv"))){
            output.WriteLine("interval,main,render,gpu");
            foreach(var m in metrics)output.WriteLine(FormattableString.Invariant($"{m.x:F5},{m.y:F5},{m.z:F5},{m.w:F5}"));
        }
        Debug.Log($"PROFILE samples={metrics.Count} eye={eyeFrames} monitor={monitorFrames} bytes={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()}");
    }
    // A batch player has no swap chain. Explicitly draw the enabled camera
    // and game's own HUD every frame, not just on screenshot requests.
    int patrolTile=-1,patrolFrom=-1,listenerTile=-1;
    void LateUpdate(){
        if(running && View!=null && session.Match?.shadow!=null && Me!=null) {
            var patrol=session.Match.shadow;
            if(patrol.tile!=patrolTile || patrol.fromTile!=patrolFrom || Me.tile!=listenerTile) {
                patrolTile=patrol.tile;
                patrolFrom=patrol.fromTile;
                listenerTile=Me.tile;
                var hit=session.Layout.ShadowReach(listenerTile,patrolTile,patrolFrom);
                bool expected=hit.distance>=0 && !StationLayout.IsShelter(listenerTile) && !Get<bool>(app,"viewSecurity");
                bool heard=Get<bool>(View,"shadowNearby");
                if(heard!=expected)throw new Exception("Patrol proximity diverged");
                if(heard)Debug.Log($"PATROL {role} listener={listenerTile} from={patrolFrom} to={patrolTile} via={hit.via} distance={hit.distance}");
            }
        }
        if(entryTiming) {
            double now=Time.realtimeSinceStartupAsDouble;
            if(session.Phase==StationSessionPhase.Playing && startedAt==0)startedAt=EntryClock.frameStart;
            if(View!=null) {
                Get<Camera>(View,"eye").Render();
                if(firstImage==0) firstImage=Time.realtimeSinceStartupAsDouble;
            }
            double rendered=Time.realtimeSinceStartupAsDouble;
            PaintOverlay();
            double end=Time.realtimeSinceStartupAsDouble;
            Debug.Log(FormattableString.Invariant($"ENTRY {Time.frameCount} {session.Phase} {(View==null?0:1)} {1000*Time.unscaledDeltaTime:F3} {(now-EntryClock.frameStart)*1000:F3} {(rendered-now)*1000:F3} {(end-rendered)*1000:F3}"));
            return;
        }
        if((!profile && mix==null) || !running || !Application.isBatchMode || View==null)return;
        Get<Camera>(View,Get<bool>(app,"viewSecurity")?"cctv":"eye").Render();
        PaintOverlay();
        if(mix!=null)RecordFrame();
    }
    static void Flag(object target,string key,bool on)=>target.GetType().GetField(key,Flags).SetValue(target,on);
    IEnumerator CheckSettings(){
        var menu=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
        var settings=menu.Preferences;
        Flag(app,"pauseMenu",true);
        yield return Shot("session");
        Flag(menu,"confirmExit",true);
        yield return Shot("confirm");
        menu.ResetPanels();
        Flag(menu,"preferencesOpen",true);
        int[] sizes={540,720,1080};
        var eye=View.EyeVideo;
        var feed=View.SecurityVideo;
        int Owned()=>Array.FindAll(Resources.FindObjectsOfTypeAll<RenderTexture>(),
            rt=>rt.name==eye.name || rt.name==feed.name).Length;
        int initial=Owned();
        for(int pass=0;pass<2;pass++){
            for(int i=0;i<3;i++){
                settings.Set(StationPreferences.Setting.Detail,i+1,false);
                settings.Set(StationPreferences.Setting.Bob,i,false);
                yield return new WaitForSecondsRealtime(.35f);
                var rt=View.EyeVideo;
                if(rt!=eye || feed!=View.SecurityVideo || !rt.IsCreated() || Owned()!=2 ||
                   rt.height!=sizes[i] || rt.width!=sizes[i]/9*16 || View.CameraBob!=.5f*i ||
                   View.SecurityVideo.width!=960 || Get<Camera>(View,"eye").targetTexture!=rt)throw new Exception("Display mismatch");
                Debug.Log($"RESIZE {pass} {rt.width}x{rt.height} bob={View.CameraBob}");
                if(pass==0)yield return Shot("detail"+sizes[i]);
            }
        }
        int final=Owned();
        if(final!=initial || initial!=2)throw new Exception($"Render targets {initial} -> {final}");
        settings.Set(StationPreferences.Setting.Detail,0,false);
        yield return new WaitForSecondsRealtime(.36f);
        Debug.Log($"AUTO window={Screen.width}x{Screen.height} eye={View.EyeVideo.width}x{View.EyeVideo.height} targets={initial}->{final}");
        menu.ResetPanels();
        Flag(app,"pauseMenu",false);
    }
    StationRoute Guide=>Get<StationRoute>(app,"route");
    void Map(bool show)=>app.GetType().GetField("showMap",Flags).SetValue(app,show);
    int previousSeed;
    float deadline=540f;
    readonly List<float> frames=new List<float>();
    int round;
    [RuntimeInitializeOnLoadMethod]
    static void Boot()=>new GameObject("QA").AddComponent<ShiftRun>();
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static T Get<T>(object obj,string field)=>(T)obj.GetType().GetField(field,Flags).GetValue(obj);
    static void Do(object obj,string method,params object[] args)=>obj.GetType().GetMethod(method,Flags).Invoke(obj,args);
    Station3D View=>Get<Station3D>(app,"station");
    StationPlayer Me=>session.LocalPlayer;
    StationPlayer Other=>Array.Find(session.Roster,p=>p.id!=session.LocalId);
    string Arg(string key){var a=Environment.GetCommandLineArgs();return a[Array.IndexOf(a,key)+1];}
    void Update(){
        if(Time.realtimeSinceStartup>deadline) { Debug.LogError("QA timeout");Application.Quit(7); }
        if(running && session.Phase==StationSessionPhase.Offline) { Debug.LogError("QA disconnected "+session.Notice);Application.Quit(8); }
        if(running && View!=null) frames.Add(Time.unscaledDeltaTime*1000f);
        if(profile && running && View!=null){
            FrameTimingManager.CaptureFrameTimings();
            bool available=FrameTimingManager.GetLatestTimings(1,timings)>0;
            FrameTiming t=available?timings[0]:default;
            metrics.Add(new Vector4(Time.unscaledDeltaTime*1000f,(float)t.cpuMainThreadFrameTime,(float)t.cpuRenderThreadFrameTime,(float)t.gpuFrameTime));
        }
    }
    IEnumerator Shot(string name){
        if(View!=null) {
            var camera=Get<Camera>(View,Get<bool>(app,"viewSecurity")?"cctv":"eye");
            camera.Render();
        }
        yield return new WaitForEndOfFrame();
        if(calibration || wayfinding) CaptureOverlay(name);
        if(View!=null){
            RenderTexture last=RenderTexture.active;
            var rt=Get<bool>(app,"viewSecurity")?View.SecurityVideo:View.EyeVideo;
            RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(dir,role+"-"+name+"-feed.jpg"),image.EncodeToJPG(95));
            Destroy(image); RenderTexture.active=last;
        }
        Debug.Log("QA "+role+" "+name+" t="+Time.realtimeSinceStartup);
    }
    IEnumerator Start(){
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=30;
        calibration=Array.IndexOf(Environment.GetCommandLineArgs(),"-calibration")>=0;
        wayfinding=Array.IndexOf(Environment.GetCommandLineArgs(),"-wayfinding")>=0;
        profile=Array.IndexOf(Environment.GetCommandLineArgs(),"-profileShift")>=0;
        role=Arg("-operator");dir=Arg("-evidence");
        if(profile){
            if(role=="A")Application.targetFrameRate=-1;
            Camera.onPostRender+=CountCamera;
        }
        app=FindAnyObjectByType<ArtWalkthrough>();
        session=Get<StationSession>(app,"session");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-entry")>=0){
            gameObject.AddComponent<EntryClock>();
            yield return EntryTrial();
            yield break;
        }
        yield return new WaitForSeconds(.55f);
        yield return Shot("join");
        if(role=="meet"){
            yield return Meet();
            yield break;
        }
        if(role=="practice") {
            yield return Practice();
            yield break;
        }
        if(role=="owner" || role=="guest"){
            yield return Reconnect();
            yield break;
        }
        if(profile){
            var menu=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
            Flag(menu,"preferencesOpen",true);
            yield return Shot("options");
            menu.ResetPanels();
        }
        if(role=="host"){
            var host=Get<StationMultiplayerMenu>(app,"multiplayerMenu").Host;
            host.Start(session,"127.0.0.1",Arg("-tcp"),"房主",Time.realtimeSinceStartupAsDouble);
            yield return new WaitForSeconds(2.8f);
            yield return Shot("host");
            bool ok=session.Phase==StationSessionPhase.Lobby;
            session.Disconnect();yield return new WaitForSeconds(.6f);
            Debug.Log("QA HOST "+ok+" disposed="+!host.Active);
            Application.Quit(ok?0:1);yield break;
        }
        session.Join("127.0.0.1",Arg("-tcp"),"夜班"+role,Time.realtimeSinceStartupAsDouble);
        if(role=="guide" || role=="walker"){
            yield return CautionTrial();
            yield break;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wireTest")>=0) {
            yield return WireTrial(int.Parse(Arg("-seats")));
            yield break;
        }
        if(role=="lookout" || role=="caller"){
            yield return CueTrial();
            yield break;
        }
        if(role=="desk" || role=="field"){
            yield return WatchTrial();
            yield break;
        }
        if(int.TryParse(role,out int seat)){
            yield return Rotate(seat,int.Parse(Arg("-seats")));
            yield break;
        }
        running=true;
        while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length<2)yield return null;
        if(!session.CanVolunteer)throw new Exception("No desk sign-up support");
        if(role=="A")Tap(1080,216);
        while(!Array.Exists(session.Roster,p=>p.volunteer))yield return null;
        if(Me.volunteer!=(role=="A") || Me.ready)throw new Exception("Invalid desk sign-up");
        yield return Shot("lobby");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-lobbyPractice")>=0) {
            var menu=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
            Tap(468,646);
            Tap(486,116);
            Tap(1035,518);
            yield return Shot("lobbyPractice");
            if(!menu.Practicing || !Get<StationTaskPanel>(menu,"practice").Linked || Me.ready ||
                session.Match!=null || session.Phase!=StationSessionPhase.Lobby)throw new Exception("Practice in lobby");
            Tap(1122,54);
            if(menu.Practicing || Me.ready)throw new Exception("Practice changed ready");
            Debug.Log("LOBBY PRACTICE PASS");
        }
        for(round=0;round<2;round++){
            session.Send(new StationMessage{type="ready",ready=true});
            while(session.Phase!=StationSessionPhase.Playing || View==null)yield return null;
            Debug.Log("QA START "+session.Match.seed+" role "+role);
            if(session.PreviousResult!=null)throw new Exception("Old journal still open");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-voiceCheck")>=0)
                yield return CheckVoice(role=="A"?0:1,2);
            yield return new WaitForSeconds(.38f);
            if(profile && round==0)yield return CheckSettings();
            yield return Shot("start"+round);
            if(round==0) yield return Distress();
            else yield return Return();
            while(session.Match!=null && !session.Match.Finished)yield return null;
            if(session.Match==null || (round==0)!=session.Match.failed){Debug.LogError("QA wrong result");Application.Quit(2);yield break;}
            if(session.VoiceMode!=0 || session.Listeners!=0)throw new Exception("Report kept voice settings");
            Debug.Log($"REPORT {round} failed={session.Match.failed} rescues={session.Match.rescues} voice={session.VoiceMode}");
            CheckJournal();
            yield return new WaitForSeconds(.28f);
            yield return Shot(round==0?"loss":"win");
            while(session.Phase!=StationSessionPhase.Lobby)yield return null;
            yield return Shot("reset"+round);
            var book=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
            Tap(621,643);
            if(!Get<bool>(book,"journalOpen") || session.PreviousResult==null ||
                Array.Exists(session.Roster,p=>p.volunteer))throw new Exception("Cannot review last shift");
            yield return Shot("journal"+round);
            Tap(1022,360+(303+42*session.PreviousResult.shiftSize)*.5f-48);
            if(Get<bool>(book,"journalOpen"))throw new Exception("Cannot close journal");
        }
        if(profile)Report();
        frames.Sort();
        Debug.Log("QA COMPLETE frames="+frames.Count+" median_ms="+frames[frames.Count/2]+" p95_ms="+frames[frames.Count*95/100]+" p99_ms="+frames[frames.Count*99/100]);
        yield return new WaitForSeconds(.6f);
        Application.Quit();
    }

    // A real bundled server is started by the owner. Local files only
    // synchronize test clients before dialing and after deliberate departures.
    IEnumerator Meet(){
        var menu=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
        void Check(bool ok,string why){if(!ok)throw new Exception(why);}
        void Set(string id,object value)=>menu.GetType().GetField(id,Flags).SetValue(menu,value);
        Check(menu.Host.Available,"Missing runtime");
        Do(menu,"Paste",session,"[::1]:12023");
        Check(Get<string>(menu,"port")=="12023" && Get<string>(menu,"address")=="::1","IPv6 invitation");
        Do(menu,"Paste",session,"127.0.0.1:77777");
        Check(Get<string>(menu,"port")=="12023" && Get<string>(menu,"entryNote").Length>0,"Bad invitation overwrote fields");
        yield return Shot("bad");
        Do(menu,"Paste",session,"127.0.0.1:"+Arg("-tcp"));
        Tap(1040,185);
        Check(Get<bool>(menu,"creating"),"Missing host panel");
        var pending=Get<System.Threading.Tasks.Task<string[]>>(menu,"candidates");
        while(!pending.IsCompleted)yield return null;
        Check(!pending.IsFaulted && Array.TrueForAll(pending.Result,x=>StationAddress.PrivateV4(System.Net.IPAddress.Parse(x))),"Interface list");
        Debug.Log("LOCAL CANDIDATES "+pending.Result.Length);
        // Exercise multi-homing without binding the server to an external device.
        Set("candidates",System.Threading.Tasks.Task.FromResult(new[]{"192.168.20.17","10.1.1.7"}));
        Tap(953,242);
        Check(Get<string>(menu,"bindAddress")=="192.168.20.17","LAN selection");
        yield return Shot("example");
        Tap(953,242);
        Check(Get<string>(menu,"bindAddress")=="10.1.1.7","Second LAN selection");
        Tap(812,242);
        Set("bindPort",Arg("-tcp"));
        yield return Shot("local");
        Tap(933,543);
        float deadline=Time.realtimeSinceStartup+14;
        while(session.Phase!=StationSessionPhase.Lobby && Time.realtimeSinceStartup<deadline)yield return null;
        Check(menu.Host.Active && session.Phase==StationSessionPhase.Lobby,"Failed host "+session.Notice);
        using var guest=new StationSession();
        guest.Join(session.Endpoint,"1","访客",Time.realtimeSinceStartupAsDouble);
        while((guest.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=2) && Time.realtimeSinceStartup<deadline) {
            guest.Tick(Time.realtimeSinceStartupAsDouble);
            yield return null;
        }
        Check(guest.Phase==StationSessionPhase.Lobby && session.Roster.Length==2 && guest.Endpoint==session.Endpoint,"Guest endpoint");
        yield return Shot("connected");
        Tap(1073,560);
        yield return Shot("close");
        Tap(490,420);
        Check(!Get<bool>(menu,"closingRoom") && session.Roster.Length==2 && menu.Host.Active,"Accidental close");
        Tap(1073,560);
        Tap(803,420);
        while(guest.Phase!=StationSessionPhase.Offline && Time.realtimeSinceStartup<deadline) {
            guest.Tick(Time.realtimeSinceStartupAsDouble);
            yield return null;
        }
        Check(session.Phase==StationSessionPhase.Offline && !menu.Host.Active && guest.Phase==StationSessionPhase.Offline,"Room retained");
        Tap(831,185);
        Check(!Get<bool>(menu,"creating") && Get<string>(menu,"port")==Arg("-tcp"),"Join state lost");
        Debug.Log("MEET PASS");
        Application.Quit();
    }

    void Tap(float x,float y) {
        PaintOverlay();
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        var mouse=new Vector2(Screen.width*.5f+(x-640)*scale,Screen.height*.5f+(y-360)*scale);
        testMouse=new Vector2(Mathf.Round(mouse.x),Mathf.Round(mouse.y));
        var handler=overlay.GetType().GetMethod("HandleIMGUIEvent",Flags,null,new[]{typeof(Event),typeof(bool)},null);
        if(handler==null){
            foreach(var m in overlay.GetType().GetMethods(Flags))if(m.Name.Contains("IMGUIEvent"))Debug.Log("API "+m);
            throw new Exception("No IMGUI event handler");
        }
        rendering=true;
        try {
            foreach(var kind in new[]{EventType.MouseDown,EventType.MouseUp}) {
                var sample=new Event{type=kind,mousePosition=mouse,button=0,clickCount=1,displayIndex=0};
                bool used=(bool)handler.Invoke(overlay,new object[]{sample,true});
                if(!used)Debug.Log($"PRACTICE ignored {kind} {mouse}");
            }
        } finally {rendering=false;}
    }
    IEnumerator Practice(){
        yield return null;
        yield return new WaitForSecondsRealtime(.24f);
        PaintOverlay();
        var menu=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
        var panel=Get<StationTaskPanel>(menu,"practice");
        void Check(bool valid,string message){if(!valid)throw new Exception(message);}
        void Face(float x,float y)=>Tap(48+.89f*x,171+.89f*y);
        Tap(468,646);
        yield return null;
        Check(menu.Practicing && panel.Index==0,"Missing practice entrance");
        Face(388,462);
        yield return Shot("wrong");
        Check(!panel.Completed,"Unbalanced current accepted");
        Tap(1038,589);
        Tap(1020,523);
        Check(panel.Linked && !panel.Completed,"Cannot link practice");
        var minimum=Get<int[]>(panel,"minimum");
        for(int i=0;i<3;i++)for(int n=0;n<=minimum[i];n++)Face(184+204*i,145);
        yield return Shot("balanced");
        Face(388,462);
        yield return null;
        Check(panel.Completed && Get<int>(menu,"passed")==1,"Load practice");
        yield return Shot("saved");
        Tap(1038,524);
        Check(panel.Index==1 && !panel.Linked,"Next page must reset link");
        Tap(1020,523);
        Check(panel.Linked,"Pump link");
        for(int j=0;j<120 && !panel.Completed;j++){
            bool low=Get<float>(panel,"pressure")<Get<int>(panel,"minimumPressure")+6;
            Do(panel,"RegulatePressure",.066f,low,false);
            if(j==36)yield return Shot("pump");
            yield return null;
        }
        Check(panel.Completed && Get<int>(menu,"passed")==3,"Pump practice");
        Tap(1038,524);
        Check(panel.Index==2 && !panel.Linked,"Missing relay");
        Face(450,449);
        Do(panel,"AdvanceRelay",4.75f);
        var sequence=Get<int[]>(panel,"relaySequence");
        Face(177+182*((sequence[0]+1)%4),286);
        yield return Shot("fault");
        Check(panel.PracticeHint.Contains("重播"),"Wrong sequence");
        Face(450,449);
        Tap(1020,523);
        yield return new WaitForSecondsRealtime(4.5f);
        yield return Shot("relay");
        foreach(int key in sequence) {Face(177+182*key,286);yield return null;}
        Check(panel.Completed && Get<int>(menu,"passed")==7,"Relay practice");
        Tap(1038,524);
        for(int i=0;i<3;i++) {
            int answer=Get<int[]>(menu,"order")[i];
            Check(Get<AudioSource>(menu,"practiceSpeaker").clip!=null,"Missing cue");
            yield return Shot("quiz"+i);
            Tap(945+106*((answer+1)%3),473);
            Check(Get<bool>(menu,"wrong"),"Wrong signal accepted");
            Tap(1040,389);
            Tap(945+106*answer,473);
            Check(Get<bool>(menu,"answered"),"Correct signal missed");
            yield return Shot("answer"+answer);
            Tap(1040,580);
        }
        Check(Get<int>(menu,"passed")==15 && !menu.Practicing && !panel.Active,"Quiz state");
        Check(session.Phase==StationSessionPhase.Offline && !Get<StationTaskPanel>(app,"task").Active,"Practice leaked");
        Tap(468,646);
        Face(805,55);
        Check(!menu.Practicing,"Cannot exit instrument");
        yield return Shot("return");
        Debug.Log($"PRACTICE PASS {Screen.width}x{Screen.height} 4 tabs and offline return");
        Application.Quit();
    }
    IEnumerator Reconnect(){
        bool owner=role=="owner";
        var menu=Get<StationMultiplayerMenu>(app,"multiplayerMenu");
        int seconds=Array.IndexOf(Environment.GetCommandLineArgs(),"-soakSeconds")>=0?int.Parse(Arg("-soakSeconds")):0;
        deadline=Time.realtimeSinceStartup+seconds+120;
        for(round=0;round<3;round++){
            string ready=Path.Combine(dir,"ready"+round);
            if(owner){
                if(round!=1)menu.Host.Start(session,"127.0.0.1",Arg("-tcp"),"建房",Time.realtimeSinceStartupAsDouble);
                while(session.Phase!=StationSessionPhase.Lobby)yield return null;
                if(!menu.Host.Active)throw new Exception("No owner process");
                File.WriteAllText(ready,"Listening");
            }else{
                while(!File.Exists(ready))yield return null;
                session.Join("127.0.0.1",Arg("-tcp"),"重连",Time.realtimeSinceStartupAsDouble);
            }
            while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=2)yield return null;
            running=true;
            session.Send(new StationMessage{type="ready",ready=true});
            while(View==null || session.Phase!=StationSessionPhase.Playing)yield return null;
            if(session.Match.records!=0 || session.Match.rescues!=0 || Guide.Choice!=-1)throw new Exception("Stale session");
            Debug.Log($"REJOIN {round} seed={session.Match.seed} owner={owner} roster={session.Roster.Length}");
            yield return new WaitForSecondsRealtime(.5f);
            Flag(app,"pauseMenu",true);
            Flag(menu,"confirmExit",true);
            yield return Shot("leave");
            menu.ResetPanels();
            Flag(app,"pauseMenu",false);
            menu.ConfirmLeave(session);
            if(session.Phase!=StationSessionPhase.Playing)throw new Exception("Cancelled leave closed room");
            string done=Path.Combine(dir,"finished"+round);
            bool departing=round==0?!owner:owner;
            if(round==0 && seconds>0)yield return Soak(owner,seconds);
            CheckTargets("leaving");
            var retained=Resources.FindObjectsOfTypeAll<RenderTexture>();
            running=false;
            if(!departing)File.WriteAllText(done,"Ready to observe");
            else {
                while(!File.Exists(done))yield return null;
                Flag(menu,"confirmExit",true);
                menu.ConfirmLeave(session);
            }
            while(View!=null || session.Phase!=(owner && round==0?StationSessionPhase.Lobby:StationSessionPhase.Offline))yield return null;
            if(session.Layout!=null || session.Match!=null || menu.Host.Active!=(owner && round==0))throw new Exception("Failed teardown");
            Debug.Log($"LEFT {round} phase={session.Phase} host={menu.Host.Active} notice={session.Notice}");
            yield return Shot("out");
            yield return new WaitForSecondsRealtime(.4f);
            CheckTargets("out");
            foreach(var target in retained)
                if(target && StationTarget(target))throw new Exception("Live station texture after exit "+target.name);
        }
        if(profile)Report();
        Debug.Log("QA COMPLETE reconnect");
        Application.Quit();
    }

    static bool StationTarget(RenderTexture target)=>target.name=="Patrol depth" || target.name=="Inspection depth" ||
        target.name=="First-person feed" || target.name=="Security feed" || target.name=="Lobby analogue feed";
    string targetSummary="";
    void CheckTargets(string phase) {
        var textures=Resources.FindObjectsOfTypeAll<RenderTexture>();
        var labels=Array.ConvertAll(textures,t=>$"{t.name}#{t.GetInstanceID()}@{t.width}x{t.height}");
        Array.Sort(labels,StringComparer.Ordinal);
        var report=string.Join("|",labels);
        if(targetSummary!=report || phase=="out" || phase=="leaving")
            Debug.Log($"TARGETS {round} {phase} {report}");
        targetSummary=report;
    }
    IEnumerator Soak(bool owner,int seconds){
        int desk=StationLayout.SecurityConsole,upper=StationLayout.StairDestination(desk);
        yield return Walk(desk);
        double start=Time.realtimeSinceStartupAsDouble,next=start;
        if(owner)Do(app,"Interact");
        int laps=0;
        while(Time.realtimeSinceStartupAsDouble-start<seconds) {
            if(owner){
                Do(app,"Tune",laps%10);
                if(!Get<bool>(app,"viewSecurity") || Get<int>(app,"channel")!=laps%10)throw new Exception("Stuck channel");
                yield return new WaitForSecondsRealtime(.65f);
            }else{
                yield return Walk(upper);
                yield return Walk(desk);
                View.LookStep(-1,0);
                yield return new WaitForSecondsRealtime(.7f);
            }
            laps++;
            CheckTargets("lap-"+laps);
            double now=Time.realtimeSinceStartupAsDouble;
            if(now>=next || now-start>=seconds){
                next=now+30;
                Debug.Log($"SOAK seconds={now-start:F2} cycles={laps} allocated={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} mono={UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()} targets={Resources.FindObjectsOfTypeAll<RenderTexture>().Length} eye={eyeFrames} monitor={monitorFrames}");
            }
        }
        if(owner)Do(app,"Interact");
    }

    IEnumerator Distress(){
        if(role=="A"){
            while(session.Match.markUntil==0)yield return null;
            Debug.Log("QA RECEIVED "+session.Match.markTile);
            if(wayfinding) {
                Map(true);
                Do(app,"SetDestination",1);
                if(Guide.Personal || Guide.Target!=192)throw new Exception("Operator priority");
                View.LookStep(0,1);View.LookBy(0,14);
                yield return null; yield return Shot("marked");
                Map(false);
            }
            yield return Walk(192);
            while(!Me.condition.lost)yield return null;
            yield return Shot("lost");
            while(Me.condition.aid<20)yield return null;
            yield return Shot("contact");
            var down=Get<InspectorFieldRig>(View,"fieldRig").HeadDrop;
            if(down<.31f || down>.41f)throw new Exception("Incorrect downed eye level "+down);
            Debug.Log($"BRACE DROP {down:F3}");
        }else{
            yield return Walk(40);
            if(wayfinding){
                View.LookStep(-1,0);View.LookBy(0,14);
                yield return new WaitForSeconds(.38f);
                yield return Shot("entrance");
            }
            Do(app,"Interact");Do(app,"Tune",4);
            yield return new WaitForSeconds(.4f);
            Do(app,"MarkView");
            yield return new WaitForSeconds(.4f);
            if(session.Match.markTile!=192)throw new Exception("bad monitor marker");
            Debug.Log("QA MARK "+session.Match.markTile);
            while(Other.tile!=192)yield return null;
            yield return Shot("monitor");
            while(!Other.condition.straining && !Other.condition.lost)yield return null;
            if(Other.condition.straining){
                int floor=StationLayout.Floor(Other.tile);
                if((View.Falling(floor)&(1<<Other.badge))==0)throw new Exception("No SAN warning");
                Do(app,"FollowCrew");
                if(Get<int>(app,"channel")!=floor+3)throw new Exception("Incorrect urgent channel");
                yield return Shot("vitals");
                Debug.Log($"VITALS PASS badge={Other.badge} floor={floor+1} san={Other.condition.san}");
            }
            Do(app,"Interact");
            // A delayed movement acknowledgement can leave us next to A long
            // enough for automatic aid to finish before we reach 178. Inspect
            // the first distress signal en route, while the call is live.
            yield return Walk(178,stopAtDistress:true);
            while(!Other.condition.lost)yield return null;
            View.LookStep(1,0);
            if(wayfinding){
                Debug.Log($"DISTRESS from={Me.tile} casualty={Other.tile} target={Guide.Target} rescue={Guide.Rescue} saved={session.Match.rescues}");
                if(session.Match.rescues!=0 || !Guide.Rescue || Guide.Target!=192)throw new Exception("Rescue priority");
                Map(true);
                yield return null;
                yield return Shot("emergency");
                Map(false);
            }
            yield return Shot("locator");
            yield return Walk(179);
            View.LookStep(0,1);View.LookBy(0,9);
            yield return new WaitForSeconds(.25f);
            yield return Shot("aid");
        }
        while(session.Match.rescues==0)yield return null;
        yield return Shot("saved");
        if(role=="A") {
            if(Me.condition.grace<22)throw new Exception("No recovery window");
            yield return new WaitForSeconds(.83f);
            if(Get<InspectorFieldRig>(View,"fieldRig").HeadDrop>.001f)throw new Exception("Still crouching");
            yield return Shot("upright");
            while(Me.condition.grace>5)yield return null;
            if(Me.condition.grace==0 || Me.condition.straining)throw new Exception("Missing last grace lamp");
            yield return Shot("lastLamp");
            while(Me.condition.grace>0)yield return null;
            Debug.Log($"BRACE RETURN san={Me.condition.san} straining={Me.condition.straining}");
            yield return Shot("exposed");
        } else if(Me.condition.grace!=0)throw new Exception("Helper received protection");
        if(role=="B")yield return Walk(178);
    }
    IEnumerator Rotate(int seat,int seats) {
        running=true;
        for(round=0;round<3;round++){
            while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=seats) yield return null;
            session.Send(new StationMessage{type="ready",ready=true});
            while(session.Phase!=StationSessionPhase.Playing || View==null)yield return null;
            if((calibration?session.Match.seed==previousSeed:session.Match.seed!=317493) ||
                session.Match.records!=0 || session.Match.rescues!=0 ||
                Array.Exists(session.Roster,p=>p.link!=0 || p.panel!=0 || p.reading!=0))
                throw new Exception("unclean reset");
            previousSeed=session.Match.seed;
            Debug.Log($"PLAN {round} seed={previousSeed} targets="+string.Join(",",session.Layout.Relays));
            var colors=new HashSet<int>();
            foreach(var person in session.Roster) if(person.badge==0 || !colors.Add(person.badge))throw new Exception("badge");
            int job=(seat+round)%seats;
            Debug.Log($"SHIFT BEGIN {round} seat={seat} job={job} roster={session.Roster.Length}");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-voiceCheck")>=0)
                yield return CheckVoice(seat,seats);
            yield return new WaitForSeconds(.5f);
            if(calibration && job==0) {
                yield return Supervise();
            } else if(job==0){
                yield return Walk(40);
                Do(app,"Interact");Do(app,"Tune",4);
                yield return new WaitForSeconds(.3f);
                Do(app,"MarkView");
                while(session.Match.markTile!=192)yield return null;
                if(seats==8){
                    while(!System.Array.Exists(session.Roster,p=>p.condition.lost))yield return null;
                    yield return Shot("signal"+round);
                    while(session.Match.rescues==0)yield return null;
                }
                for(int i=0;i<3;i++){
                    Do(app,"Tune",i);
                    while((session.Match.records&(1<<i))==0)yield return null;
                    yield return Shot("view"+round+i);
                }
                yield return CloseDesk();
            } else if(job<=3) {
                if(seats==2)for(int i=0;i<3;i++)yield return Repair(i);
                else yield return Repair(job-1);
                if(homeTrial && round!=1)yield return Walk(27);
            } else if(job==4) {
                yield return Walk(192);
                while(!Me.condition.lost)yield return null;
                while(Me.condition.lost)yield return null;
                yield return Walk(27);
            } else if(job==5) {
                yield return Walk(27);
                while(!System.Array.Exists(session.Roster,p=>p.condition.lost))yield return null;
                yield return Walk(179);
                while(!System.Array.Exists(session.Roster,p=>p.condition.aid>10))yield return null;
                View.LookStep(0,1);View.LookBy(0,9);
                yield return new WaitForSeconds(.22f);
                yield return Shot("contact"+round);
                while(session.Match.rescues==0)yield return null;
                yield return Walk(27);
            } else {
                yield return Walk(40);
                Do(app,"Interact");Do(app,"Tune",job);
                yield return new WaitForSeconds(8);
                Do(app,"Tune",job==6?4:9);
            }
            while(session.Match!=null && !session.Match.Finished)yield return null;
            var result=session.Match;
            if(result==null || !result.submitted || result.records!=7 || (seats==8 && result.rescues==0))
                throw new Exception("missing settlement");
            Debug.Log($"SHIFT WIN {round} rescues={result.rescues} roster={session.Roster.Length} seconds={result.seconds} revision={result.revision}");
            CheckJournal();
            if(session.VoiceMode!=0 || session.Listeners!=0) throw new Exception("Voice survived report");
            while(session.Phase!=StationSessionPhase.Lobby)yield return null;
            Debug.Log($"SHIFT LOBBY {round} roster={session.Roster.Length} memory={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()}");
            yield return new WaitForSeconds(1);
        }
        Debug.Log("QA COMPLETE shifts=3");
        Application.Quit();
    }

    // Only the QA player's own TCP stream is shut down. Do not send a
    // voluntary leave, reset the session or inject a server snapshot.
    void CutLink(){
        var link=Get<StationTcpTransport>(session,"transport");
        var socket=Get<System.Net.Sockets.TcpClient>(link,"client").Client;
        socket.Shutdown(System.Net.Sockets.SocketShutdown.Both);
    }
    IEnumerator RestoreTrial(bool cut,int seats,int records,int pass) {
        var self=Me;
        var shift=session.Match.shift;
        var seed=session.Match.seed;
        int epoch=session.Interruptions;
        string marker=Path.Combine(dir,"link"+pass+role);
        session.Listen(1);
        while(!session.HasAudience)yield return null;
        yield return new WaitForSecondsRealtime(.24f);
        if(cut)CutLink();
        if(cut || seats==2) {
            while(!session.Restoring)yield return null;
            if(session.VoiceMode!=0 || View!=null || session.HeldRecords!=records)
                throw new Exception("Old voice or view active in reconnect");
            if(cut && pass==0) {
                // Force one failed dial against a closed local endpoint,
                // then restore the original endpoint for the normal retry.
                var ep=Get<System.Net.IPEndPoint>(session,"endpoint");
                int port=ep.Port;
                ep.Port=0;
                while(session.Attempts==0)yield return null;
                ep.Port=port;
            }
            yield return Shot("reconnect"+pass);
            while(session.Restoring || session.Phase!=StationSessionPhase.Playing || View==null)yield return null;
            if(session.Interruptions==epoch || session.VoiceMode!=0 || session.Listeners!=0 ||
               Get<bool>(app,"viewSecurity") || Get<StationTaskPanel>(app,"task").Active)
                throw new Exception("Resume restored transient controls");
            if(cut && pass==0 && session.Attempts<2)throw new Exception("Expected retry");
        } else {
            while(session.Match.absent==0)yield return null;
            int tick=session.Match.watch.tick;
            var channel=Get<AudioSource[]>(View,"hardwareVoices")[5];
            if(channel.clip?.name!="FoleyCarrierLost")throw new Exception("No carrier loss sound");
            yield return Shot("absent"+pass);
            while(session.Match.absent!=0)yield return null;
            if(channel.clip?.name!="FoleyCarrierBack")throw new Exception("No carrier return sound");
            Debug.Log("CARRIER PASS "+role+" monitor="+Get<bool>(app,"viewSecurity"));
            if(session.Interruptions!=epoch || session.Match.watch.tick<=tick || session.VoiceMode!=1)
                throw new Exception("Active team interrupted");
        }
        if(session.Match.shift!=shift || session.Match.seed!=seed || session.Match.records!=records ||
           Me.tile!=self.tile || Me.name!=self.name || Me.id!=self.id || Me.badge!=self.badge ||
           session.Roster.Length!=seats || session.Match.absent!=0)
            throw new Exception("Restored data mismatch");
        Debug.Log($"RESTORE PASS {role} pass={pass} cut={cut} seed={seed} tile={Me.tile} badge={Me.badge} records={records} attempts={session.Attempts}");
        // Shot manually renders in batch mode. Let LateUpdate place the
        // restored eye on the server tile before asking it to draw.
        yield return null;
        if(!View.HasArrived(Me.tile))throw new Exception("Unplaced recovery camera");
        yield return Shot("resumed"+pass);
        session.Listen(0);
        File.WriteAllText(marker,"OK");
        while(Directory.GetFiles(dir,"link"+pass+"*").Length<seats)yield return null;
    }

    void CheckJournal(){
        var match=session.Match;
        var entries=match.ledger;
        int all=0,saved=0,losses=0,links=0;
        foreach(var row in entries) {
            all|=row.boxes;
            saved+=row.assists;
            links|=row.bridges;
            if(row.lastLoss!=0)losses++;
        }
        if(entries.Length!=session.Roster.Length || all!=match.records || saved<match.rescues ||
            (match.failed && losses!=entries.Length))throw new Exception("Invalid shift ledger");
        Debug.Log($"JOURNAL PASS seats={entries.Length} records={all} assists={saved} losses={losses} links={links}");
    }
    IEnumerator WireTrial(int seats){
        deadline=50;
        running=true;
        while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=seats)yield return null;
        session.Send(new StationMessage{type="ready",ready=true});
        while(session.Phase!=StationSessionPhase.Playing || View==null)yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        if(seats==3 && role=="C") {
            yield return Walk(40);
            Do(app,"Interact");
            if(!Get<bool>(app,"viewSecurity"))throw new Exception("Monitor closed");
        }
        yield return RestoreTrial(role=="A",seats,0,0);
        if(seats==2)yield return RestoreTrial(role=="B",seats,0,1);
        yield return new WaitForSecondsRealtime(.35f);
        Debug.Log("WIRE PASS "+role);
        running=false;
        session.Disconnect();
        Application.Quit();
    }

    bool cutShift=>Array.IndexOf(Environment.GetCommandLineArgs(),"-cutShift")>=0;
    IEnumerator Return(){
        if(role=="B"){
            yield return Walk(40);
            Do(app,"Interact");
            for(int i=0;i<3;i++){
                Do(app,"Tune",i);
                while((session.Match.records&(1<<i))==0)yield return null;
                yield return Shot("check"+i);
                if(i==0 && cutShift) {
                    yield return RestoreTrial(false,2,1,0);
                    Do(app,"Interact");
                }
            }
            yield return CloseDesk();
        }else{
            for(int i=0;i<3;i++) {
                yield return Repair(i);
                if(i==0 && cutShift)yield return RestoreTrial(true,2,1,0);
            }
            if(homeTrial) {
                if(Guide.Choice!=3 || Guide.Target!=40)throw new Exception("Missing home route");
                yield return Shot("recall");
                yield return Walk(27);
            }
        }
    }

    bool homeTrial=>Array.IndexOf(Environment.GetCommandLineArgs(),"-homeTrial")>=0;
    IEnumerator CloseDesk() {
        bool early=!homeTrial || (round==1 && session.Roster.Length>2);
        if(homeTrial) {
            var field=Array.Find(session.Roster,p=>!StationCrew.Home(p));
            if(field==null)throw new Exception("Nobody left to guide");
            Do(app,"Escort",field);
            if(Get<string>(app,"escortId")!=field.id)throw new Exception("No escort");
            yield return new WaitForSeconds(.22f);
            yield return Shot("escort"+round);
            Do(app,"Tune",0);
            if(Get<string>(app,"escortId")!=null)throw new Exception("Camera stuck");
            Do(app,"Interact");
            View.LookStep(-1,0);
            View.LookBy(0,12);
            yield return new WaitForSeconds(.33f);
            Do(app,"SubmitRecords");
            for(int i=0;i<10;i++)Do(app,"HoldSeal",true,.1f);
            yield return Shot("holding"+round);
            Do(app,"HoldSeal",false,.02f);
            if(session.Match.Finished || Get<float>(app,"sealTime")!=0)throw new Exception("False seal");
            Do(app,"Interact");
            int switches=0,last=-1;
            while(!early && !StationCrew.AllHome(session.Roster)){
                string id=Get<string>(app,"escortId");
                var p=Array.Find(session.Roster,q=>q.id==id);
                if(p==null)Do(app,"Escort",Array.Find(session.Roster,q=>!StationCrew.Home(q)));
                else {
                    int ch=Get<int>(app,"channel");
                    if(ch!=3+StationLayout.Floor(p.tile))throw new Exception("Lost escort");
                    if(ch!=last) {
                        last=ch;switches++;
                        yield return new WaitForSeconds(.19f);
                        yield return Shot("tracking"+round+"-"+switches);
                    }
                }
                yield return null;
            }
            Debug.Log($"ESCORT {round} feeds={switches} early={early}");
        }
        Do(app,"Interact");
        if(homeTrial && !early){
            yield return new WaitForSeconds(.65f);
            yield return Shot("allhome"+round);
        }
        Do(app,"SubmitRecords");
        if(early)for(int i=0;i<21 && Get<float>(app,"sealTime")>0;i++)Do(app,"HoldSeal",true,.1f);
        while(!session.Match.Finished)yield return null;
        var m=session.Match;
        Debug.Log($"TALLY {round} returned={m.checkedIn}/{m.shiftSize} missing={m.missing}");
        if(homeTrial && (m.shiftSize!=session.Roster.Length || early==(m.checkedIn==m.shiftSize)))
            throw new Exception("Return count");
        yield return Shot("tally"+round);
    }

    IEnumerator CheckVoice(int seat,int seats) {
        if(!session.VoiceAvailable || session.VoiceMode!=0 || Get<StationSpeech>(app,"speech").Enabled)
            throw new Exception("Wrong default voice setting");
        Flag(app,"pauseMenu",true);
        if(round==0) yield return Shot("voiceOff");
        session.Listen(seat==0?1:2);
        int mask=0;
        foreach(var p in session.Roster) mask|=1<<p.badge;
        while(session.Listeners!=mask) yield return null;
        if(round==0) yield return Shot("voiceOn");
        Flag(app,"pauseMenu",false);
        int received=0,sent=0;
        var data=new float[CrewAudio.Samples];
        for(int i=0;i<52;i++){
            for(int j=0;j<data.Length;j++) data[j]=.14f*Mathf.Sin((i*data.Length+j)*(.082f+seat*.031f));
            if(i<45 && session.Talk(data)) sent++;
            foreach(var p in session.Roster) if(session.Speaking(p.badge,Time.realtimeSinceStartupAsDouble))
                received|=1<<p.badge;
            if(round==0 && i==24)yield return Shot("voiceBands");
            yield return new WaitForSecondsRealtime(.042f);
        }
        int peers=0;
        foreach(var p in session.Roster) if((received&(1<<p.badge))!=0) peers++;
        Debug.Log($"VOICE {round} seat={seat} peers={peers} sent={sent}");
        if((received&(1<<Me.badge))!=0 || peers!=seats-(seat==0?1:2) || (seat==0?sent!=0:sent<40))
            throw new Exception("Voice audience");
    }

    IEnumerator Supervise(){
        yield return Walk(StationLayout.SecurityConsole);
        Do(app,"Interact");
        for(int step=0;step<3;step++) {
            while(!Array.Exists(session.Roster,p=>p.panel>0))yield return null;
            var worker=Array.Find(session.Roster,p=>p.panel>0);
            int i=worker.panel-1;
            Do(app,"Tune",i);
            Do(app,"ToggleLink");
            while(Me.link!=i+1) yield return null;
            Do(app,"FollowCrew");
            if(Get<int>(app,"channel")!=i) throw new Exception("Shortcut interrupted a live panel");
            Debug.Log($"LINK PROTECTED {round} panel={i+1} suggestion={View.SuggestedChannel(i)}");
            if(step==0){
                Do(app,"Tune",i+3);
                while(Me.link!=0)yield return null;
                Do(app,"Tune",i);
                Do(app,"ToggleLink");
                while(Me.link!=i+1)yield return null;
                Debug.Log("CUT AND RELINK "+round);
            }
            Debug.Log($"LINK {round} panel={i+1} seat={worker.badge} reading={worker.reading}");
            CheckCamera(i,true);
            int changes=0,last=worker.reading;
            while((session.Match.records&(1<<i))==0){
                if(session.Match.Finished)throw new Exception("Ended before calibration");
                int current=Array.Find(session.Roster,p=>p.id==worker.id).reading;
                if(last!=current){
                    changes++;last=current;
                    if(changes==2)yield return Shot("repeat"+i);
                }
                yield return null;
            }
            if(Me.link!=0 || changes==0)throw new Exception("Link or telemetry");
            CheckCamera(i,false);
            Debug.Log($"READINGS {round} panel={i+1} changes={changes}");
        }
        yield return CloseDesk();
    }

    IEnumerator Repair(int i) {
        if(wayfinding && calibration) {
            Map(true);
            Do(app,"SetDestination",i);
            if(!Guide.Personal || Guide.Target!=session.Layout.Relays[i] || Guide.Count<2)
                throw new Exception("Missing field route");
            int next=Guide[1];
            View.SetFacing(0);
            View.LookStep(StationLayout.X(next)-StationLayout.X(Me.tile),StationLayout.Y(next)-StationLayout.Y(Me.tile));
            View.LookBy(0,13);
            Debug.Log($"GUIDE {round} choice={i} goal={Guide.Target} steps={Guide.Count-1}");
            yield return null;
            yield return Shot("route"+i);
            Map(false);
        }
        yield return Walk(session.Layout.Relays[i]);
        Do(app,"Interact");
        var task=Get<StationTaskPanel>(app,"task");
        if(!task.Active)throw new Exception("QA task not open "+i);
        if(calibration){
            while(!task.Linked)yield return null;
            yield return new WaitForSeconds(.65f);
            while(!task.Linked)yield return null;
            Debug.Log($"FIELD {round} panel={i+1} tile={Me.tile}");
        }
        yield return Shot("repair"+i);
        if(i==0){
            var min=Get<int[]>(task,"minimum");
            for(int j=0;j<3;j++){
                task.GetType().GetField("selected",Flags).SetValue(task,j);
                for(int k=0;k<=min[j];k++)Do(task,"AdjustLoad",1);
                if(calibration)yield return new WaitForSeconds(.32f);
            }
            if(calibration)yield return Shot("adjusted");
            Do(task,"RestorePower");
        }else if(i==1){
            // Step the same pressure model as the A/D controls.
            int target=Get<int>(task,"minimumPressure")+5;
            bool seen=false;
            while(task.Active && !task.Completed){
                if(calibration && !seen && Get<float>(task,"stableTime")>1){
                    yield return Shot("stable");seen=true;
                }
                Do(task,"RegulatePressure",Time.unscaledDeltaTime,Get<float>(task,"pressure")<target,false);
                yield return null;
            }
        }else{
            Do(task,"PlayRelay");
            yield return new WaitForSeconds(4.45f);
            foreach(int n in Get<int[]>(task,"relaySequence")){
                if(calibration) {
                    if(Get<int>(task,"relayEntered")==2)yield return Shot("hint");
                    yield return new WaitForSeconds(.26f);
                }
                Do(task,"EnterRelay",n);
            }
        }
        while((session.Match.records&(1<<i))==0)yield return null;
        yield return null;
        if(wayfinding && calibration && Guide.Choice!=(session.Match.records==7?3:-1))throw new Exception("Completed task still pinned");
        yield return Shot("box"+i);
    }
    bool entryTiming;
    double startedAt,firstImage;
    IEnumerator EntryTrial(){
        deadline=45;
        yield return new WaitForSecondsRealtime(.5f);
        PaintOverlay();
        float delay=int.Parse(Arg("-entry"))*.001f;
        bool cancel=role=="cancel",late=role=="late";
        session.Join("127.0.0.1",Arg("-tcp"),role,Time.realtimeSinceStartupAsDouble);
        entryTiming=true;
        if(!late){
            while(session.Phase!=StationSessionPhase.Lobby)yield return null;
            if(cancel) {
                yield return null;
                yield return new WaitForSecondsRealtime(delay);
                var scene=GameObject.Find("Residential building");
                if(!scene)throw new Exception("No partial scene to cancel");
                foreach(var camera in scene.GetComponentsInChildren<Camera>(true))
                    if(camera.enabled)throw new Exception("Lobby camera leaked");
                foreach(var source in scene.GetComponentsInChildren<AudioSource>(true))
                    if(source.isPlaying)throw new Exception("Lobby audio leaked");
                if(delay>1 && scene.GetComponentsInChildren<Camera>(true).Length<2)
                    throw new Exception("Long wait never reached prepared state");
                session.Disconnect();
                yield return new WaitForSecondsRealtime(.45f);
                if(View!=null || session.Match!=null || GameObject.Find("Residential building"))throw new Exception("Leaked preparation");
                Debug.Log("QA CANCEL PASS");
                Application.Quit();
                yield break;
            }
            while(session.Roster.Length<2)yield return null;
            yield return new WaitForSecondsRealtime(delay);
            session.Send(new StationMessage{type="ready",ready=true});
        }
        while(session.Phase!=StationSessionPhase.Playing || View==null || firstImage==0)yield return null;
        for(int i=0;i<15;i++)yield return null;
        entryTiming=false;
        if(session.Match.seed!=317493 || !View.EyeVideo.IsCreated() || !View.HasArrived(Me.tile))
            throw new Exception("Invalid initial scene");
        Debug.Log(FormattableString.Invariant($"QA ENTRY PASS {1000*(firstImage-startedAt):F3} {Me.tile} {session.Roster.Length}"));
        CaptureOverlay("arrival");
        File.WriteAllText(Path.Combine(dir,role+".ok"),"ready");
        if(!late && Array.IndexOf(Environment.GetCommandLineArgs(),"-waitLate")>=0)
            while(!File.Exists(Path.Combine(dir,"late.ok")))yield return null;
        yield return new WaitForSecondsRealtime(.3f);
        Application.Quit();
    }
    // Use the same yaw and pitch deltas as a mouse for the slower recorded run.
    IEnumerator Glance(float yaw,float pitch,int frames){
        float startYaw=Get<float>(View,"facing"),startPitch=Get<float>(View,"pitch");
        float turn=Mathf.DeltaAngle(startYaw,yaw);
        float previous=0;
        for(int i=1;i<=frames;i++){
            float t=Mathf.SmoothStep(0,1,(float)i/frames);
            View.LookBy(turn*(t-previous),(pitch-startPitch)*(t-previous));
            previous=t;
            yield return null;
        }
    }
    // Two real players share only a capture start tick; all game state comes via TCP.
    IEnumerator CautionTrial() {
        running=true;
        deadline=36;
        bool desk=role=="guide";
        while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=2)yield return null;
        session.Send(new StationMessage{type="ready",ready=true});
        while(View==null || session.Phase!=StationSessionPhase.Playing)yield return null;
        if(!session.CanCaution || session.Layout.Seed!=317493)throw new Exception("Wrong server");
        BeginRecording();
        if(desk) {
            yield return Walk(StationLayout.SecurityConsole);
            Do(app,"Interact");
            Do(app,"Tune",3);
            while(!View.Watching(0))yield return null;
            Do(app,"MarkView");
            while(session.Match.markUntil==0)yield return null;
            yield return new WaitForSecondsRealtime(mix==null?.6f:1.25f);
            Tap(48,48);
            if(!Get<bool>(app,"deskPlan"))throw new Exception("Desk plan unopened");
            Tap(191,123);
        } else {
            View.LookStep(1,0);View.LookBy(0,18);
            while(session.Match.markUntil==0)yield return null;
            Map(true);
            yield return Shot("before");
            if(mix!=null)yield return new WaitForSecondsRealtime(.8f);
            Map(false);
        }
        while(session.Match.Caution!=15)yield return null;
        int end=session.Match.cautionUntil;
        if(session.Match.markUntil==0)throw new Exception("Marker lost");
        yield return new WaitForSecondsRealtime(.35f);
        if(!desk) {
            if(Guide.Count==0)throw new Exception("Missing target");
            for(int i=0;i<Guide.Count;i++)if(Guide[i]==15)throw new Exception("Route crosses warning");
            Debug.Log($"WARNING route {Guide.Count} hold={Guide.HoldShort} goal={Guide.Target}");
            if(!Get<MeshRenderer>(View,"cautionLight").enabled)throw new Exception("No floor signal");
        }
        yield return Shot("warning");
        if(mix!=null)yield return new WaitForSecondsRealtime(.78f);
        if(!desk) { Map(true);yield return Shot("detour");Map(false); }
        if(mix!=null) {
            Map(!desk);
            yield return new WaitForSecondsRealtime(1.6f);
            Map(false);
            EndRecording();
        }
        while(session.Match.Caution>=0)yield return null;
        if(session.Match.watch.tick!=end)throw new Exception("Warning timer");
        yield return null;
        if(!desk && Get<MeshRenderer>(View,"cautionLight").enabled)throw new Exception("Sticky warning");
        yield return Shot("clear");
        if(desk){yield return new WaitForSecondsRealtime(.7f);Tap(191,123);}
        while(session.Match.Caution!=15)yield return null;
        if(desk){yield return new WaitForSecondsRealtime(.6f);Tap(191,123);}
        while(session.Match.Caution>=0)yield return null;
        if(session.Match.watch.tick>=end+40)throw new Exception("Not cancelled");
        Debug.Log($"WARNING PASS {role} expiry={end} cancelled={session.Match.watch.tick}");
        yield return new WaitForSecondsRealtime(.4f);
        Application.Quit(0);
    }

    IEnumerator CueTrial() {
        running=true;
        bool desk=role=="lookout";
        bool delayed=Array.IndexOf(Environment.GetCommandLineArgs(),"-lateReply")>=0;
        deadline=45f;
        while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=2)yield return null;
        session.Send(new StationMessage{type="ready",ready=true});
        while(View==null || session.Phase!=StationSessionPhase.Playing)yield return null;
        BeginRecording();
        yield return Walk(desk?StationLayout.SecurityConsole:15);
        if(desk) {
            Do(app,"Interact");
            while(Other.signal!=NightWatch.Call)yield return null;
            if(View.Calls(0)!=(1<<Other.badge) || View.SuggestedChannel(0)!=3)throw new Exception("Call missed");
            yield return Shot("call");
            Do(app,"FollowCrew");
            while(!View.Watching(0))yield return null;
            yield return new WaitForSecondsRealtime(delayed?1.25f:.4f);
            Do(app,"SendCue",NightWatch.Wait);
            while(Other.signal!=NightWatch.Wait)yield return null;
            yield return Shot("wait");
            yield return new WaitForSecondsRealtime(delayed?2.15f:.95f);
            Do(app,"SendCue",NightWatch.Proceed);
            while(Other.signal!=NightWatch.Proceed)yield return null;
            yield return Shot("proceed");
            if(delayed){yield return LateRescue(true);yield break;}
            while(Other.tile!=16)yield return null;
            yield return new WaitForSecondsRealtime(mix!=null?.55f:.88f);
            Do(app,"SendCue",NightWatch.Retreat);
            while(!Other.retreat)yield return null;
            if(View.ActiveCue(0)!=NightWatch.Retreat)throw new Exception("No retreat feedback");
            yield return Shot("retreat");
            while(Other.signal!=0 || Other.tile!=15)yield return null;
        } else {
            while(Other.tile!=StationLayout.SecurityConsole)yield return null;
            if(mix!=null)yield return Glance(0,8,delayed?24:15);
            else View.SetFacing(0);
            yield return new WaitForSecondsRealtime(.5f);
            Do(app,"FlashCall");
            while(Me.signal!=NightWatch.Call)yield return null;
            if(session.Match.watch.beams[0]!=0)throw new Exception("Beam crossed wall");
            yield return Shot("call");
            while(Me.signal!=NightWatch.Wait)yield return null;
            yield return Shot("wait");
            if(mix!=null)yield return Glance(90,5,delayed?38:23);
            while(Me.signal!=NightWatch.Proceed)yield return null;
            yield return Shot("proceed");
            if(delayed){yield return LateRescue(false);yield break;}
            yield return Walk(16);
            if(mix==null){View.LookStep(-1,0);View.LookBy(0,23);}
            while(!Me.retreat)yield return null;
            if(!Guide.Backtracking || Guide.Count<2 || Guide[1]!=15)throw new Exception("Missing retreat");
            if(mix!=null)yield return Glance(270,23,23);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Shot("retreat");
            yield return Walk(15);
            if(mix!=null)yield return Glance(255,6,19);
            if(Guide.Backtracking && Guide.Count>1 && Guide[1]==16)throw new Exception("Reversed retreat");
            while(Me.signal!=0)yield return null;
            if(Guide.Backtracking)throw new Exception("Expired path still present");
        }
        Debug.Log("CUE PASS "+role+" tick="+session.Match.watch.tick);
        EndRecording();
        running=false;
        yield return new WaitForSecondsRealtime(.55f);
        Application.Quit();
    }
    // Same seed and corridor. The field player hesitates. Do not manipulate SAN
    // or danger to force a rescue. Fail this take if the hazard misses.
    IEnumerator LateRescue(bool desk){
        bool retry=Array.IndexOf(Environment.GetCommandLineArgs(),"-breakContact")>=0;
        bool sawDrain=false;
        while(!(desk?Other:Me).condition.lost){
            sawDrain|=(desk?Other:Me).condition.straining;
            if(session.Match.watch.tick>100)throw new Exception("Missed encounter");
            yield return null;
        }
        if(!sawDrain)throw new Exception("No drain before collapse");
        yield return Shot("collapse");
        if(desk){
            yield return new WaitForSecondsRealtime(.65f);
            Do(app,"Interact");
            yield return Walk(14);
            yield return Glance(90,17,17);
            if(retry){
                while(Other.condition.aid<43)yield return null;
                yield return Shot("partial");
                yield return Walk(27);
                while(Other.condition.aid>0)yield return null;
                yield return Glance(46,13,12);
                yield return Shot("reset");
                yield return Walk(14);
                yield return Glance(90,17,14);
            }
        } else if(retry) {
            yield return Glance(270,12,40);
            while(Me.condition.aid<35)yield return null;
            yield return Shot("partial");
            while(Me.condition.aid>0)yield return null;
            yield return Shot("reset");
        }
        while(session.Match.rescues==0){
            if(session.Match.Finished)throw new Exception("Rescuer lost");
            yield return null;
        }
        yield return Shot("contact");
        yield return new WaitForSecondsRealtime(1.4f);
        if(Me.condition.lost || Other.condition.lost)throw new Exception("Incomplete rescue");
        if(retry) {
            if(lampSequence!="012012340" || tapSequence!="Tooth0 Tooth1 Spring Tooth0 Tooth1 Tooth2 " ||
                (desk && maxOffer<.95f))
                throw new Exception($"Lamp transition mismatch {lampSequence} / {tapSequence}");
            Debug.Log($"LAMP PASS {lampSequence} / {tapSequence} offer={maxOffer}");
        }
        Debug.Log($"RECOVERY PASS {role} tick={session.Match.watch.tick} rescues={session.Match.rescues}");
        EndRecording();
        running=false;
        yield return new WaitForSecondsRealtime(.55f);
        Application.Quit();
    }
    string lampSequence="",tapSequence="";
    AudioClip lastTap;
    float maxOffer;
    void MeasureLamp(){
        if(role=="lookout")maxOffer=Mathf.Max(maxOffer,Get<float>(Get<InspectorFieldRig>(View,"fieldRig"),"aidWeight"));
        var lamps=Get<IDictionary>(View,"signals");
        var casualty=role=="caller"?Me:Other;
        object lamp=lamps[casualty.id];
        int step=lamp==null?0:Get<double>(lamp,"rescuedAt")>=0?4:Get<int>(lamp,"step");
        if(lamp!=null) {
            var material=Get<Material>(lamp,"finish");
            if((material.GetFloat("_Aid")>=1)!=(step==4) || (step==4 && casualty.condition.lost))
                throw new Exception("Green before rescue");
        }
        if(lampSequence.Length==0 || lampSequence[lampSequence.Length-1]!='0'+step) {
            lampSequence+=step;
            Debug.Log($"LAMP step={step} aid={casualty.condition.aid} lost={casualty.condition.lost} frame={recorded}");
        }
        var clip=Get<AudioSource[]>(View,"hardwareVoices")[4].clip;
        if(clip && clip!=lastTap){
            lastTap=clip;
            tapSequence+=clip.name.Substring("Foley".Length)+" ";
        }
    }
    void CheckCamera(int channel,bool live) {
        var glass=Get<Renderer[]>(View,"tallies")[channel];
        var lamp=Get<Renderer[]>(View,"pilots")[channel];
        if(glass.sharedMaterial!=Get<Material>(View,live?"liveGlass":"idleGlass") ||
           lamp.sharedMaterial!=Get<Material>(View,live?"liveGlass":"amberPilot"))
            throw new Exception("Camera disagrees with selection "+channel);
        Debug.Log($"CAMERA {role} channel={channel} live={live}");
    }
    IEnumerator WatchTrial(){
        running=true;
        bool desk=role=="desk";
        while(session.Phase!=StationSessionPhase.Lobby || session.Roster.Length!=2)yield return null;
        session.Send(new StationMessage{type="ready",ready=true});
        while(View==null || session.Phase!=StationSessionPhase.Playing)yield return null;
        yield return new WaitForSecondsRealtime(.4f);
        if(desk){
            yield return Walk(StationLayout.SecurityConsole);
            Do(app,"Interact");
        }
        foreach(int floor in new[]{0,3,6}){
            var (target,stand)=NightWatch.Site(session.Layout,floor);
            // Sample the pump's outer ring. The camera tile itself stays hazardous.
            if(floor==3) {
                int outer=stand+stand-target;
                if(!session.Layout.CanStep(stand,outer))throw new Exception("Expected straight 317493 pump approach");
                stand=outer;
            }
            if(desk){
                while(Other.tile!=stand || !View.CrewNear(floor)) yield return null;
                int before=Get<int>(app,"channel");
                int suggestion=View.SuggestedChannel(before);
                if(before!=0 || suggestion!=3+floor || View.NearbyBands(floor)!=(1<<Other.badge))
                    throw new Exception("Incorrect camera or crew badge");
                yield return new WaitForEndOfFrame();
                Get<Camera>(View,"cctv").Render();
                CaptureOverlay("suggest"+(floor+1));
                Do(app,"FollowCrew");
                if(Get<int>(app,"channel")!=suggestion) throw new Exception("Missed crew shortcut");
                Debug.Log($"FOLLOW {floor+1} badge={Other.badge} camera={suggestion}");
            }
            else{
                yield return Walk(stand);
                View.SetFacing(0);
                View.LookStep(StationLayout.X(target)-StationLayout.X(stand),StationLayout.Y(target)-StationLayout.Y(stand));
                View.LookBy(0,floor==3?13:8);
            }
            while(!View.CrewNear(floor) || !View.Watching(floor))yield return null;
            CheckCamera(3+floor,true);
            for(int pass=0;pass<(floor==6?2:1);pass++){
                string file=Path.Combine(dir,"beat"+floor+"-"+pass);
                int onset=0;
                if(!desk){
                    onset=session.Match.watch.tick+9;
                    while(NightWatch.Beat(session.Layout.Seed,floor,onset)!=0)onset++;
                    File.WriteAllText(file+".tmp",onset.ToString());
                    File.Move(file+".tmp",file);
                }else{
                    while(!File.Exists(file))yield return null;
                    onset=int.Parse(File.ReadAllText(file));
                }
                int previous=-100;
                while(session.Match.watch.tick<=onset+8){
                    yield return new WaitForEndOfFrame();
                    var snapshot=session.Match;
                    int tick=snapshot.watch.tick;
                    if(previous==tick || tick<onset-7)continue;
                    previous=tick;
                    var field=desk?Other:Me;
                    int stage=View.Countdown(floor);
                    int stamp=Get<int[]>(View,"lastChime")[floor];
                    Debug.Log($"SIGNAL {floor} {pass} {tick} {tick-onset} {stage} {stamp} {field.lamp} {field.condition.san} {snapshot.watch.Danger(floor)} {snapshot.coverage} {snapshot.shadow.tile}");
                    if(!desk && pass==1 && stage>0 && stage<4)Flag(app,"flashlightOn",false);
                    Get<Camera>(View,desk?"cctv":"eye").Render();
                    CaptureOverlay("F"+(floor+1)+"-"+tick);
                }
            }
            if(desk)Do(app,"Tune",0);
            while(View.Watching(floor))yield return null;
            CheckCamera(3+floor,false);
            if(!desk){
                yield return Shot("off"+floor);
                if(floor==6){
                    var clip=Get<AudioClip>(View,"chime");
                    var pcm=new float[clip.samples];
                    if(!clip.GetData(pcm,0))throw new Exception("Missing chime");
                    using(var save=new BinaryWriter(File.Create(Path.Combine(dir,"chime.pcm"))))
                        foreach(float v in pcm)save.Write((short)(v*32767));
                }
            }
        }
        Debug.Log("QA WATCH PASS");
        running=false;
        yield return new WaitForSecondsRealtime(.8f);
        Application.Quit();
    }
    IEnumerator Walk(int goal,bool stopAtDistress=false){
        var l=session.Layout;
        Debug.Log("QA walk "+Me.tile+" -> "+goal);
        float next=0;
        while(Me.tile!=goal || !View.HasArrived(goal)){
            // A return can settle on any of the three shelter tiles, even
            // while the remote avatar is still finishing a stair animation.
            if(homeTrial && goal==27 && session.Match.submitted && StationCrew.Home(Me))yield break;
            if(stopAtDistress && Other.condition.lost)yield break;
            if(Me.condition.lost || session.Match.Finished)throw new Exception("QA stopped at "+Me.tile+" heading for "+goal);
            int pos=Me.tile;
            if(Time.realtimeSinceStartup<next || !View.HasArrived(pos) || pos==goal){yield return null;continue;}
            var q=new Queue<int>();var prev=new Dictionary<int,int>();
            q.Enqueue(pos);prev[pos]=-1;
            while(q.Count!=0 && !prev.ContainsKey(goal)){
                foreach(int t in l.Neighbors(q.Peek())){
                    if(prev.ContainsKey(t) || session.Match.shadow.tile==t || session.Match.shadow.fromTile==t)continue;
                    q.Enqueue(t);prev[t]=q.Peek();
                }
                q.Dequeue();
            }
            if(!prev.ContainsKey(goal)){yield return new WaitForSeconds(.3f);continue;}
            int step=goal;while(prev[step]!=pos)step=prev[step];
            View.LookStep(StationLayout.X(step)-StationLayout.X(pos),StationLayout.Y(step)-StationLayout.Y(pos));
            session.Send(new StationMessage{type="move",fromTile=pos,tile=step,run=true});
            next=Time.realtimeSinceStartup+.38f;
            yield return null;
        }
        yield return null;
    }
}
[DefaultExecutionOrder(-500)]
public sealed class EntryClock:MonoBehaviour {
    internal static double frameStart;
    void Update()=>frameStart=Time.realtimeSinceStartupAsDouble;
}
}
