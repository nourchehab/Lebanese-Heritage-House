// Step 1 of assembling the game: brings the files from Downloads into the project and
// writes a layout report the scene builder uses.
// Menu: Heritage > 1. Import Game Files
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class HeritageImport
{
    static readonly string Downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    static StringBuilder log;

    [MenuItem("Heritage/1. Import Game Files")]
    public static void Import()
    {
        log = new StringBuilder();
        Copy("Ch08_nonPBR.fbx", "Assets/Guard/Ch08.fbx");
        Copy("X Bot@Idle.fbx", "Assets/Guard/Animations/Guard_Idle.fbx");
        Copy("X Bot@Dismissing Gesture.fbx", "Assets/Guard/Animations/Guard_Dismiss.fbx");
        Copy("X Bot@Start Walking.fbx", "Assets/Guard/Animations/Guard_StartWalking.fbx");
        Copy("audio1.mpeg", "Assets/Guard/Audio/Line1_Guard.mp3");
        Copy("audio3.mpeg", "Assets/Guard/Audio/Line2_Narrator.mp3"); // the files were named the other way round
        Copy("audio2.mpeg", "Assets/Guard/Audio/Line3_Guard.mp3");
        Copy("WhatsApp Video 2026-12-15 at 10.33.49 PM.mp4", "Assets/Cutscenes/BeirutHistory.mp4");

        // "Scene 2 .zip": unpack next to the other cutscene and list what is inside.
        string zip = Path.Combine(Downloads, "Scene 2 .zip");
        string dest = "Assets/Cutscenes/Scene2";
        if (File.Exists(zip) && !Directory.Exists(dest))
        {
            try
            {
                using (var a = ZipFile.OpenRead(zip))
                {
                    foreach (var e in a.Entries)
                    {
                        log.AppendLine($"zip: {e.FullName} {e.Length}");
                        if (string.IsNullOrEmpty(e.Name) || e.FullName.StartsWith("__MACOSX")) continue;
                        string ext = Path.GetExtension(e.Name).ToLowerInvariant();
                        if (ext == ".meta") continue;
                        string outPath = Path.Combine(dest, e.FullName);
                        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                        e.ExtractToFile(outPath, true);
                    }
                }
            }
            catch (Exception ex) { log.AppendLine("zip error: " + ex.Message); }
        }
        else log.AppendLine("Scene 2 zip: " + (File.Exists(zip) ? "already unpacked" : "missing"));

        ImportTmpEssentials();
        AssetDatabase.Refresh();
        Write("HeritageImportLog.txt", log.ToString());
        Debug.Log("Heritage: game files imported. See HeritageImportLog.txt.");
    }

    static void Copy(string from, string to)
    {
        string src = Path.Combine(Downloads, from);
        if (!File.Exists(src)) { log.AppendLine("MISSING " + src); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(src).Length) { log.AppendLine("ok (already) " + to); return; }
        File.Copy(src, to, true);
        log.AppendLine("copied " + to);
    }

    static void ImportTmpEssentials()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) { log.AppendLine("TMP essentials present"); return; }
        foreach (var p in new[] { "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage",
                                  "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage" })
        {
            string full = Path.GetFullPath(p);
            if (File.Exists(full)) { AssetDatabase.ImportPackage(full, false); log.AppendLine("TMP essentials imported from " + p); return; }
        }
        log.AppendLine("TMP essentials package NOT found");
    }

    // Sound effects and the courtyard ambience, copied from Downloads into Assets/Resources/SFX.
    static readonly string[,] Sounds =
    {
        { "walking.mp3.mpeg", "walking.mp3" },
        { "button.mp3.mpeg", "button.mp3" },
        { "door.mp3.mpeg", "door.mp3" },
        { "oculus.mp3.mpeg", "oculus.mp3" },
        { "fire.mp3.mpeg", "fire.mp3" },
        { "coin_flip.mp3.mpeg", "coin_flip.mp3" },
        { "coin_land.mp3.mpeg", "coin_land.mp3" },
        { "page.mp3.mpeg", "page.mp3" },
        { "VICTORY SOUND EFFECT -  FREE - (original Kbps).mp3.mpeg", "victory.mp3" },
        { "Early Morning in an Old English Orchard _ Birdsong, Gentle Wind & Countryside Sounds - (original Kbps).mp3.mpeg", "ambience_courtyard.mp3" },
    };

    [MenuItem("Heritage/3. Import Sounds")]
    public static void ImportSounds()
    {
        string downloads = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "Downloads");
        string dest = "Assets/Resources/SFX";
        Directory.CreateDirectory(dest);
        var log = new System.Text.StringBuilder();
        for (int i = 0; i < Sounds.GetLength(0); i++)
        {
            string src = Path.Combine(downloads, Sounds[i, 0]);
            string dst = Path.Combine(dest, Sounds[i, 1]);
            if (!File.Exists(src)) { log.AppendLine("MISSING " + src); continue; }
            if (File.Exists(dst) && new FileInfo(dst).Length == new FileInfo(src).Length) { log.AppendLine("up to date " + Sounds[i, 1]); continue; }
            File.Copy(src, dst, true);
            log.AppendLine("copied " + Sounds[i, 1]);
        }
        AssetDatabase.Refresh();
        if (!File.Exists("Assets/Resources/SfxSettings.asset"))
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SfxSettings>(), "Assets/Resources/SfxSettings.asset");
            AssetDatabase.SaveAssets();
            log.AppendLine("created Assets/Resources/SfxSettings.asset");
        }
        if (!File.Exists("Assets/Resources/GameSettings.asset"))
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameSettings>(), "Assets/Resources/GameSettings.asset");
            AssetDatabase.SaveAssets();
            log.AppendLine("created Assets/Resources/GameSettings.asset");
        }
        Write("SoundImportLog.txt", log.ToString());
        Debug.Log("Heritage: sounds imported\n" + log);
    }

    public static void Write(string file, string text) => File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), file), text);

    // ------------------------------------------------------------------ layout report

    // Cut height: about 2.5 m above the courtyard floor (the doors start at y = 4.66), so the roof and
    // the scanned sky above do not hide the floor plan.
    const float CutY = 7.2f;

    [MenuItem("Heritage/Dump Courtyard Layout")]
    public static void DumpCourtyard()
    {
        var sb = new StringBuilder();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Courtyard/Models/Courtyard_Refined.fbx");
        var go = (GameObject)UnityEngine.Object.Instantiate(model);
        go.transform.localScale = Vector3.one * 0.15f;
        Bounds all = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            all.Encapsulate(r.bounds);
            if (r.name.StartsWith("EU43") || r.name.StartsWith("leaves")) { sb.AppendLine($"tree {r.name} c={r.bounds.center} s={r.bounds.size}"); continue; }
            sb.AppendLine($"obj {r.name} c={r.bounds.center} s={r.bounds.size}");
        }
        sb.AppendLine($"all c={all.center} s={all.size}");
        // Height map of the scan (top surface), 0.25 m grid.
        var scan = go.GetComponentsInChildren<MeshFilter>();
        foreach (var mf in scan)
            if (mf.name.StartsWith("fountain_1M")) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
        Physics.SyncTransforms();
        var hm = new StringBuilder();
        for (float z = all.min.z; z <= all.max.z; z += 0.25f)
        {
            for (float x = all.min.x; x <= all.max.x; x += 0.25f)
            {
                // first hit from 2 m above the door level going down, so roofs/arches above don't hide the floor
                float y = float.NaN;
                if (Physics.Raycast(new Vector3(x, CutY, z), Vector3.down, out var hit, 10f)) y = hit.point.y;
                hm.Append(float.IsNaN(y) ? "nan" : y.ToString("0.00")).Append(x + 0.25f > all.max.x ? "" : ",");
            }
            hm.AppendLine();
        }
        sb.AppendLine($"heightmap origin x={all.min.x} z={all.min.z} step=0.25 cast from y={CutY}");
        Write("CourtyardLayout.txt", sb.ToString());
        Write("CourtyardHeight.csv", hm.ToString());

        // Top-down picture (looking down from above the trees), 1 px = 2 cm.
        var camGo = new GameObject("DumpCam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(all.size.x, all.size.z) / 2f;
        cam.transform.position = new Vector3(all.center.x, CutY, all.center.z);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
        cam.nearClipPlane = 0.02f; cam.farClipPlane = 6f;
        // hide trees for the floor plan
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            if (r.name.StartsWith("EU43") || r.name.StartsWith("leaves")) r.enabled = false;
        int size = 1400;
        var rt = new RenderTexture(size, size, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), "CourtyardTop.png"), tex.EncodeToPNG());
        Write("CourtyardTop.txt", $"ortho center {cam.transform.position} half {cam.orthographicSize} px {size} (top of image = +z, right = +x)");
        UnityEngine.Object.DestroyImmediate(camGo);
        UnityEngine.Object.DestroyImmediate(go);
        rt.Release();
        Debug.Log("Heritage: courtyard layout written.");
    }
}
