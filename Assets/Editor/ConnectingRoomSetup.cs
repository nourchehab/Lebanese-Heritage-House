// Builds the connecting-room scene for HeritageMuseum-Final.
// Runs once automatically the first time the project opens (when the scene does not exist yet),
// and can be re-run any time from the menu: Heritage > Build Connecting Room.
//
// The room is the HeritageMuseum "room_v5" model, with two fixes taken from the
// HeritageMuseum-Shared2 scan (aligned to it): the wall with the yellow wooden screen and the
// white AC unit under it is taken from the Shared2 scan ("Cabinet_AC_FromShared2"), and the
// half-missing chair and the top corner are replaced by Shared2 pieces ("Patch_FromShared2").
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class ConnectingRoomSetup
{
    const string Root = "Assets/ConnectingRoom";
    const string ScenePath = "Assets/Scenes/ConnectingRoom.unity";
    static readonly string[] Models =
    {
        "ConnectingRoom_ArchWall", "ConnectingRoom_DoorWall", "ConnectingRoom_Detail", "ConnectingRoom_Parts"
    };

    static ConnectingRoomSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ScenePath) && AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{Models[0]}.fbx") != null)
                Build();
        };
    }

    /// <summary>Prepares the materials and puts the room (models only, at the origin) in the open scene.</summary>
    public static GameObject CreateRoom()
    {
        // Material for the patch pieces (wall corner + chair) from the Shared2 scan.
        string patchMatPath = $"{Root}/Materials/Patch_Shared2.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(patchMatPath) == null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/connecting_patch.jpg"));
            AssetDatabase.CreateAsset(m, patchMatPath);
        }

        // Plain plaster behind the north wall so no gaps show through next to the wooden screen.
        string backMatPath = $"{Root}/Materials/Plaster_Backing.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(backMatPath) == null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", new Color(0.70f, 0.67f, 0.61f));
            AssetDatabase.CreateAsset(m, backMatPath);
        }

        // Large photo textures: keep full resolution.
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { $"{Root}/Textures" }))
        {
            var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (ti != null && ti.maxTextureSize < 8192) { ti.maxTextureSize = 8192; ti.SaveAndReimport(); }
        }

        // Point every model material slot at the matching material in ConnectingRoom/Materials.
        foreach (var name in Models)
        {
            string path = $"{Root}/Models/{name}.fbx";
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) { Debug.LogWarning($"Heritage: {path} missing"); continue; }
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            mi.addCollider = true;
            mi.SaveAndReimport();
        }

        var room = new GameObject("ConnectingRoom");
        foreach (var name in Models)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{name}.fbx");
            if (prefab == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(room.transform, false);
        }

        return room;
    }

    [MenuItem("Heritage/Build Connecting Room")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var room = CreateRoom();
        // Light + post-processing like the other projects.
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (profile != null)
        {
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // A camera standing in the room that you can walk around with (WASD, hold right mouse to look).
        var bounds = new Bounds(room.transform.position, Vector3.zero);
        foreach (var r in room.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<WalkAroundCamera>();
        bool longZ = bounds.size.z >= bounds.size.x;
        Vector3 end = longZ ? new Vector3(0, 0, bounds.extents.z * 0.7f) : new Vector3(bounds.extents.x * 0.7f, 0, 0);
        // Start at one end looking at the wall with the wooden screen and the chair.
        camGo.transform.position = new Vector3(bounds.center.x, bounds.min.y + 1.6f, bounds.center.z) + end;
        camGo.transform.LookAt(new Vector3(bounds.center.x, bounds.min.y + 1.8f, bounds.center.z) - end);

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(sc => sc.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log($"Heritage: connecting room built ({bounds.size.x:0.00} x {bounds.size.y:0.00} x {bounds.size.z:0.00} m) and saved to {ScenePath}.");
    }
}
