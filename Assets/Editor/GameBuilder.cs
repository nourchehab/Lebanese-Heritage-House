// Step 2 of assembling the game: builds the playable scene Assets/Scenes/HeritageGame.unity.
// Menu: Heritage > 2. Build Game Scene
//
// The three rooms sit in the same scene, far apart like in the other projects (doors move the
// player between them): the courtyard at the origin, the connecting room 60 m below and to the
// side, the main hall 120 m below. Positions inside each room are written in that room's own
// coordinates (see Courtyard(), Room() and Hall()).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

public static class GameBuilder
{
    const string ScenePath = "Assets/Scenes/HeritageGame.unity";
    static readonly Vector3 RoomOrigin = new Vector3(60f, -60f, 0f);
    static readonly Vector3 HallOrigin = new Vector3(120f, -120f, 0f);
    const float CourtFloor = 4.46f;

    // Connecting room: Blender model coordinates (x across, y along, z up) -> Unity, relative to the room.
    static Vector3 R(float bx, float by, float bz) => RoomOrigin + new Vector3(-bx, bz, -by);
    // Main hall: scan coordinates (x along the hall, y across, z up) -> Unity.
    static Vector3 H(float bx, float by, float bz) => HallOrigin + new Vector3(-bx, bz, -by);
    // Facing direction in a room's own coordinates -> Unity yaw.
    static float Yaw(float dx, float dy) => Quaternion.LookRotation(new Vector3(-dx, 0f, -dy)).eulerAngles.y;

    static Transform world;
    static Dictionary<string, Material> propMats;

    [MenuItem("Heritage/2. Build Game Scene")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        world = new GameObject("World").transform;
        propMats = new Dictionary<string, Material>();

        // ---------------- rooms
        var court = CourtyardSetup.CreateRoom(out var fountainScan, out var courtDoor);
        court.transform.SetParent(world, true);
        var room = ConnectingRoomSetup.CreateRoom();
        room.transform.position = RoomOrigin;
        room.transform.SetParent(world, true);
        var hall = MainHallSetup.CreateRoom();
        hall.transform.position = HallOrigin;
        hall.transform.SetParent(world, true);
        foreach (var mf in hall.GetComponentsInChildren<MeshFilter>())
            if (mf.name.StartsWith("Hall_Scan")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        Physics.SyncTransforms();

        Lighting();
        var player = Player(Ground(new Vector3(-1.3f, 6.3f, -1.6f)), -7f);
        var exit = new GameObject("GuardExitPoint").transform;
        exit.position = Ground(new Vector3(2.4f, 6.3f, -1.7f));
        exit.SetParent(world, true);
        Guard(Ground(new Vector3(-1.6f, 6.3f, 0.9f)), exit);

        Doors();
        CourtyardThings(court);
        ConnectingRoomThings();
        HallThings();
        // Dim, warm ambience lights (no lamps): three in the courtyard, one in each room.
        AmbientLight("Ambient_Court_Fixture", new Vector3(-1.65f, 7.95f, 1.72f), CourtFloor, 1.8f, 7f, 0.8f, 3.2f, 0.9f);
        AmbientLight("Ambient_Court_Left", new Vector3(-4.2f, 7.6f, 1.75f), CourtFloor, 1.3f, 6f, 0.6f, 2.8f, 0.7f);
        AmbientLight("Ambient_Court_Right", new Vector3(0.9f, 7.6f, 1.5f), CourtFloor, 1.3f, 6f, 0.6f, 2.8f, 0.7f);
        AmbientLight("Ambient_ConnectingRoom", R(0f, -0.3f, 3.3f), RoomOrigin.y, 1.4f, 5.5f, 0.6f, 2.8f, 0.7f);
        AmbientLight("Ambient_MainHall", H(4.5f, 0f, 3.2f), HallOrigin.y, 1.5f, 7f, 0.7f, 3.4f, 0.7f);
        Boundaries();

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) { s.enabled = false; list.Add(s); }
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("Heritage: game scene built and saved to " + ScenePath + ". Press Play.");
    }

    // ================================================================== basics

    static Vector3 Ground(Vector3 from)
    {
        if (Physics.Raycast(from, Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
        return new Vector3(from.x, CourtFloor, from.z);
    }

    static void Lighting()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        sun.transform.SetParent(world, true);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (profile != null)
        {
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }
    }

    static GameObject Player(Vector3 feet, float yaw)
    {
        var p = new GameObject("Player");
        p.tag = "Player";
        p.layer = 2; // Ignore Raycast: the crosshair ray doesn't hit the player
        p.transform.SetPositionAndRotation(feet + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
        var cc = p.AddComponent<CharacterController>();
        cc.height = 1.7f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.85f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(p.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.5f, 0); // eye height (a little below the guard's eyes)
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
        camGo.AddComponent<AudioListener>();
        var fpc = p.AddComponent<FirstPersonController>();
        fpc.cameraPivot = camGo.transform;
        p.AddComponent<PlayerInteractor>();
        return p;
    }

    // ================================================================== guard

    /// <summary>Pulls ch08's textures out of the FBX into Assets/Guard/Textures so its materials can use them.</summary>
    static void GuardTextures()
    {
        const string fbx = "Assets/Guard/Ch08.fbx", folder = "Assets/Guard/Textures";
        if (Directory.Exists(folder) && Directory.GetFiles(folder).Length > 0) return;
        var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (mi == null) return;
        Directory.CreateDirectory(folder);
        mi.ExtractTextures(folder);
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
    }

    static void Guard(Vector3 feet, Transform exit)
    {
        GuardTextures();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Guard/Ch08.fbx");
        if (model == null) { Debug.LogError("Heritage: Assets/Guard/Ch08.fbx missing (run 1. Import Game Files)."); return; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(model);
        g.name = "Guard (ch08)";
        g.layer = 2; // his trigger zone doesn't catch the crosshair
        g.transform.SetParent(world, true);
        g.transform.position = feet;
        // Face the player's start.
        Vector3 toPlayer = new Vector3(-1.3f, 0, -1.6f) - feet; toPlayer.y = 0;
        g.transform.rotation = Quaternion.LookRotation(toPlayer.normalized);

        // Height: 1.90 m, a tall guardian (the player's eyes are at 1.50 m).
        var b = new Bounds(g.transform.position, Vector3.zero);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        if (b.size.y > 0.1f) g.transform.localScale *= 1.90f / b.size.y;

        FixGuardMaterials(g);
        // (textures are extracted from the FBX first, see GuardTextures)

        var anim = g.GetComponent<Animator>() ?? g.AddComponent<Animator>();
        anim.runtimeAnimatorController = GuardController();
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // Save him in the scene already standing in his idle pose (arms down), not the model's T-pose.
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath("Assets/Guard/Animations/Guard_Idle.fbx"))
            if (a is AnimationClip idle && idle.name == "NeutralIdle")
            {
                var pos = g.transform.position; var rot = g.transform.rotation; var scl = g.transform.localScale;
                idle.SampleAnimation(g, 0f);
                g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = scl; // keep where he stands
                break;
            }

        float s = g.transform.localScale.y;

        // A soft shadow on the ground under him (the scanned rooms don't show real-time shadows).
        var blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(blob.GetComponent<Collider>());
        blob.name = "BlobShadow";
        blob.transform.SetParent(g.transform, false);
        blob.transform.localPosition = new Vector3(0f, 0.02f / s, 0.03f / s);
        blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        blob.transform.localScale = new Vector3(0.95f / s, 0.75f / s, 1f);
        var sm = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        sm.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Guard/blob_shadow.png"));
        sm.SetColor("_BaseColor", Color.white);
        sm.SetFloat("_Surface", 1f); sm.SetFloat("_Blend", 0f); // transparent, alpha blended
        sm.SetOverrideTag("RenderType", "Transparent");
        sm.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        sm.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        sm.SetFloat("_ZWrite", 0f);
        sm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        sm.renderQueue = (int)RenderQueue.Transparent - 10;
        AssetDatabase.DeleteAsset("Assets/Guard/Materials/Guard_BlobShadow.mat");
        Directory.CreateDirectory("Assets/Guard/Materials");
        AssetDatabase.CreateAsset(sm, "Assets/Guard/Materials/Guard_BlobShadow.mat");
        var br = blob.GetComponent<Renderer>();
        br.sharedMaterial = sm; br.shadowCastingMode = ShadowCastingMode.Off; br.receiveShadows = false;

        var body = g.AddComponent<CapsuleCollider>();
        body.center = new Vector3(0, 0.9f / s, 0); body.height = 1.8f / s; body.radius = 0.3f / s;
        var zone = g.AddComponent<SphereCollider>();
        zone.isTrigger = true; zone.radius = 2.3f / s; zone.center = new Vector3(0, 1f / s, 0);
        var rb = g.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;

        var voice = g.AddComponent<AudioSource>();
        voice.playOnAwake = false; voice.spatialBlend = 1f; voice.minDistance = 2f; voice.maxDistance = 25f;
        var narr = new GameObject("NarratorVoice").AddComponent<AudioSource>();
        narr.transform.SetParent(g.transform, false);
        narr.playOnAwake = false; narr.spatialBlend = 0f;

        var d = g.AddComponent<GuardDialogue>();
        d.guardVoice = voice;
        d.narratorVoice = narr;
        d.exitPoint = exit;
        d.lines = new List<GuardDialogue.Line>
        {
            new GuardDialogue.Line { guardSpeaks = true, gesture = true, clip = Clip("Assets/Guard/Audio/Line1_Guard.mp3"),
                subtitle = "You have one hour to find the key. No one can know about this. I won't give you a minute more, so be quick." },
            new GuardDialogue.Line { guardSpeaks = false, gesture = false, clip = Clip("Assets/Guard/Audio/Line2_Narrator.mp3"),
                subtitle = "Wait, can you tell me anything? I don't know where to start looking." },
            new GuardDialogue.Line { guardSpeaks = true, gesture = true, clip = Clip("Assets/Guard/Audio/Line3_Guard.mp3"),
                subtitle = "All I can tell you is that the key to this house was left with Assem Salam, the last person who lived here." },
        };
    }

    static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

    static readonly System.Text.StringBuilder guardLog = new System.Text.StringBuilder();

    /// <summary>A texture in Assets/Guard/Textures whose name shares a word with the material and is a colour map.</summary>
    static Texture2D FindGuardTexture(string material, params string[] kinds)
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Guard/Textures" });
        string m = material.ToLowerInvariant();
        Texture2D best = null;
        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
            bool colour = false;
            foreach (var k in kinds) if (n.Contains(k)) colour = true;
            if (!colour) continue;
            foreach (var word in m.Split('_', ' ', '-', '.'))
                if (word.Length > 2 && n.Contains(word) && word != "ch08") return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (best == null) best = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return best;
    }

    /// <summary>ch08's materials as URP Lit materials (extracted next to the model), so it isn't white or pink.</summary>
    static void FixGuardMaterials(GameObject g)
    {
        Directory.CreateDirectory("Assets/Guard/Materials");
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (src == null) continue;
                string path = $"Assets/Guard/Materials/{src.name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(m, path);
                }
                Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
                if (tex == null) tex = FindGuardTexture(src.name, "diffuse", "albedo", "basecolor", "color");
                guardLog.AppendLine($"{r.name} / {src.name} ({src.shader.name}) -> {(tex != null ? tex.name : "no texture")}");
                m.SetTexture("_BaseMap", tex);
                Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                c.a = 1f;
                m.SetColor("_BaseColor", tex != null ? Color.white : c);
                if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null) { m.SetTexture("_BumpMap", src.GetTexture("_BumpMap")); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", 0.25f);
                string n = src.name.ToLowerInvariant();
                if (n.Contains("hair") || n.Contains("lash") || n.Contains("brow"))
                {
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON");
                    m.SetFloat("_Cull", 0f); m.renderQueue = (int)RenderQueue.AlphaTest;
                }
                EditorUtility.SetDirty(m);
                mats[i] = m;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }
        foreach (var g2 in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Guard/Textures" })) guardLog.AppendLine("tex " + AssetDatabase.GUIDToAssetPath(g2));
        HeritageImport.Write("GuardMaterialsLog.txt", guardLog.ToString());
        guardLog.Clear();
    }

    /// <summary>Animator: look-back idle, dismissing gesture, neutral idle, StartWalk -> WalkLoop.</summary>
    static AnimatorController GuardController()
    {
        const string path = "Assets/Guard/Guard.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        AnimationClip Get(string fbx, string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Guard/Animations/" + fbx))
                if (o is AnimationClip c && c.name == name) return c;
            Debug.LogWarning($"Heritage: clip {name} not found in {fbx}");
            return null;
        }
        var neutral = sm.AddState("NeutralIdle"); neutral.motion = Get("Guard_Idle.fbx", "NeutralIdle");
        var look = sm.AddState("IdleLookBack"); look.motion = Get("Guard_Idle.fbx", "IdleLookBack");
        var gesture = sm.AddState("Dismiss"); gesture.motion = Get("Guard_Dismiss.fbx", "Dismiss");
        var start = sm.AddState("StartWalk"); start.motion = Get("Guard_StartWalking.fbx", "StartWalk");
        var loop = sm.AddState("WalkLoop"); loop.motion = Get("Guard_StartWalking.fbx", "WalkLoop");
        sm.defaultState = neutral;

        void Exit(AnimatorState from, AnimatorState to, float exitTime, float blend)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true; t.exitTime = exitTime; t.hasFixedDuration = true; t.duration = blend;
        }
        Exit(look, neutral, 1f, 0.25f);      // look-back plays through once, then stands still
        Exit(gesture, neutral, 0.95f, 0.25f); // gesture shorter than the line: back to a calm idle
        Exit(start, loop, 0.9f, 0.15f);       // starts walking, then keeps walking (WalkLoop has no exit)
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // ================================================================== doors

    static void Doors()
    {
        // Courtyard <-> connecting room (the house door in the courtyard / the glass door of the room)
        var inCourt = Arrival("Arrive_Courtyard", Ground(new Vector3(-2.09f, 6.3f, 1.15f)), 180f);
        var inRoomFromCourt = Arrival("Arrive_ConnectingRoom_FromCourtyard", R(-0.6f, 0f, 0.02f), Yaw(1f, 0f));
        Door("Door_ToConnectingRoom", new Vector3(-2.09f, CourtFloor + 1.1f, 1.85f), 180f, new Vector3(1.3f, 2.4f, 0.3f),
            "Go into the house", inRoomFromCourt, DoorPortal.Requirement.GuardDone, "Talk to the guardian first.");
        Door("Door_ToCourtyard", R(-1.2f, 0f, 1.1f), Yaw(1f, 0f), new Vector3(1.4f, 2.4f, 0.3f),
            "Go out to the courtyard", inCourt, DoorPortal.Requirement.None, "");

        // Connecting room <-> main hall (the red door on both sides)
        var inHall = Arrival("Arrive_MainHall", H(8.9f, 0.1f, 0.02f), Yaw(-1f, 0f));
        var inRoomFromHall = Arrival("Arrive_ConnectingRoom_FromHall", R(0.55f, 0f, 0.02f), Yaw(-1f, 0f));
        Door("Door_ToMainHall", R(1.08f, 0f, 1.1f), Yaw(-1f, 0f), new Vector3(1.3f, 2.4f, 0.3f),
            "Open the red door", inHall, DoorPortal.Requirement.Doorknob,
            "The red door has no handle. Maybe it is hidden somewhere in this room.");
        Door("Door_FromMainHall", H(9.6f, 0.1f, 1.0f), Yaw(-1f, 0f), new Vector3(1.3f, 2.4f, 0.3f),
            "Go back to the connecting room", inRoomFromHall, DoorPortal.Requirement.None, "");
    }

    static Transform Arrival(string name, Vector3 pos, float yaw)
    {
        var t = new GameObject(name).transform;
        t.SetPositionAndRotation(pos + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
        t.SetParent(world, true);
        return t;
    }

    static void Door(string name, Vector3 pos, float facingYaw, Vector3 size, string prompt, Transform to,
        DoorPortal.Requirement req, string locked)
    {
        var go = new GameObject(name);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, facingYaw, 0));
        go.transform.SetParent(world, true);
        var bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.size = size;
        var d = go.AddComponent<DoorPortal>();
        d.promptText = prompt; d.destination = to; d.requires = req; d.lockedMessage = locked; d.radius = 2.2f;
    }

    // ================================================================== courtyard

    static void CourtyardThings(GameObject court)
    {
        // Fountain: water + sound, text.
        // The spout is the highest point of the fountain: search the scan around its middle.
        Vector3 spout = FindSpout(new Vector3(-2.37f, 0f, -1.31f), 0.35f) + Vector3.up * 0.03f;
        var f = Spot<FountainSpot>("Fountain", spout + Vector3.up * 0.1f, true, 0.4f);
        f.promptText = "Look at the fountain"; f.title = "THE FOUNTAIN"; f.text = GameTexts.Fountain; f.radius = 3f;
        f.water = Water(spout);
        f.sound = Loop(f.gameObject, "Assets/Courtyard/FX/fountain_water_loop.wav", 1f);

        // Leaves: the tree on the west side, nearest the paving.
        var pivot = new GameObject("Tree_Pivot").transform;
        Vector3 treeBase = Ground(new Vector3(-4.78f, 6.3f, -2.05f));
        pivot.position = treeBase;
        pivot.SetParent(world, true);
        PrefabUtility.UnpackPrefabInstance(court, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var branches = new List<Transform>();
        foreach (var r in court.GetComponentsInChildren<Renderer>())
        {
            if (!(r.name.StartsWith("EU43") || r.name.StartsWith("leaves"))) continue;
            Vector3 c = r.bounds.center;
            if (new Vector2(c.x - treeBase.x, c.z - treeBase.z).magnitude < 0.7f) { r.transform.SetParent(pivot, true); }
        }
        branches.Add(pivot);
        var leaves = Spot<LeavesSpot>("Leaves", treeBase + Vector3.up * 1.4f, true, 1.1f);
        leaves.promptText = "Touch the leaves"; leaves.title = "THE LEAVES"; leaves.text = GameTexts.Leaves; leaves.radius = 3f;
        leaves.branches = branches.ToArray();
        leaves.sound = OneShot(leaves.gameObject, "Assets/Audio/leaves_rustle.wav");

        // Carved stone panel: the carved face of the fountain basin on the side facing the house
        // (as in the other projects). An invisible pickup over that face.
        float rimZ = BasinEdge(spout, Vector3.forward);
        var panel = new GameObject("CarvedStonePanel");
        panel.transform.SetParent(world, true);
        var floorY = Ground(new Vector3(spout.x, 6.3f, rimZ + 0.15f)).y;
        panel.transform.position = new Vector3(spout.x, floorY + 0.25f, rimZ);
        var pb = panel.AddComponent<BoxCollider>();
        pb.isTrigger = true; pb.size = new Vector3(0.75f, 0.45f, 0.2f);
        Collect(panel, CollectItem.Kind.Panel, "Look at the carved stone panel", AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Cutscenes/BeirutHistory.mp4"));
        HeritageImport.Write("FountainLayout.txt", $"spout {spout}\nbasin edge z {rimZ}\npanel {panel.transform.position}\n");
    }

    /// <summary>Highest point of the scan within a radius of a spot (fine raycast grid).</summary>
    static Vector3 FindSpout(Vector3 around, float radius)
    {
        Vector3 best = Ground(new Vector3(around.x, 6.3f, around.z));
        for (float dx = -radius; dx <= radius; dx += 0.015f)
            for (float dz = -radius; dz <= radius; dz += 0.015f)
            {
                if (dx * dx + dz * dz > radius * radius) continue;
                if (Physics.Raycast(new Vector3(around.x + dx, 5.9f, around.z + dz), Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.point.y > best.y) best = hit.point;
            }
        // average the top few centimetres, so the water comes out of the middle of the spout
        Vector3 sum = Vector3.zero; int n = 0;
        for (float dx = -radius; dx <= radius; dx += 0.015f)
            for (float dz = -radius; dz <= radius; dz += 0.015f)
                if (Physics.Raycast(new Vector3(around.x + dx, 5.9f, around.z + dz), Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.point.y > best.y - 0.03f) { sum += hit.point; n++; }
        return n > 0 ? sum / n : best;
    }

    /// <summary>Walks out from the spout until the ground drops to the courtyard floor: the outer edge of the basin.</summary>
    static float BasinEdge(Vector3 spout, Vector3 dir)
    {
        float floor = Ground(new Vector3(spout.x + dir.x * 1.5f, 6.3f, spout.z + dir.z * 1.5f)).y;
        // Going out from the spout: the basin (below the floor), then the rim (above it), then the floor.
        int phase = 0;
        for (float d = 0.05f; d < 1.5f; d += 0.01f)
        {
            var p = spout + dir * d;
            var g = Ground(new Vector3(p.x, 6.3f, p.z));
            if (phase == 0 && g.y < floor - 0.08f) phase = 1;
            else if (phase == 1 && g.y > floor + 0.2f) phase = 2;
            else if (phase == 2 && g.y < floor + 0.03f) return spout.z + dir.z * (d - 0.01f);
        }
        return spout.z + dir.z * 0.55f;
    }

    /// <summary>
    /// A dim, warm ambient light with no lamp model: a point light for the lit props, plus (because the
    /// scans are unlit) a faint halo at the source and a soft pool of light on the floor below it.
    /// </summary>
    static void AmbientLight(string name, Vector3 pos, float floorY, float intensity, float range, float halo, float pool, float glowStrength)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        var l = root.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.78f, 0.52f);
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        var tint = new Color(1f, 0.72f, 0.42f) * glowStrength;
        if (halo > 0f)
        {
            var h = FxQuad("Halo", root.transform, "Assets/MainHall/FX/heater_glow.png", name + "_Halo");
            h.localPosition = Vector3.zero;
            h.localScale = new Vector3(halo, halo, 1f);
            h.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", tint);
            h.gameObject.AddComponent<Billboard>();
        }
        if (pool > 0f)
        {
            var p = FxQuad("FloorPool", root.transform, "Assets/MainHall/FX/heater_glow.png", name + "_Pool");
            p.position = new Vector3(pos.x, floorY + 0.03f, pos.z);
            p.rotation = Quaternion.Euler(90f, 0f, 0f);
            p.localScale = new Vector3(pool, pool, 1f);
            p.GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor", tint * 0.75f);
        }
    }

    /// <summary>A quad with a soft, additive (glowing) texture, for fire and glows.</summary>
    static Transform FxQuad(string name, Transform parent, string texturePath, string materialName)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = name;
        q.transform.SetParent(parent, false);
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f); // additive
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        string path = "Assets/MainHall/Materials/" + materialName + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return q.transform;
    }

    static ParticleSystem Water(Vector3 at)
    {
        var go = new GameObject("FountainWater");
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(-90f, 0, 0));
        go.transform.SetParent(world, true);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = true; main.duration = 2f;
        // A gentle jet out of the top of the spout (about 20 cm high) that falls back into the bowl.
        main.startLifetime = 0.75f; main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 2.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
        main.gravityModifier = 1f; main.maxParticles = 2000;
        main.startColor = new Color(0.85f, 0.93f, 1f, 0.6f);
        var em = ps.emission; em.rateOverTime = 450f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 7f; shape.radius = 0.008f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0.6f, 0.7f), new GradientAlphaKey(0f, 1) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Courtyard/FX/water_splash.png"));
        mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.DeleteAsset("Assets/Courtyard/FX/FountainWater.mat");
        AssetDatabase.CreateAsset(mat, "Assets/Courtyard/FX/FountainWater.mat");
        r.sharedMaterial = mat;
        return ps;
    }

    static GameObject Slab(string name, string texPath, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.localScale = size;
        go.transform.SetParent(world, true);
        var stone = Lit("Panel_Stone", new Color(0.55f, 0.5f, 0.42f), null, 0f, 0.1f);
        go.GetComponent<Renderer>().sharedMaterial = stone;
        var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(face.GetComponent<Collider>());
        face.name = "Carving";
        face.transform.SetParent(go.transform, false);
        face.transform.localPosition = new Vector3(0, 0, -0.51f);
        var m = Lit("Panel_Carving", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(texPath), 0f, 0.1f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.3f); m.EnableKeyword("_ALPHATEST_ON");
        face.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    // ================================================================== connecting room

    static void ConnectingRoomThings()
    {
        // The arched windows of the glass wall.
        foreach (float y in new[] { -1.45f, 1.45f })
        {
            var w = Spot<InfoSpot>(y < 0 ? "Window_Left" : "Window_Right", R(-1.24f, y, 2.0f), false, 0f);
            ((BoxCollider)w.GetComponent<Collider>()).size = new Vector3(0.15f, 2.8f, 0.9f);
            w.promptText = "Look at the arched windows"; w.title = "THE ARCHES"; w.text = GameTexts.Windows; w.radius = 3f;
        }

        // Assem Salam's picture on the plain wall, with the doorknob hidden behind it.
        var picModel = Prop("Picture", R(0.0f, -2.07f, 1.55f), 180f, "Assem Salam's picture");
        var pic = picModel.AddComponent<PictureSpot>();
        AddBox(picModel, 0.06f);
        pic.promptText = "Look at the picture"; pic.title = "ASSEM SALAM"; pic.text = GameTexts.Picture; pic.radius = 3f;
        pic.picture = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Minigames/assem_salam.png");
        pic.frame = picModel.transform;
        pic.slideBy = new Vector3(0.55f, -0.06f, 0f);
        pic.slideSound = OneShot(picModel, "Assets/Audio/heater_ignite.wav");
        var knob = Prop("Doorknob", R(0.0f, -2.06f, 1.5f), 180f, "Doorknob");
        AddBox(knob, 0.04f);
        // Aged brass, taken from the doorknob photo (doornob_texture.png).
        var brass = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Props/Doorknob/doorknob_brass.png");
        if (brass != null)
            foreach (var r in knob.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    m.SetTexture("_BaseMap", brass);
                    m.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f));
                    m.SetFloat("_Metallic", 0.85f); m.SetFloat("_Smoothness", 0.6f);
                    EditorUtility.SetDirty(m);
                }
        Collect(knob, CollectItem.Kind.Doorknob, "Take the doorknob", null);
        pic.doorknob = knob;

        // The oculus above the glass wall: fixing it moves the picture.
        var oc = Spot<OculusSpot>("Oculus", R(-1.25f, 0.85f, 4.2f), true, 0.38f);
        oc.title = "OCULUS"; oc.text = GameTexts.Oculus; oc.radius = 6f;
        oc.pictureSpot = pic;
        // Sunlight through the fixed oculus, falling on the picture (off until the puzzle is solved).
        var beamGo = new GameObject("OculusSunbeam");
        beamGo.transform.SetParent(oc.transform, false);
        beamGo.transform.position = R(-1.15f, 0.85f, 4.1f);
        beamGo.transform.rotation = Quaternion.LookRotation(R(0f, -2.07f, 1.55f) - beamGo.transform.position);
        var beam = beamGo.AddComponent<Light>();
        beam.type = LightType.Spot; beam.color = new Color(1f, 0.93f, 0.75f);
        beam.intensity = 25f; beam.range = 9f; beam.spotAngle = 22f; beam.innerSpotAngle = 12f;
        beam.shadows = LightShadows.None;
        beam.enabled = false;
        oc.sunBeam = beam;
    }

    // ================================================================== main hall

    static void HallThings()
    {
        var wood = Lit("Hall_Table_Wood", new Color(0.62f, 0.45f, 0.32f), AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/MainHall/Textures/wood_planks.jpg"), 0f, 0.35f);
        // Two side tables against the long walls, opposite each other.
        Table("Table_North", 3.6f, 4.8f, 2.25f, 2.75f, 0.78f, wood);
        Table("Table_South", 3.6f, 4.8f, -2.7f, -2.2f, 0.78f, wood);

        RecordPlayer();

        // The heater by the red door.
        var heaterPos = H(9.05f, 1.35f, 0f);
        var heater = Spot<HeaterSpot>("Heater", heaterPos + Vector3.up * 0.45f, false, 0f);
        ((BoxCollider)heater.GetComponent<Collider>()).size = new Vector3(0.6f, 0.9f, 0.6f);
        heater.promptText = "Light the heater"; heater.title = "HEATER"; heater.text = GameTexts.Heater; heater.radius = 3f;
        // The stove faces the middle of the hall; its fire shows through a little window in front.
        Vector3 heaterFront = new Vector3(0.914f, 0f, 0.405f);
        var lightGo = new GameObject("HeaterGlow");
        lightGo.transform.SetParent(heater.transform, false);
        lightGo.transform.position = heater.transform.position + heaterFront * 0.45f - Vector3.up * 0.05f;
        var glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point; glow.color = new Color(1f, 0.55f, 0.2f); glow.intensity = 7f; glow.range = 4.5f; glow.enabled = false;
        heater.glow = glow;
        // The hall scan is unlit, so the fire is drawn: a flame in the stove's front and a warm glow on the floor.
        var flame = new GameObject("Fire");
        flame.transform.SetParent(heater.transform, false);
        var fireQuad = FxQuad("Flame", flame.transform, "Assets/MainHall/FX/heater_flame.png", "Heater_Flame");
        fireQuad.position = heater.transform.position + heaterFront * 0.17f - Vector3.up * 0.1f;
        fireQuad.rotation = Quaternion.LookRotation(-heaterFront);
        fireQuad.localScale = new Vector3(0.22f, 0.3f, 1f);
        var floorGlow = FxQuad("FloorGlow", flame.transform, "Assets/MainHall/FX/heater_glow.png", "Heater_Glow");
        floorGlow.position = heaterPos + heaterFront * 0.6f + Vector3.up * 0.02f;
        floorGlow.rotation = Quaternion.Euler(90f, 0f, 0f);
        floorGlow.localScale = new Vector3(1.6f, 1.6f, 1f);
        flame.SetActive(false);
        heater.flame = flame;
        heater.ignite = OneShot(heater.gameObject, "Assets/Audio/heater_ignite.wav");

        // Book on the left bookshelf (south side, when you come in through the red door), left lying
        // on the edge of a shelf.
        var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ledge.name = "Bookshelf_Ledge";
        ledge.transform.SetParent(world, true);
        ledge.transform.position = H(6.45f, -2.83f, 1.085f);
        ledge.transform.localScale = new Vector3(0.6f, 0.03f, 0.28f);
        ledge.GetComponent<Renderer>().sharedMaterial = wood;
        var book = Prop("Book", H(6.4f, -2.8f, 1.1f), Yaw(0.2f, 1f), "Book");
        AddBox(book, 0.03f);
        Collect(book, CollectItem.Kind.Book, "Take the book from the shelf", null);

        // On the north table: the diary, the coin and the calendar on the wall above it.
        var diary = Prop("Diary", H(4.45f, 2.5f, 0.795f), Yaw(0.3f, -1f), "Diary");
        AddBox(diary, 0.03f);
        Collect(diary, CollectItem.Kind.Diary, "Read the diary", null);
        var coin = Prop("Coin", H(3.9f, 2.45f, 0.79f), 0f, "500 L.L. coin");
        coin.transform.localScale *= 2.5f; // easier to spot
        AddBox(coin, 0.03f);
        Collect(coin, CollectItem.Kind.Coin, "Pick up the 500 L.L. coin", null);
        var cal = Prop("Calendar", H(4.2f, 2.77f, 1.7f), Yaw(0f, -1f), "Calendar");
        AddBox(cal, 0.03f);
        var cs = cal.AddComponent<CalendarSpot>();
        cs.civilWar = FindVideo("Assets/Cutscenes/Scene2");
        cs.radius = 3f;

        // On the south table: the ship figurine and the rakweh.
        var ship = Prop("Ship", H(4.4f, -2.45f, 0.785f), Yaw(0f, 1f), "Ship figurine");
        AddBox(ship, 0.03f);
        Collect(ship, CollectItem.Kind.Ship, "Look at the ship figurine", null);
        var rak = Prop("Rakweh", H(3.85f, -2.42f, 0.785f), Yaw(-1f, 0.4f), "Rakweh");
        AddBox(rak, 0.03f);
        var rs = rak.AddComponent<RakwehSpot>();
        rs.radius = 3f;

        // The dog collar: on the floor at the far end, by the arches.
        var collar = Prop("Collar", H(0.9f, -2.25f, 0.015f), 30f, "Dog collar");
        AddBox(collar, 0.04f);
        Collect(collar, CollectItem.Kind.Collar, "Pick up the dog collar", null);
    }

    static VideoClip FindVideo(string folder)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:VideoClip", new[] { folder }))
            return AssetDatabase.LoadAssetAtPath<VideoClip>(AssetDatabase.GUIDToAssetPath(guid));
        Debug.LogWarning("Heritage: no video in " + folder);
        return null;
    }

    /// <summary>
    /// The record player on the empty stretch of the south wall (between the door and the left
    /// bookshelf): a small cabinet with a turntable on it. It plays the oud music; clicking it
    /// tells you about the oud and turns the music on or off.
    /// </summary>
    static void RecordPlayer()
    {
        const float cx = 7.6f, cy = -2.65f;
        var cabinetWood = Lit("RecordPlayer_Cabinet", new Color(0.36f, 0.22f, 0.13f), AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/MainHall/Textures/wood_planks.jpg"), 0f, 0.45f);
        var walnut = Lit("RecordPlayer_Walnut", new Color(0.30f, 0.17f, 0.09f), null, 0f, 0.6f);
        var metal = Lit("RecordPlayer_Metal", new Color(0.75f, 0.75f, 0.72f), null, 0.9f, 0.7f);
        var vinyl = Lit("RecordPlayer_Vinyl", new Color(0.03f, 0.03f, 0.03f), null, 0f, 0.85f);
        var label = Lit("RecordPlayer_Label", new Color(0.62f, 0.12f, 0.08f), null, 0f, 0.3f);
        var brass = Lit("RecordPlayer_Brass", new Color(0.8f, 0.62f, 0.25f), null, 0.9f, 0.6f);

        var spot = Spot<RecordPlayerSpot>("RecordPlayer", H(cx, cy, 0.75f), false, 0f);
        ((BoxCollider)spot.GetComponent<Collider>()).size = new Vector3(0.75f, 1.0f, 0.65f);
        spot.radius = 2.5f;
        var root = spot.transform;

        GameObject Box(string n, float a0, float a1, float b0, float b1, float z0, float z1, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.position = H((a0 + a1) / 2f, (b0 + b1) / 2f, (z0 + z1) / 2f);
            go.transform.localScale = new Vector3(Mathf.Abs(a1 - a0), Mathf.Abs(z1 - z0), Mathf.Abs(b1 - b0));
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }
        GameObject Disc(string n, Transform parent, float x, float y, float z0, float z1, float radius, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = n;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = H(x, y, (z0 + z1) / 2f);
            go.transform.localScale = new Vector3(radius * 2f, (z1 - z0) / 2f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        // cabinet on short legs, with a door line and two brass knobs
        Box("Cabinet", cx - 0.3f, cx + 0.3f, cy - 0.23f, cy + 0.22f, 0.07f, 0.70f, cabinetWood);
        Box("CabinetTop", cx - 0.32f, cx + 0.32f, cy - 0.25f, cy + 0.24f, 0.70f, 0.73f, walnut);
        Box("DoorLine", cx - 0.004f, cx + 0.004f, cy + 0.22f, cy + 0.226f, 0.12f, 0.64f, walnut);
        Box("KnobL", cx + 0.03f, cx + 0.05f, cy + 0.22f, cy + 0.24f, 0.38f, 0.40f, brass);
        Box("KnobR", cx - 0.05f, cx - 0.03f, cy + 0.22f, cy + 0.24f, 0.38f, 0.40f, brass);
        foreach (var (lx, ly) in new[] { (-0.27f, -0.2f), (0.27f, -0.2f), (-0.27f, 0.19f), (0.27f, 0.19f) })
            Box("Leg", cx + lx - 0.02f, cx + lx + 0.02f, cy + ly - 0.02f, cy + ly + 0.02f, 0f, 0.07f, walnut);

        // turntable: plinth, spinning platter with the record, tone arm
        Box("Plinth", cx - 0.23f, cx + 0.23f, cy - 0.17f, cy + 0.17f, 0.73f, 0.80f, walnut);
        float px = cx + 0.03f, py = cy;
        var platter = new GameObject("Platter").transform;
        platter.SetParent(root, false);
        platter.position = H(px, py, 0.80f);
        Disc("PlatterMetal", platter, px, py, 0.80f, 0.815f, 0.145f, metal);
        Disc("Record", platter, px, py, 0.815f, 0.821f, 0.138f, vinyl);
        Disc("Label", platter, px, py, 0.821f, 0.823f, 0.045f, label);
        Disc("Spindle", platter, px, py, 0.821f, 0.84f, 0.006f, metal);
        var label2 = Box("LabelMark", px - 0.004f, px + 0.004f, py + 0.01f, py + 0.04f, 0.8231f, 0.8236f, brass); // so the spin shows
        label2.transform.SetParent(platter, true);
        Disc("ArmBase", root, cx - 0.17f, cy + 0.11f, 0.80f, 0.85f, 0.025f, metal);
        var arm = Box("ToneArm", 0, 0, 0, 0, 0, 0, metal);
        Vector3 a = H(cx - 0.17f, cy + 0.11f, 0.845f), b = H(px - 0.07f, py - 0.06f, 0.832f);
        arm.transform.position = (a + b) / 2f;
        arm.transform.rotation = Quaternion.LookRotation(b - a);
        arm.transform.localScale = new Vector3(0.012f, 0.012f, (b - a).magnitude);
        Box("Headshell", px - 0.085f, px - 0.055f, py - 0.075f, py - 0.045f, 0.824f, 0.834f, metal);

        spot.platter = platter;
        spot.title = "THE OUD";
        spot.promptText = "Look at the record player";
    }

    static void Table(string name, float x0, float x1, float y0, float y1, float height, Material wood)
    {
        var t = new GameObject(name).transform;
        t.SetParent(world, true);
        void Part(string n, float a0, float a1, float b0, float b1, float z0, float z1)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(t, false);
            go.transform.position = H((a0 + a1) / 2f, (b0 + b1) / 2f, (z0 + z1) / 2f);
            go.transform.localScale = new Vector3(Mathf.Abs(a1 - a0), Mathf.Abs(z1 - z0), Mathf.Abs(b1 - b0));
            go.GetComponent<Renderer>().sharedMaterial = wood;
        }
        Part("Top", x0, x1, y0, y1, height - 0.04f, height);
        float l = 0.05f;
        Part("Leg1", x0 + 0.03f, x0 + 0.03f + l, y0 + 0.03f, y0 + 0.03f + l, 0f, height - 0.04f);
        Part("Leg2", x1 - 0.03f - l, x1 - 0.03f, y0 + 0.03f, y0 + 0.03f + l, 0f, height - 0.04f);
        Part("Leg3", x0 + 0.03f, x0 + 0.03f + l, y1 - 0.03f - l, y1 - 0.03f, 0f, height - 0.04f);
        Part("Leg4", x1 - 0.03f - l, x1 - 0.03f, y1 - 0.03f - l, y1 - 0.03f, 0f, height - 0.04f);
        Part("Apron", x0 + 0.03f, x1 - 0.03f, y0 + 0.03f, y1 - 0.03f, height - 0.14f, height - 0.04f);
    }

    // ================================================================== walls

    static void Boundaries()
    {
        var root = new GameObject("InvisibleWalls").transform;
        root.SetParent(world, true);
        void Wall(string n, Vector3 c, Vector3 s)
        {
            var go = new GameObject(n);
            go.transform.SetParent(root, false);
            go.transform.position = c;
            go.AddComponent<BoxCollider>().size = s;
        }
        // Courtyard: keep the player on the paving (x -5.2..2.9, z -2.9..2.3).
        float y = CourtFloor + 1.5f;
        Wall("Court_W", new Vector3(-5.3f, y, -0.3f), new Vector3(0.2f, 4f, 6f));
        Wall("Court_E", new Vector3(3.0f, y, -0.3f), new Vector3(0.2f, 4f, 6f));
        Wall("Court_S", new Vector3(-1.15f, y, -3.0f), new Vector3(8.5f, 4f, 0.2f));
        Wall("Court_N", new Vector3(-1.15f, y, 2.35f), new Vector3(8.5f, 4f, 0.2f));
        // Connecting room: floor and walls.
        Wall("Room_Floor", R(0, 0, -0.1f), new Vector3(3f, 0.2f, 4.5f));
        Wall("Room_W", R(-1.33f, 0, 1.5f), new Vector3(0.1f, 3f, 4.5f));
        Wall("Room_E", R(1.18f, 0, 1.5f), new Vector3(0.1f, 3f, 4.5f));
        Wall("Room_N", R(0, 2.02f, 1.5f), new Vector3(3f, 3f, 0.1f));
        Wall("Room_S", R(0, -2.17f, 1.5f), new Vector3(3f, 3f, 0.1f));
        // Main hall: floor and walls.
        Wall("Hall_Floor", H(4f, 0f, -0.15f), new Vector3(14f, 0.2f, 8f));
        Wall("Hall_W", H(-1.5f, 0f, 1.5f), new Vector3(0.1f, 3f, 6f));
        Wall("Hall_E", H(9.55f, 0f, 1.5f), new Vector3(0.1f, 3f, 6f));
        Wall("Hall_N", H(4f, 2.92f, 1.5f), new Vector3(12f, 3f, 0.1f));
        Wall("Hall_S", H(4f, -2.98f, 1.5f), new Vector3(12f, 3f, 0.1f));
    }

    // ================================================================== props

    static T Spot<T>(string name, Vector3 pos, bool sphere, float sphereRadius) where T : Interactable
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.SetParent(world, true);
        if (sphere) { var sc = go.AddComponent<SphereCollider>(); sc.radius = sphereRadius; sc.isTrigger = true; }
        else { var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; }
        return go.AddComponent<T>();
    }

    static void Collect(GameObject go, CollectItem.Kind kind, string prompt, VideoClip clip)
    {
        var c = go.AddComponent<CollectItem>();
        c.kind = kind; c.promptText = prompt; c.cutscene = clip; c.radius = 3f;
        if (clip != null) c.cutsceneWebFile = "BeirutHistory.mp4";
        c.foundSound = Clip("Assets/Audio/item_found.wav");
    }

    static void AddBox(GameObject go, float pad)
    {
        var b = new Bounds(go.transform.position, Vector3.zero);
        bool any = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        var bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = go.transform.InverseTransformPoint(b.center);
        Vector3 s = go.transform.InverseTransformVector(b.size);
        bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) + Vector3.one * pad / Mathf.Max(0.001f, go.transform.lossyScale.x);
    }

    static GameObject Prop(string name, Vector3 pos, float yaw, string label)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Props/{name}/{name}.fbx");
        if (model == null) { Debug.LogError($"Heritage: Assets/Props/{name}/{name}.fbx missing"); return new GameObject(name); }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.name = label;
        go.transform.SetParent(world, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        // Sit the model on its position (its lowest point at pos.y).
        var b = new Bounds(pos, Vector3.zero); bool any = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        if (any) go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var m = PropMaterial(name, mats[i].name);
                if (m != null) mats[i] = m;
                if (mats[i].name.EndsWith("glass")) r.enabled = mats.Length > 1;
            }
            r.sharedMaterials = mats;
        }
        return go;
    }

    static Material PropMaterial(string prop, string matName)
    {
        string key = prop + "|" + matName;
        if (propMats.TryGetValue(key, out var cached)) return cached;
        var lines = File.ReadAllLines("Assets/Props/materials.txt");
        foreach (var line in lines)
        {
            var p = line.Split('|');
            if (p.Length < 6 || p[0] != prop || p[1] != matName) continue;
            var c = p[2].Split(',');
            var color = new Color(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture),
                                  float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[3], System.Globalization.CultureInfo.InvariantCulture));
            float metal = float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture), smooth = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture);
            Texture2D tex = string.IsNullOrEmpty(p[5]) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Props/{prop}/{p[5]}");
            var m = Lit($"{prop}_{matName}", tex != null ? Color.white : color, tex, metal, smooth);
            if (color.a < 0.5f) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetColor("_BaseColor", new Color(1, 1, 1, 0)); }
            propMats[key] = m;
            return m;
        }
        return null;
    }

    static Material Lit(string name, Color color, Texture2D tex, float metal, float smooth)
    {
        Directory.CreateDirectory("Assets/Props/Materials");
        string path = $"Assets/Props/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static AudioSource Loop(GameObject go, string clip, float spatial)
    {
        var a = go.AddComponent<AudioSource>();
        a.clip = Clip(clip); a.loop = true; a.playOnAwake = false; a.spatialBlend = spatial; a.minDistance = 1.5f; a.maxDistance = 20f;
        return a;
    }

    static AudioSource OneShot(GameObject go, string clip)
    {
        var a = go.AddComponent<AudioSource>();
        a.clip = Clip(clip); a.playOnAwake = false; a.spatialBlend = 0.8f; a.minDistance = 1.5f; a.maxDistance = 20f;
        return a;
    }
}
