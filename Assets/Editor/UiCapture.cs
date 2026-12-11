using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batchmode screenshot harness: plays a scene and saves PNGs of each UI state.
// Unity.exe -batchmode -projectPath . -executeMethod UiCapture.Run -captureScene Gameplay -captureOut <dir>
public static class UiCapture {
    private const string Key = "UiCapture.";
    private static double startTime;
    private static int step;

    public static void Run() {
        string[] args = Environment.GetCommandLineArgs();
        string scene = Arg(args, "-captureScene", "Gameplay");
        SessionState.SetString(Key + "scene", scene);
        SessionState.SetString(Key + "out", Arg(args, "-captureOut", Path.GetFullPath("Temp/UiCapture")));
        SessionState.SetString(Key + "size", Arg(args, "-captureSize", "1080x1920"));
        SessionState.SetBool(Key + "active", true);
        SessionState.SetInt(Key + "level", GameManager.GetSavedLevel());
        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void Init() {
        if (!SessionState.GetBool(Key + "active", false)) return;
        EditorApplication.update += Tick;
    }

    private static string Arg(string[] args, string name, string fallback) {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
    }

    // Each entry: wait this many seconds after the previous step, then run the action
    private static List<(double wait, Action action)> Steps(string scene) {
        if (scene == "MainMenu") {
            return new List<(double, Action)> {
                (1.0, () => Shot("menu_loading")),
                (4.0, () => Shot("menu_ready")),
            };
        }
        return new List<(double, Action)> {
            (2.0, () => Shot("game_start")),
            (0.1, () => {
                var score = UnityEngine.Object.FindAnyObjectByType<ScoreManager>();
                var partial = new Dictionary<JellyColor, int>();
                foreach (var kv in new Dictionary<JellyColor, int>(score.GetAllRemaining()))
                    partial[kv.Key] = partial.Count == 0 ? kv.Value : kv.Value / 2; // first goal done, rest half
                score.RegisterPoppedBlocks(partial);
            }),
            (1.0, () => Shot("game_progress")),
            (0.1, () => {
                // The real end sequence hides the board before the popup
                GameObject.Find("World")?.SetActive(false);
                UnityEngine.Object.FindAnyObjectByType<UIManager>().ShowWinPopup();
            }),
            (1.5, () => Shot("win")),
            (0.1, () => {
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                    if (go.name == "WinPanel" && go.scene.IsValid()) go.SetActive(false);
                UnityEngine.Object.FindAnyObjectByType<UIManager>().ShowLosePopup();
            }),
            (1.5, () => Shot("lose")),
        };
    }

    private static void Tick() {
        if (!EditorApplication.isPlaying) return;
        if (startTime == 0) startTime = EditorApplication.timeSinceStartup;

        var steps = Steps(SessionState.GetString(Key + "scene", "Gameplay"));
        if (step >= steps.Count) {
            SessionState.SetBool(Key + "active", false);
            GameManager.SetSavedLevel(SessionState.GetInt(Key + "level", 1)); // the win step advances progress; undo it
            EditorApplication.Exit(0);
            return;
        }
        if (EditorApplication.timeSinceStartup - startTime < steps[step].wait) return;
        startTime = EditorApplication.timeSinceStartup;
        try { steps[step].action(); }
        catch (Exception e) { Debug.LogError($"[UiCapture] step {step} failed: {e}"); }
        step++;
    }

    private static void Shot(string name) {
        string[] size = SessionState.GetString(Key + "size", "1080x1920").Split('x');
        int w = int.Parse(size[0]), h = int.Parse(size[1]);
        Camera cam = Camera.main;
        var rt = new RenderTexture(w, h, 24);

        // Overlay canvases don't render into a camera target, so route them through the camera for the shot
        var changed = new List<Canvas>();
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>()) {
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = cam.nearClipPlane + 0.1f;
                changed.Add(c);
            }
        }
        cam.targetTexture = rt;
        // Re-scale UI and re-frame the board for the shot's aspect, not the batchmode window's
        foreach (var scaler in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.CanvasScaler>())
            typeof(UnityEngine.UI.CanvasScaler).GetMethod("Handle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(scaler, null);
        var grid = UnityEngine.Object.FindAnyObjectByType<GridManager>();
        if (grid != null) UnityEngine.Object.FindAnyObjectByType<CameraController>().FitToGrid(grid.CellContainer);
        Canvas.ForceUpdateCanvases();
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        foreach (Canvas c in changed) c.renderMode = RenderMode.ScreenSpaceOverlay;

        string dir = SessionState.GetString(Key + "out", "Temp/UiCapture");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[UiCapture] saved {name}");
    }
}
