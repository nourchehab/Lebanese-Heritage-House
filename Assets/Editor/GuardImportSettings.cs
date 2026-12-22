// Import settings for the guard (Mixamo ch08) and his animations, applied automatically when
// the files under Assets/Guard are imported.
//  - Every FBX is Rig > Humanoid. The animation FBXs are Mixamo "without skin" files of the
//    X Bot rig, so each one builds its avatar from its own skeleton ("Create From This Model");
//    Humanoid retargeting then plays them on ch08.
//  - Guard_Idle gives two clips: the look-back idle (whole clip) and a short neutral idle cut
//    from its calm end (head straight), used while the narrator speaks and between gestures.
//  - Guard_StartWalking gives StartWalk (whole clip, no loop) and WalkLoop (frames 45-87, one full
//    step cycle where both feet are in the same place at the start and the end; loop + loop pose).
//    Root position XZ stays in the motion (he walks forward with root motion); root rotation and
//    root Y are baked into the pose so he walks straight and stays on the ground.
using UnityEditor;
using UnityEngine;

public class GuardImportSettings : AssetPostprocessor
{
    bool IsGuard => assetPath.StartsWith("Assets/Guard/") && assetPath.EndsWith(".fbx");

    void OnPreprocessModel()
    {
        if (!IsGuard) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        if (assetPath.EndsWith("Ch08.fbx"))
        {
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
        else
        {
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }

    void OnPreprocessAnimation()
    {
        if (!IsGuard || assetPath.EndsWith("Ch08.fbx")) return;
        var mi = (ModelImporter)assetImporter;
        var defs = mi.defaultClipAnimations;
        if (defs == null || defs.Length == 0) return;
        var src = defs[0];
        int last = Mathf.RoundToInt(src.lastFrame);

        if (assetPath.EndsWith("Guard_Idle.fbx"))
            mi.clipAnimations = new[]
            {
                Clip(src, "IdleLookBack", 0, last, false, true, true, true),
                Clip(src, "NeutralIdle", Mathf.Max(0, last - 20), last, true, true, true, true),
            };
        else if (assetPath.EndsWith("Guard_Dismiss.fbx"))
            mi.clipAnimations = new[] { Clip(src, "Dismiss", 0, last, false, true, true, true) };
        else if (assetPath.EndsWith("Guard_StartWalking.fbx"))
            mi.clipAnimations = new[]
            {
                Clip(src, "StartWalk", 0, last, false, true, true, false),
                Clip(src, "WalkLoop", 45, Mathf.Min(87, last), true, true, true, false),
            };
    }

    static ModelImporterClipAnimation Clip(ModelImporterClipAnimation src, string name, float first, float last,
        bool loop, bool bakeRotation, bool bakeY, bool bakeXZ)
    {
        return new ModelImporterClipAnimation
        {
            name = name,
            takeName = src.takeName,
            firstFrame = first,
            lastFrame = last,
            loopTime = loop,
            loopPose = loop,
            lockRootRotation = bakeRotation,
            keepOriginalOrientation = true,
            lockRootHeightY = bakeY,
            keepOriginalPositionY = true,
            lockRootPositionXZ = bakeXZ,
            keepOriginalPositionXZ = true,
        };
    }
}
