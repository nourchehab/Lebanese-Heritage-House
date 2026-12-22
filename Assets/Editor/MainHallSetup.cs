// Builds the main-hall scene for HeritageMuseum-Final.  Menu: Heritage > Build Main Hall.
//
// The hall is the friend's upgraded scan from HeritageMuseum-Shared2 (main.obj + main_v2 texture),
// fixed up for this project:
//  - every hole in the scan (walls, floor, the glass door at the arcade end) is filled with new
//    surface painted from the scan around it ("Hall_Patches"),
//  - the upper walls, which the scan only partly caught, continue right up to the ceiling on
//    walls painted from the scan ("Hall_Backing"),
//  - the broken scanned ceiling bits were removed and the hall gets the coffered dark-wood ceiling
//    from Shared2 (beams across, stepped moulding, joists, planks and a cornice).
//  - the friend's "main room final" door, window and end-wall pictures go over the scan
//    ("Hall_Planes", from main room.blend, lined up on the scan).
// Positions are in the scan's own metres (bx = along the hall, by = across, bz = up), via S().
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class MainHallSetup
{
    const string Root = "Assets/MainHall";
    const string ScenePath = "Assets/Scenes/MainHall.unity";
    const string ModelPath = Root + "/Models/MainHall_Scan.fbx";
    const string PlanesPath = Root + "/Models/MainHall_Planes.fbx";
    static readonly Vector3 Hall = Vector3.zero;

    static Vector3 S(Vector3 area, float bx, float by, float bz = 0f) => area + new Vector3(-bx, bz, -by);

    /// <summary>Prepares the materials and puts the hall (scan, wooden ceiling, backing walls, lights) at the origin.</summary>
    public static GameObject CreateRoom()
    {
        Directory.CreateDirectory(Root + "/Materials");
        PrepareTextures();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (prefab == null) { Debug.LogError("Heritage: " + ModelPath + " missing."); return null; }

        var g = new GameObject("MainHall").transform;

        var scan = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        scan.name = "Hall_Scan";
        scan.transform.SetParent(g, false);
        var scanMats = new Dictionary<string, Material>
        {
            { "Hall_Scan", Photo("Hall_Scan", "main_v2_diffuse.jpg") },
            { "Hall_Patches", Photo("Hall_Patches", "hall_patches.jpg") },
            { "Hall_Backing", Photo("Hall_Backing", "hall_backing.jpg") },
        };
        foreach (var r in scan.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && scanMats.TryGetValue(mats[i].name.Replace(" (Instance)", ""), out var m)) mats[i] = m;
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // The friend's clean pictures of the doors, windows and the far wall ("main room final"),
        // laid over the mushy parts of the scan. Lined up on the scan, so in the same metres as everything else.
        var planesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlanesPath);
        if (planesPrefab != null)
        {
            var planes = (GameObject)PrefabUtility.InstantiatePrefab(planesPrefab);
            planes.name = "Hall_Planes";
            planes.transform.SetParent(g, false);
            foreach (var r in planes.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string pic = mats[i].name.Replace(" (Instance)", "").Replace("Plane_", "");
                    if (File.Exists($"{Root}/Textures/Planes/{pic}.png")) mats[i] = Photo("Plane_" + pic, $"Planes/{pic}.png");
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                // the two open door leaves stand in the room: you can't walk through them
                if (r.name.Contains("opened_door")) r.gameObject.AddComponent<BoxCollider>();
            }
        }
        else Debug.LogWarning("Heritage: " + PlanesPath + " missing, the hall has no door/window pictures.");

        // Backing floor just under the scanned (slightly sloping) floor, and far plain walls behind the
        // lower walls, so nothing ever shows the sky through a crack.
        var plaster = Flat("Hall_Plaster", new Color(0.62f, 0.61f, 0.60f));
        var floor = Flat("Hall_Floor", new Color(0.33f, 0.32f, 0.27f));
        Box(g, "Back_Floor", -3.0f, 10.9f, -4.0f, 4.0f, -0.2f, -0.12f, floor);
        Box(g, "Back_W", -3.0f, -2.75f, -4.0f, 4.0f, 0f, 6.9f, plaster);
        Box(g, "Back_E", 10.65f, 10.9f, -4.0f, 4.0f, 0f, 6.9f, plaster);
        Box(g, "Back_S", -3.0f, 10.9f, -4.0f, -3.75f, 0f, 6.9f, plaster);
        Box(g, "Back_N", -3.0f, 10.9f, 3.75f, 4.0f, 0f, 6.9f, plaster);
        CreateHallCeiling(g);

        AddLight(g, "Light_HallFar", S(Hall, 6.5f, 0f, 3.5f), new Color(1f, 0.88f, 0.7f), 2.2f, 9f);
        AddLight(g, "Light_Hall", S(Hall, 0.3f, 0f, 3.5f), new Color(1f, 0.88f, 0.7f), 2.6f, 9f);
        AddLight(g, "Light_Ceiling", S(Hall, 4f, 0f, 5.2f), new Color(1f, 0.9f, 0.78f), 1.6f, 7f);
        return g.gameObject;
    }

    [MenuItem("Heritage/Build Main Hall")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (CreateRoom() == null) return;
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (profile != null)
        {
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // Start just inside the red door, looking down the hall towards the three arches.
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<WalkAroundCamera>();
        camGo.transform.position = S(Hall, 9.0f, 0f, 1.6f);
        camGo.transform.LookAt(S(Hall, -1.0f, 0f, 1.9f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(sc => sc.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("Heritage: main hall built and saved to " + ScenePath + ".");
    }

    static void PrepareTextures()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Textures" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            int max = p.Contains("main_v2") ? 8192 : 4096;
            if (ti.maxTextureSize != max || ti.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                ti.maxTextureSize = max;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }
    }

    static Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{file}");

    static Material GetOrCreate(string name, string shader)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader.name != shader) m.shader = Shader.Find(shader);
        return m;
    }

    // Scan photos already contain the light, so they are unlit and drawn from both sides.
    static Material Photo(string name, string file)
    {
        var m = GetOrCreate(name, "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", Tex(file));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Flat(string name, Color c)
    {
        var m = GetOrCreate(name, "Universal Render Pipeline/Unlit");
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Same dark wood as the Shared2 ceiling: darker, slightly purple-brown, with a little self-light.
    static Material Wood(string name, string file)
    {
        var m = GetOrCreate(name, "Universal Render Pipeline/Lit");
        var tex = Tex(file);
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.78f, 0.7f, 0.76f));
        m.SetFloat("_Smoothness", 0.25f);
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_EmissionColor", new Color(0.42f, 0.38f, 0.41f));
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    const float CeilY = 6.45f;
    static void CreateHallCeiling(Transform parent)
    {
        var c = new GameObject("Hall_Ceiling").transform;
        c.SetParent(parent, false);
        var beamV = Wood("Hall_Wood_BeamAcross", "wood_beam_v.jpg");
        var beamH = Wood("Hall_Wood_BeamAlong", "wood_beam_h.jpg");
        var planks = Wood("Hall_Wood_Planks", "wood_planks.jpg");
        const float x0 = -1.95f, x1 = 9.95f, y0 = -3.05f, y1 = 3.05f;
        Box(c, "Planks", x0 - 0.3f, x1 + 0.3f, y0 - 0.3f, y1 + 0.3f, CeilY, CeilY + 0.04f, planks);
        Box(c, "Cornice_W", x0 - 0.3f, x0 + 0.22f, y0 - 0.3f, y1 + 0.3f, CeilY - 0.26f, CeilY, beamV);
        Box(c, "Cornice_E", x1 - 0.22f, x1 + 0.3f, y0 - 0.3f, y1 + 0.3f, CeilY - 0.26f, CeilY, beamV);
        Box(c, "Cornice_S", x0 - 0.3f, x1 + 0.3f, y0 - 0.3f, y0 + 0.22f, CeilY - 0.26f, CeilY, beamH);
        Box(c, "Cornice_N", x0 - 0.3f, x1 + 0.3f, y1 - 0.22f, y1 + 0.3f, CeilY - 0.26f, CeilY, beamH);
        Box(c, "Cornice_Lip_W", x0 - 0.3f, x0 + 0.3f, y0 - 0.3f, y1 + 0.3f, CeilY - 0.32f, CeilY - 0.26f, beamV);
        Box(c, "Cornice_Lip_E", x1 - 0.3f, x1 + 0.3f, y0 - 0.3f, y1 + 0.3f, CeilY - 0.32f, CeilY - 0.26f, beamV);
        Box(c, "Cornice_Lip_S", x0 - 0.3f, x1 + 0.3f, y0 - 0.3f, y0 + 0.3f, CeilY - 0.32f, CeilY - 0.26f, beamH);
        Box(c, "Cornice_Lip_N", x0 - 0.3f, x1 + 0.3f, y1 - 0.3f, y1 + 0.3f, CeilY - 0.32f, CeilY - 0.26f, beamH);

        int bays = 9;
        float bay = (x1 - x0 - 0.44f) / bays;
        var beamXs = new List<float>();
        for (int i = 1; i < bays; i++)
        {
            float bx = x0 + 0.22f + i * bay;
            beamXs.Add(bx);
            Box(c, $"Beam_{i}", bx - 0.13f, bx + 0.13f, y0 + 0.22f, y1 - 0.22f, CeilY - 0.3f, CeilY, beamV);
            Box(c, $"Beam_{i}_Moulding", bx - 0.08f, bx + 0.08f, y0 + 0.22f, y1 - 0.22f, CeilY - 0.37f, CeilY - 0.3f, beamV);
        }
        beamXs.Insert(0, x0 + 0.22f - 0.13f);
        beamXs.Add(x1 - 0.22f + 0.13f);
        for (int i = 0; i < beamXs.Count - 1; i++)
        {
            float a = beamXs[i] + 0.13f, b = beamXs[i + 1] - 0.13f;
            int n = 0;
            for (float y = y0 + 0.4f; y < y1 - 0.3f; y += 0.22f, n++)
                Box(c, $"Joist_{i}_{n}", a, b, y - 0.025f, y + 0.025f, CeilY - 0.08f, CeilY, beamH);
        }
    }

    static GameObject Box(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = S(Hall, (x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
        go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(z1 - z0), Mathf.Abs(y1 - y0));
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = true;
        return go;
    }

    static void AddLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }
}
