using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Hosting helpers for the web build. Nothing here changes the game or its assets.
/// </summary>
public static class WebHosting
{
    const long PartSize = 90L * 1024 * 1024; // GitHub refuses files over 100 MB

    /// <summary>Cuts the big game-data file into parts under 100 MB so it can be hosted on GitHub Pages.</summary>
    [MenuItem("Heritage/5. Split Web Build For GitHub")]
    public static void Split()
    {
        string data = Path.GetFullPath("WebBuild/Build/WebBuild.data.unityweb");
        if (!File.Exists(data)) { Debug.LogError("Heritage: no web build found at " + data); return; }
        string dir = Path.GetFullPath("WebBuild/Build/parts");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        var buf = new byte[4 * 1024 * 1024];
        int n = 0;
        using (var src = File.OpenRead(data))
        {
            while (src.Position < src.Length)
            {
                using (var dst = File.Create(Path.Combine(dir, $"WebBuild.data.part{n:00}")))
                {
                    long left = PartSize;
                    while (left > 0)
                    {
                        int r = src.Read(buf, 0, (int)System.Math.Min(buf.Length, left));
                        if (r <= 0) break;
                        dst.Write(buf, 0, r);
                        left -= r;
                    }
                }
                n++;
            }
        }
        Debug.Log($"Heritage: web data split into {n} parts in {dir}");
    }

    /// <summary>Puts the editor back on the normal PC platform after making a web build.</summary>
    [MenuItem("Heritage/6. Switch Back To PC")]
    public static void BackToPC()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        Debug.Log("Heritage: switched back to PC (Windows).");
    }
}
