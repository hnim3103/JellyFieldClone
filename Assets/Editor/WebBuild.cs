using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// WebGL build for static hosting (GitHub Pages). Output: Builds/WebGL
// Menu: Tools/Jelly/Build WebGL. Batch: -executeMethod WebBuild.Build -quit
public static class WebBuild {
    public const string OutDir = "Builds/WebGL";

    [MenuItem("Tools/Jelly/Build WebGL")]
    public static void Build() {
        // GitHub Pages can't send Content-Encoding headers, so compressed files must decompress in JS
        var compression = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        int w = PlayerSettings.defaultWebScreenWidth, h = PlayerSettings.defaultWebScreenHeight;
        string template = PlayerSettings.WebGL.template;
        PlayerSettings.WebGL.template = "PROJECT:Jelly"; // responsive portrait page, Assets/WebGLTemplates/Jelly
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.defaultWebScreenWidth = 540;  // portrait game
        PlayerSettings.defaultWebScreenHeight = 960;

        BuildReport report;
        try {
            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
        }
        finally {
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.defaultWebScreenWidth = w;
            PlayerSettings.defaultWebScreenHeight = h;
            PlayerSettings.WebGL.template = template;
        }

        Debug.Log($"[WebBuild] {report.summary.result} in {report.summary.totalTime}, {report.summary.totalSize / 1048576f:0.0} MB -> {Path.GetFullPath(OutDir)}");
        if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
