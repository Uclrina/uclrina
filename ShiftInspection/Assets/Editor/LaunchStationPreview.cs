using System;
using ShiftInspection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class LaunchStationPreview {
    const string ScenePath = "Assets/Scenes/StationArt.unity";
    const string FrameMenu = "Tools/Last Shift/Frame Building Overview";
    const string GenerateMenu = "Tools/Last Shift/Generate New Building Layout";
    const string NextFloorMenu = "Tools/Last Shift/Building Floor/Next Floor";
    const string PreviousFloorMenu = "Tools/Last Shift/Building Floor/Previous Floor";
    const string AllFloorsMenu = "Tools/Last Shift/Building Floor/Show All Floors";
    const string FramedKey = "LastShift.StationArtFramed";
    static readonly string LaunchKey = "LastShiftPreviewOpened-" + System.Diagnostics.Process.GetCurrentProcess().Id;
    static IDisposable overview;
    static Func<int,Bounds> selectFloor;
    static Bounds overviewBounds;
    static bool focusScene;
    static int selectedFloor=-1;

    static LaunchStationPreview() {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
        EditorSceneManager.sceneClosing += OnSceneClosing;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += ClearOverview;
        EditorApplication.quitting += ClearOverview;
        EditorApplication.delayCall += Initialize;
    }

    static bool IsStationActive => SceneManager.GetActiveScene().path == ScenePath;

    static void Initialize() {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-lastShiftPreview") >= 0 &&
            !SessionState.GetBool(LaunchKey, false)) {
            SessionState.SetBool(LaunchKey, true);
            if (!IsStationActive) {
                for (int i = 0; i < SceneManager.sceneCount; i++) {
                    if (SceneManager.GetSceneAt(i).isDirty) return;
                }
                EditorSceneManager.OpenScene(ScenePath);
            }
            Debug.Log("LASTSHIFT_PREVIEW_SCENE " + ScenePath);
            QueueRefresh(true);
            return;
        }
        QueueRefresh();
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode) => QueueRefresh(scene.path == ScenePath);
    static void OnActiveSceneChanged(Scene previous, Scene next) => QueueRefresh(next.path == ScenePath);

    static void OnSceneClosing(Scene scene, bool removingScene) {
        if (scene.path == ScenePath) ClearOverview();
    }

    static void QueueRefresh(bool focus = false) {
        focusScene |= focus;
        EditorApplication.delayCall -= RefreshOverview;
        EditorApplication.delayCall += RefreshOverview;
    }

    static void RefreshOverview() {
        bool focus = focusScene;
        focusScene = false;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!IsStationActive) {
            ClearOverview();
            SessionState.EraseBool(FramedKey);
            return;
        }

        if (overview == null) {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) {
                var walkthrough = root.GetComponentInChildren<ArtWalkthrough>();
                if (!walkthrough || !walkthrough.isActiveAndEnabled) continue;
                overview = walkthrough.CreateEditorOverview(out overviewBounds,out selectFloor);
                overviewBounds=selectFloor(selectedFloor);
                break;
            }
        }
        if (overview == null || Application.isBatchMode) return;
        bool frame = !SessionState.GetBool(FramedKey, false);
        if (frame || focus) ShowSceneView(frame);
        SceneView.RepaintAll();
    }

    static void ClearOverview() {
        overview?.Dispose();
        overview = null;
        selectFloor = null;
    }

    static void OnPlayModeChanged(PlayModeStateChange state) {
        if (state == PlayModeStateChange.ExitingEditMode) {
            ClearOverview();
        } else if (state == PlayModeStateChange.EnteredPlayMode && IsStationActive) {
            if (!Application.isBatchMode) ShowGameView();
            Debug.Log("LASTSHIFT_PREVIEW_RUNNING " + ScenePath);
        } else if (state == PlayModeStateChange.EnteredEditMode) {
            QueueRefresh(IsStationActive);
        }
    }

    [MenuItem(FrameMenu, true)]
    [MenuItem(GenerateMenu, true)]
    [MenuItem(NextFloorMenu, true)]
    [MenuItem(PreviousFloorMenu, true)]
    [MenuItem(AllFloorsMenu, true)]
    static bool CanFrameOverview() => IsStationActive && !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(NextFloorMenu)]
    static void NextFloor() => FocusFloor((selectedFloor+1)%ArtWalkthrough.EditorFloorCount);

    [MenuItem(PreviousFloorMenu)]
    static void PreviousFloor() => FocusFloor(selectedFloor<=0?ArtWalkthrough.EditorFloorCount-1:selectedFloor-1);

    [MenuItem(AllFloorsMenu)]
    static void AllFloors() => FocusFloor(-1);

    static void FocusFloor(int floor) {
        selectedFloor=floor;
        if(selectFloor!=null) overviewBounds=selectFloor(floor);
        FrameOverview();
    }

    [MenuItem(GenerateMenu)]
    static void GenerateLayout() {
        ArtWalkthrough.RollEditorLayout();
        ClearOverview();
        FrameOverview();
    }

    [MenuItem(FrameMenu)]
    static void FrameOverview() {
        SessionState.EraseBool(FramedKey);
        RefreshOverview();
    }

    static void ShowSceneView(bool frame) {
        var view = SceneView.lastActiveSceneView;
        if (!view) view = EditorWindow.GetWindow<SceneView>();
        if (frame) {
            var rotation = Quaternion.Euler(selectedFloor<0?37f:59f, 19f, 0f);
            float aspect = Mathf.Max(.1f, view.position.width / Mathf.Max(1f, view.position.height));
            float width = ProjectedExtent(rotation * Vector3.right);
            float height = ProjectedExtent(rotation * Vector3.up);
            float size = Mathf.Max(width / aspect, height) * Mathf.Min(aspect, 1f) * 1.08f;
            view.in2DMode = false;
            view.LookAtDirect(overviewBounds.center, rotation, size);
            view.orthographic = true;
            SessionState.SetBool(FramedKey, true);
        }
        view.Focus();
    }

    static float ProjectedExtent(Vector3 axis) {
        var direction = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
        return Vector3.Dot(overviewBounds.extents, direction);
    }

    static void ShowGameView() {
        var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
    }
}

