using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the game for the web (a folder you can upload to Unity Play, itch.io or any web host).
/// The two films are too big to pack into a web build, so the web scene leaves them out and the
/// game streams small web copies from StreamingAssets/Cutscenes (taken from the WebVideos folder
/// next to Assets).
/// </summary>
public static class WebBuild
{
    const string GameScene = "Assets/Scenes/HeritageGame.unity";
    const string WebScene = "Assets/Scenes/HeritageGame_Web.unity";
    const string OutDir = "WebBuild";
    const string VideoDir = "WebVideos";

    [MenuItem("Heritage/4. Build Web Version")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            Debug.LogError("Heritage: WEB BUILD SUPPORT IS NOT INSTALLED. Add the 'Web Build Support' module in Unity Hub.");
            return;
        }
        if (EditorApplication.isPlaying) { Debug.LogError("Heritage: stop Play mode first."); return; }

        // 1. A copy of the game scene without the video clips.
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.CopyAsset(GameScene, WebScene);
        var scene = EditorSceneManager.OpenScene(WebScene, OpenSceneMode.Single);
        foreach (var c in Object.FindObjectsByType<CollectItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.cutscene != null) { if (string.IsNullOrEmpty(c.cutsceneWebFile)) c.cutsceneWebFile = "BeirutHistory.mp4"; c.cutscene = null; EditorUtility.SetDirty(c); }
        foreach (var c in Object.FindObjectsByType<CalendarSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        { c.civilWar = null; c.civilWarWebFile = "CivilWar.mp4"; EditorUtility.SetDirty(c); }
        EditorSceneManager.SaveScene(scene);

        // 2. Web settings: compressed, works on any host, 16:9.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

        // 3. Build.
        string outPath = Path.GetFullPath(OutDir);
        if (Directory.Exists(outPath)) Directory.Delete(outPath, true);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { WebScene },
            locationPathName = outPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        // Back to the normal scene.
        EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Heritage: WEB BUILD FAILED: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
            return;
        }

        // 4. The films.
        string films = Path.Combine(outPath, "StreamingAssets", "Cutscenes");
        Directory.CreateDirectory(films);
        foreach (var f in new[] { "BeirutHistory.mp4", "CivilWar.mp4" })
        {
            string src = Path.Combine(Path.GetFullPath(VideoDir), f);
            if (File.Exists(src)) File.Copy(src, Path.Combine(films, f), true);
            else Debug.LogWarning("Heritage: missing web video " + src);
        }

        long bytes = 0;
        foreach (var f in Directory.GetFiles(outPath, "*", SearchOption.AllDirectories)) bytes += new FileInfo(f).Length;
        Debug.Log($"Heritage: WEB BUILD DONE -> {outPath} ({bytes / (1024f * 1024f):0.0} MB)");
    }
}
