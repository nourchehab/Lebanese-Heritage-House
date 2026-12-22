using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The guardian of the house (ch08). The first time the player walks into the trigger zone
/// around him he plays this sequence, once:
///   1. look-back idle (checks nobody is around),
///   2. line 1 (guard) + dismissing gesture,
///   3. line 2 (narrator / player) while he stands in a neutral idle,
///   4. line 3 (guard) + dismissing gesture,
///   5. he starts walking and walks off towards the exit point, then disappears.
/// Each line waits for its audio clip to finish (clip length) plus a short pause. Everything
/// (clips, subtitles, speaker names, timings) can be edited in the Inspector.
/// Needs: an Animator with the Guard controller (states IdleLookBack, Dismiss, NeutralIdle,
/// StartWalk, WalkLoop) and a trigger collider on this object.
/// </summary>
[RequireComponent(typeof(Animator))]
public class GuardDialogue : MonoBehaviour
{
    [Serializable]
    public class Line
    {
        [Tooltip("Who says it: the guard (3D voice from the guard, Guard name) or the narrator/player (2D voice).")]
        public bool guardSpeaks = true;
        [Tooltip("Play the dismissing gesture with this line.")]
        public bool gesture = true;
        public AudioClip clip;
        [TextArea(2, 4)] public string subtitle;
        [Tooltip("Used if there is no clip (seconds).")]
        public float fallbackSeconds = 4f;
    }

    [Header("Speakers")]
    public string guardName = "Guard";
    public string narratorName = "Narrator";

    [Header("Dialogue")]
    public List<Line> lines = new List<Line>();
    [Tooltip("Pause between two lines (seconds).")]
    public float pauseBetweenLines = 0.3f;
    [Tooltip("How long the look-back idle plays before he talks. 0 = the whole clip once.")]
    public float lookBackSeconds = 0f;

    [Header("Audio")]
    [Tooltip("3D voice on the guard (his lines).")]
    public AudioSource guardVoice;
    [Tooltip("2D voice for the narrator line.")]
    public AudioSource narratorVoice;

    [Header("Turning")]
    [Tooltip("Degrees per second when he turns to face the player or the exit.")]
    public float turnSpeed = 140f;

    [Header("Player")]
    [Tooltip("Stop the player walking while he talks (the camera stays free).")]
    public bool lockPlayerMovement = true;

    [Header("Leaving")]
    [Tooltip("Where he walks to after the talk. Move this object to change his route.")]
    public Transform exitPoint;
    [Tooltip("Walking speed if root motion doesn't move him (metres per second, matches the steps).")]
    public float fallbackWalkSpeed = 0.95f;
    [Tooltip("Removed after this long out of the player's view while walking away (seconds).")]
    public float hideWhenUnseenFor = 1.5f;

    [Header("Animator state names")]
    public string lookBackState = "IdleLookBack";
    public string gestureState = "Dismiss";
    public string neutralState = "NeutralIdle";
    public string startWalkState = "StartWalk";
    public string walkLoopState = "WalkLoop";

    Animator animator;
    bool triggered, facePlayer, walking;
    Vector3 lastPos;
    float unseenTime, stuckTime;
    Renderer[] renderers;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.Update(0f); // put him in his idle pose straight away (never a T-pose, even for a frame)
        renderers = GetComponentsInChildren<Renderer>();
    }

    void OnTriggerEnter(Collider other) => TryStart(other);

    // Also checked while the player stays inside, so a player who starts the game
    // already standing next to the guard is greeted once the title screen closes.
    void OnTriggerStay(Collider other) => TryStart(other);

    void TryStart(Collider other)
    {
        if (triggered) return;
        if (other.GetComponentInParent<FirstPersonController>() == null) return;
        if (GameFlow.Instance != null && (GameFlow.Instance.MenuOpen || GameFlow.Instance.PlayingTime < 1f)) return;
        triggered = true; // never again, even if the player leaves and comes back
        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        var player = FirstPersonController.Instance;
        if (lockPlayerMovement && player != null) player.MovementLocked = true;

        // 1. Look behind him to check that nobody is around.
        animator.CrossFadeInFixedTime(lookBackState, 0.2f);
        float look = lookBackSeconds > 0f ? lookBackSeconds : ClipLength(lookBackState, 3f);
        yield return new WaitForSeconds(look);

        // 2-4. The three lines. He turns to face the player from now on.
        facePlayer = true;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            animator.CrossFadeInFixedTime(line.gesture && line.guardSpeaks ? gestureState : neutralState, 0.25f);
            var source = line.guardSpeaks ? guardVoice : narratorVoice;
            float length = line.fallbackSeconds;
            if (line.clip != null && source != null)
            {
                source.clip = line.clip;
                source.Play();
                length = line.clip.length;
            }
            SubtitleUI.Instance?.Show(line.guardSpeaks ? guardName : narratorName, line.subtitle);
            yield return new WaitForSeconds(length);
            SubtitleUI.Instance?.Hide();
            if (i < lines.Count - 1) yield return new WaitForSeconds(pauseBetweenLines);
        }
        SubtitleUI.Instance?.Hide();
        facePlayer = false;

        if (player != null) player.MovementLocked = false;
        GameFlow.Instance?.OnGuardFinished();

        // 5. Leave: turn towards the exit, start walking, keep walking until out of sight.
        animator.CrossFadeInFixedTime(neutralState, 0.2f);
        Footsteps(true); // his steps, heard from where he is (3D), while he turns and walks away
        if (exitPoint != null)
        {
            float t = 0f;
            while (t < 1.5f && Mathf.Abs(YawTo(exitPoint.position)) > 3f) { TurnTowards(exitPoint.position); t += Time.deltaTime; yield return null; }
        }
        animator.applyRootMotion = true;
        animator.CrossFadeInFixedTime(startWalkState, 0.15f); // StartWalk -> WalkLoop is in the controller
        walking = true;
        lastPos = transform.position;
    }

    AudioSource steps;

    void Footsteps(bool on)
    {
        if (steps == null)
        {
            steps = Sfx.Source(gameObject, "walking", true, spatial: true);
            steps.pitch = 0.9f; // a heavier step than the player's
            steps.minDistance = 2f; steps.maxDistance = 18f;
        }
        steps.volume = SfxSettings.I.walking * SfxSettings.I.master;
        if (on && !steps.isPlaying) steps.Play();
        else if (!on) steps.Stop();
    }

    void OnDisable() { if (steps != null) steps.Stop(); }

    void Update()
    {
        if (facePlayer && FirstPersonController.Instance != null)
            TurnTowards(FirstPersonController.Instance.transform.position);

        if (!walking) return;
        if (exitPoint != null) TurnTowards(exitPoint.position);

        // If root motion isn't moving him (e.g. an in-place clip), move him at walking pace.
        float moved = (transform.position - lastPos).magnitude;
        if (moved < 0.0005f && animator.GetCurrentAnimatorStateInfo(0).IsName(walkLoopState)) stuckTime += Time.deltaTime; else stuckTime = 0f;
        if (stuckTime > 0.3f) transform.position += transform.forward * fallbackWalkSpeed * Time.deltaTime;
        lastPos = transform.position;

        bool passedExit = exitPoint != null && Vector3.Dot(exitPoint.position - transform.position, transform.forward) < 0f
                          && Flat(exitPoint.position - transform.position).magnitude < 1.5f;
        unseenTime = IsVisible() ? 0f : unseenTime + Time.deltaTime;
        bool farEnough = FirstPersonController.Instance == null
                         || Flat(transform.position - FirstPersonController.Instance.transform.position).magnitude > 4f;
        if (passedExit || (unseenTime > hideWhenUnseenFor && farEnough)) gameObject.SetActive(false);
    }

    bool IsVisible()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
        foreach (var r in renderers)
            if (r != null && r.enabled && GeometryUtility.TestPlanesAABB(planes, r.bounds)) return true;
        return false;
    }

    void TurnTowards(Vector3 target)
    {
        float yaw = YawTo(target);
        float step = Mathf.Clamp(yaw, -turnSpeed * Time.deltaTime, turnSpeed * Time.deltaTime);
        transform.Rotate(0f, step, 0f, Space.World);
    }

    float YawTo(Vector3 target)
    {
        Vector3 d = Flat(target - transform.position);
        if (d.sqrMagnitude < 0.0001f) return 0f;
        return Vector3.SignedAngle(Flat(transform.forward), d, Vector3.up);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    float ClipLength(string state, float fallback)
    {
        var ctrl = animator.runtimeAnimatorController;
        if (ctrl == null) return fallback;
        foreach (var c in ctrl.animationClips) if (c != null && c.name == state) return c.length;
        return fallback;
    }

    void OnDrawGizmosSelected()
    {
        if (exitPoint == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position + Vector3.up, exitPoint.position + Vector3.up);
        Gizmos.DrawWireSphere(exitPoint.position, 0.3f);
    }
}
