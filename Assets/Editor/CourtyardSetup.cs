// Builds the courtyard scene for HeritageMuseum-Final from the friend's refined model
// ("fountain refined.blend", exported to Assets/Courtyard/Models/Courtyard_Refined.fbx).
// Menu: Heritage > Build Courtyard.
//
// The scan textures, the tree bark/leaf textures and the door/window pictures live in
// Assets/Courtyard/Textures. Materials are created in Assets/Courtyard/Materials and put on
// the model's parts by the name of the material each part had in Blender.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CourtyardSetup
{
    const string Root = "Assets/Courtyard";
    const string ScenePath = "Assets/Scenes/Courtyard.unity";
    const string ModelPath = Root + "/Models/Courtyard_Refined.fbx";
    // The Blender scene is modelled about 6.7x real size (the door is 24 units tall); this brings it to metres.
    const float ModelScale = 0.15f;

    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    [MenuItem("Heritage/Reimport Courtyard Model")]
    public static void Reimport()
    {
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
        Debug.Log("Heritage: courtyard model reimported.");
    }

    [MenuItem("Heritage/Find Facade Lamp")]
    public static void FindLamp()
    {
        // Raycast at the facade around the middle door, looking for things that stick out of the wall.
        // (run with HeritageGame open: its courtyard scan has the collider)
        Physics.SyncTransforms();
        var sb = new System.Text.StringBuilder();
        var zs = new List<float>();
        var hits = new List<Vector3>();
        for (float x = -3.6f; x <= -0.6f; x += 0.03f)
            for (float y = 6.0f; y <= 13.0f; y += 0.03f)
                if (Physics.Raycast(new Vector3(x, y, 1.0f), Vector3.forward, out var h, 4f, ~0, QueryTriggerInteraction.Ignore))
                { zs.Add(h.point.z); hits.Add(h.point); }
        zs.Sort();
        float median = zs.Count > 0 ? zs[zs.Count / 2] : 0f;
        sb.AppendLine("facade median z " + median);
        foreach (var p in hits) if (p.z < median - 0.12f) sb.AppendLine($"{p.x:0.00} {p.y:0.00} {p.z:0.00}");
        File.WriteAllText("FacadeLamp.txt", sb.ToString());
        Debug.Log("Heritage: facade scan written to FacadeLamp.txt");
    }

    [MenuItem("Heritage/Courtyard Stats")]
    public static void Stats()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var sb = new System.Text.StringBuilder();
        var list = new List<(long tris, string line)>();
        long total = 0;
        foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
        {
            Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            if (m == null) continue;
            long t = 0;
            for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3;
            total += t;
            var b = r.bounds;
            string mats = string.Join(",", System.Array.ConvertAll(r.sharedMaterials, x => x != null ? x.name : "null"));
            list.Add((t, $"{t,9} {r.gameObject.name} active={r.gameObject.activeInHierarchy} c=({b.center.x * ModelScale:0.00},{b.center.y * ModelScale:0.00},{b.center.z * ModelScale:0.00}) s=({b.size.x * ModelScale:0.00},{b.size.y * ModelScale:0.00},{b.size.z * ModelScale:0.00}) mats={mats}"));
        }
        list.Sort((a, b) => b.tris.CompareTo(a.tris));
        sb.AppendLine("total tris " + total);
        foreach (var l in list) sb.AppendLine(l.line);
        File.WriteAllText("CourtyardStats.txt", sb.ToString());
        Debug.Log("Heritage: courtyard stats written to CourtyardStats.txt");
    }

    /// <summary>Prepares the materials and puts the courtyard model (scaled to metres, with a floor collider) at the origin.</summary>
    public static GameObject CreateRoom() => CreateRoom(out _, out _);

    public static GameObject CreateRoom(out Renderer fountain, out Renderer door)
    {
        fountain = null; door = null;
        cache.Clear();
        Directory.CreateDirectory(Root + "/Materials");
        PrepareTextures();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (prefab == null)
        {
            // The big courtyard model sometimes fails to import when many assets reimport at once
            // (Unity runs out of memory and leaves an empty placeholder). Import it again on its own.
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        }
        if (prefab == null) { Debug.LogError("Heritage: " + ModelPath + " is missing or still importing."); return null; }

        var court = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        court.name = "Courtyard";
        court.transform.localScale = Vector3.one * ModelScale;

        foreach (var r in court.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name;
            if (n.StartsWith("Raw_Scan_Original")) { r.gameObject.SetActive(false); continue; } // stray room scan left in the file
            if (n.StartsWith("fountain_1M")) fountain = r;
            if (n.StartsWith("door(new)")) door = r;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null) mats[i] = MaterialFor(mats[i].name) ?? mats[i];
            r.sharedMaterials = mats;
            // No shadows from the scan (its photo already has them) or from the leaves (the leaves are
            // most of the triangles, and drawing them again for shadows made the courtyard lag).
            // The scan is unlit, so it can't show shadows anyway: nothing in the courtyard needs to cast
            // them (drawing millions of tree triangles again into the shadow map was a big part of the lag).
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        ThinFoliage(court);

        // Walkable ground: a collider on the scan so the camera/player has something to stand on.
        if (fountain != null && fountain.GetComponent<MeshCollider>() == null)
            fountain.gameObject.AddComponent<MeshCollider>();

        return court;
    }

    // ------------------------------------------------------------------ foliage thinning
    // The trees are ~7 of the 9 million triangles, almost all of it leaves. Every leaf is its own
    // little piece of mesh, so keeping a share of the leaves (picked evenly at random) halves the
    // cost while the trees keep their shape. The thinned meshes are saved once in Assets/Courtyard/Thinned.
    const float KeepLeaves = 0.45f;
    const string ThinDir = Root + "/Thinned";

    static bool IsFoliage(string n) =>
        n.StartsWith("EU43Leaf") || n.StartsWith("EU43stp") || n.StartsWith("leaves") || n.StartsWith("EU43Fruit");

    static void ThinFoliage(GameObject court)
    {
        Directory.CreateDirectory(ThinDir);
        foreach (var mf in court.GetComponentsInChildren<MeshFilter>(true))
        {
            var src = mf.sharedMesh;
            if (src == null || !IsFoliage(mf.gameObject.name)) continue;
            long tris = 0;
            for (int i = 0; i < src.subMeshCount; i++) tris += src.GetIndexCount(i) / 3;
            if (tris < 40000) continue;
            string path = $"{ThinDir}/{mf.gameObject.name}_{Mathf.RoundToInt(KeepLeaves * 100)}.asset";
            var thin = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (thin == null)
            {
                thin = Thin(src, KeepLeaves, mf.gameObject.name.GetHashCode());
                AssetDatabase.CreateAsset(thin, path);
            }
            mf.sharedMesh = thin;
        }
        AssetDatabase.SaveAssets();
    }

    static Mesh Thin(Mesh src, float keep, int seed)
    {
        var verts = src.vertices;
        int vc = verts.Length;
        // Union-find over the vertices: every connected piece is one leaf (or leaf cluster).
        var parent = new int[vc];
        for (int i = 0; i < vc; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        var subs = new List<int[]>();
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var idx = src.GetTriangles(s);
            subs.Add(idx);
            for (int t = 0; t < idx.Length; t += 3)
            {
                int a = Find(idx[t]), b = Find(idx[t + 1]), c = Find(idx[t + 2]);
                if (a != b) parent[b] = a;
                c = Find(c); a = Find(a);
                if (a != c) parent[c] = a;
            }
        }
        // Count the pieces: if the leaves are welded into a few big pieces, fall back to
        // dropping runs of consecutive triangles instead.
        var roots = new HashSet<int>();
        for (int i = 0; i < vc; i++) roots.Add(Find(i));
        bool byPiece = roots.Count > 200;
        var rng = new System.Random(seed);
        var keepPiece = new Dictionary<int, bool>();
        var kept = new List<List<int>>();
        bool runKeep = true;
        foreach (var idx in subs)
        {
            var outIdx = new List<int>(idx.Length / 2);
            for (int t = 0; t < idx.Length; t += 3)
            {
                bool k;
                if (byPiece)
                {
                    int r = Find(idx[t]);
                    if (!keepPiece.TryGetValue(r, out k)) { k = rng.NextDouble() < keep; keepPiece[r] = k; }
                }
                else
                {
                    if ((t / 3) % 6 == 0) runKeep = rng.NextDouble() < keep;
                    k = runKeep;
                }
                if (k) { outIdx.Add(idx[t]); outIdx.Add(idx[t + 1]); outIdx.Add(idx[t + 2]); }
            }
            kept.Add(outIdx);
        }
        // Keep only the vertices still used.
        var remap = new int[vc];
        for (int i = 0; i < vc; i++) remap[i] = -1;
        var used = new List<int>();
        foreach (var l in kept)
            for (int i = 0; i < l.Count; i++)
            {
                int v = l[i];
                if (remap[v] < 0) { remap[v] = used.Count; used.Add(v); }
                l[i] = remap[v];
            }
        T[] Pick<T>(T[] a) { if (a == null || a.Length != vc) return null; var o = new T[used.Count]; for (int i = 0; i < o.Length; i++) o[i] = a[used[i]]; return o; }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = src.name + "_thin" };
        mesh.vertices = Pick(verts);
        var n = Pick(src.normals); if (n != null) mesh.normals = n;
        var tg = Pick(src.tangents); if (tg != null) mesh.tangents = tg;
        var uv = Pick(src.uv); if (uv != null) mesh.uv = uv;
        var col = Pick(src.colors); if (col != null) mesh.colors = col;
        mesh.subMeshCount = kept.Count;
        for (int s2 = 0; s2 < kept.Count; s2++) mesh.SetTriangles(kept[s2], s2, false);
        mesh.RecalculateBounds();
        return mesh;
    }

    [MenuItem("Heritage/Build Courtyard")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var court = CreateRoom(out var fountain, out var door);
        if (court == null) return;
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (profile != null)
        {
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // Camera in the middle of the courtyard looking at the door, at eye height.
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 500f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<WalkAroundCamera>();
        Bounds fb = fountain != null ? fountain.bounds : new Bounds(Vector3.zero, Vector3.one * 10);
        Vector3 look = door != null ? door.bounds.center : fb.center;
        float floor = door != null ? door.bounds.min.y : fb.min.y;
        Vector3 toDoor = look - fb.center; toDoor.y = 0;
        Vector3 pos = fb.center - toDoor.normalized * Mathf.Min(toDoor.magnitude * 0.6f, 4f);
        pos.y = floor + 1.6f;
        camGo.transform.position = pos;
        camGo.transform.LookAt(new Vector3(look.x, floor + 1.7f, look.z));

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log($"Heritage: courtyard built (scan {fb.size.x:0.0} x {fb.size.y:0.0} x {fb.size.z:0.0} m) and saved to {ScenePath}.");
    }

    static void PrepareTextures()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Textures" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            bool change = false;
            int max = p.Contains("fountain_1M") ? 8192 : 2048;
            if (ti.maxTextureSize != max) { ti.maxTextureSize = max; change = true; }
            bool alpha = p.EndsWith("_leaf.png") || p.Contains("door_new") || p.Contains("window");
            if (alpha && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; change = true; }
            if (change) ti.SaveAndReimport();
        }
    }

    static Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{file}");

    // Picks the texture and look for a Blender material name such as "EU43lef1.014".
    static Material MaterialFor(string blenderName)
    {
        string baseName = blenderName.Split('.')[0].Replace(" (Instance)", "");
        string key = baseName == "Material" ? blenderName.Replace(" (Instance)", "") : baseName;
        if (cache.TryGetValue(key, out var cached)) return cached;

        Material m = null;
        if (baseName.StartsWith("fountain_1M"))
            m = Make("Courtyard_Scan", "Universal Render Pipeline/Unlit", Tex("fountain_1M_diffuse.png"), false, false);
        else if (baseName == "door(new)")
            m = Make("Courtyard_Door", "Universal Render Pipeline/Unlit", Tex("door_new.png"), true, true);
        else if (baseName == "left_window(new)")
            m = Make("Courtyard_LeftWindow", "Universal Render Pipeline/Unlit", Tex("left_window_new.png"), true, true);
        else if (baseName == "side_window")
            m = Make("Courtyard_SideWindow", "Universal Render Pipeline/Unlit", Tex("side_window.png"), true, true);
        else if (baseName.StartsWith("EU43lef") || baseName.StartsWith("EU43stp"))
            m = Make("Tree_" + baseName, "Universal Render Pipeline/Lit", Tex(baseName + "_leaf.png"), true, true);
        else if (baseName.StartsWith("EU43"))
            m = Make("Tree_" + baseName, "Universal Render Pipeline/Lit", Tex(baseName + ".tif"), false, true);
        else if (baseName == "Material")
        {
            // "Material" = second slot of the side window, "Material.026" = second slot of the left
            // window, the other "Material.0xx" are the leaf clusters.
            string full = blenderName.Replace(" (Instance)", "");
            if (full == "Material")
                m = Make("Courtyard_SideWindow", "Universal Render Pipeline/Unlit", Tex("side_window.png"), true, true);
            else if (full == "Material.026")
                m = Make("Courtyard_LeftWindow", "Universal Render Pipeline/Unlit", Tex("left_window_new.png"), true, true);
            else
                m = Make("Tree_Foliage", "Universal Render Pipeline/Lit", Tex("foglia verde scuro.jpg"), false, true);
            cache[full] = m; // these differ per number, so cache by full name
            return m;
        }
        if (m != null) cache[baseName] = m;
        return m;
    }

    static Material Make(string name, string shader, Texture2D tex, bool cutout, bool twoSided)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(Shader.Find(shader));
        else if (m.shader.name != shader) m.shader = Shader.Find(shader);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (cutout)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        if (twoSided) m.SetFloat("_Cull", 0f);
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }
}
