using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

// Infinite Store > Build Web
// Builds the game scene for WebGL straight into the website: web/public/unity-build/.
// The site loads Build/unity-build.loader.js and calls createUnityInstance (web/src/app/unity-game.tsx).
// A one-line summary is written to Temp/WebBuildResult.txt so tools can tell when the build is done.
[NoAutoStaticsCleanup]
public static class WebBuild
{
    const string ScenePath = "Assets/Scenes/Store.unity";
    const string ResultPath = "Temp/WebBuildResult.txt";

    public static string OutputPath =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "../../../web/public/unity-build"));

    [MenuItem("Infinite Store/Build Web")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play mode before building for the web.");
            return;
        }
        File.WriteAllText(ResultPath, "running");

        PlayerSettings.productName = "Infinite Store";
        // Gzip plus the loader's own decompression: the files work on any static host (next dev, Vercel, a CDN)
        // without Content-Encoding headers. Hosts that compress on the fly still serve them fine.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.nameFilesAsHashes = false; // the site points at fixed file names
        PlayerSettings.WebGL.dataCaching = true;        // repeat visits load from the browser cache
        PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        PlayerSettings.runInBackground = false;         // a hidden tab stops the game (and it pauses on focus loss)

        // Start clean so no stale files from an earlier build are left behind.
        string output = OutputPath;
        if (Directory.Exists(output)) Directory.Delete(output, true);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath }, // only the game scene
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        var summary = report.summary;
        string line = $"{summary.result} size={summary.totalSize / (1024f * 1024f):F1}MB time={summary.totalTime.TotalMinutes:F1}min errors={summary.totalErrors} warnings={summary.totalWarnings} output={output}";
        File.WriteAllText(ResultPath, line);
        if (summary.result == BuildResult.Succeeded) Debug.Log("Infinite Store web build: " + line);
        else Debug.LogError("Infinite Store web build failed: " + line);
    }
}
