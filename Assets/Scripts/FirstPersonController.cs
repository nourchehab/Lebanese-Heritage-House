using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// First-person player: WASD to walk, mouse to look, Shift to walk faster.
/// Esc frees the mouse cursor; click in the game view to capture it again.
/// Stops at ledges (e.g. the edge of the courtyard paving) instead of falling off.
/// Needs a CharacterController on the same object and a Camera as a child.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public static FirstPersonController Instance { get; private set; }

    [Header("Movement")]
    public float walkSpeed = 2.2f;
    public float runSpeed = 4.0f;
    public float gravity = 15f;

    [Header("Looking")]
    [Tooltip("Degrees turned per pixel of mouse movement.")]
    public float mouseSensitivity = 0.12f;
    public float maxPitch = 85f;
    public Transform cameraPivot;

    [Header("Ledges")]
    [Tooltip("Stop the player at drops deeper than this (metres).")]
    public float maxDrop = 0.6f;
    public LayerMask groundMask = ~0;

    /// <summary>When true (menus, pop-ups, item reveals) the player can't move or look.</summary>
    public bool InputLocked { get; set; }

    /// <summary>When true (e.g. while the guard talks) the player can't walk but can still look around.</summary>
    public bool MovementLocked { get; set; }

    CharacterController controller;
    float pitch;
    float verticalVelocity;
    bool wasLocked;
    int ignoreLookFrames;

    void Awake()
    {
        Instance = this;
        controller = GetComponent<CharacterController>();
        if (cameraPivot == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }
    }

    void Start() => SetCursorCaptured(GameFlow.Instance == null || !GameFlow.Instance.MenuOpen);

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void SetCursorCaptured(bool captured)
    {
        Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !captured;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        bool menuOpen = (GameFlow.Instance != null && GameFlow.Instance.MenuOpen) || GameState.UIOpen;
        if (GameFlow.Instance == null && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            SetCursorCaptured(false);
        else if (!menuOpen && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            SetCursorCaptured(true);

        bool canControl = !InputLocked && Cursor.lockState == CursorLockMode.Locked;

        // Ignore mouse movement for a few frames after the cursor is captured:
        // the cursor jumping to the screen centre would otherwise spin the view.
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        if (locked && !wasLocked) ignoreLookFrames = 3;
        wasLocked = locked;

        // Look
        if (canControl && mouse != null)
        {
            Vector2 raw = mouse.delta.ReadValue();
            if (ignoreLookFrames > 0) { ignoreLookFrames--; raw = Vector2.zero; }
            raw = Vector2.ClampMagnitude(raw, 200f); // drop sudden spikes
            Vector2 delta = raw * mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
            if (cameraPivot != null) cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        // Walk
        Vector3 move = Vector3.zero;
        if (canControl && !MovementLocked && keyboard != null)
        {
            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            float z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                    - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            Vector3 input = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
            float speed = keyboard.leftShiftKey.isPressed ? runSpeed : walkSpeed;
            move = transform.TransformDirection(input) * speed * Time.deltaTime;
        }

        // Don't walk off ledges: only allow the step if there is ground below it.
        if (move.sqrMagnitude > 0f && controller.isGrounded && !HasGroundAt(transform.position + move))
        {
            // Try sliding along the ledge one axis at a time.
            Vector3 alongX = new Vector3(move.x, 0f, 0f), alongZ = new Vector3(0f, 0f, move.z);
            if (HasGroundAt(transform.position + alongX)) move = alongX;
            else if (HasGroundAt(transform.position + alongZ)) move = alongZ;
            else move = Vector3.zero;
        }

        // Gravity
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity -= gravity * Time.deltaTime;
        move.y = verticalVelocity * Time.deltaTime;

        controller.Move(move);
        UpdateFootsteps();
    }

    // Footsteps: the "walking" sound loops while the player walks on the ground and stops at once
    // when they stand still, leave the ground or the game is paused. Volume: SfxSettings.walking.
    AudioSource footsteps;
    float airTime;

    void UpdateFootsteps()
    {
        if (footsteps == null) footsteps = Sfx.Source(gameObject, "walking", true);
        Vector3 v = controller.velocity; v.y = 0f;
        airTime = controller.isGrounded ? 0f : airTime + Time.deltaTime;
        bool paused = Time.timeScale == 0f || (GameFlow.Instance != null && GameFlow.Instance.MenuOpen);
        bool walking = !paused && airTime < 0.1f && v.magnitude > 0.2f && v.magnitude < 15f;
        footsteps.volume = SfxSettings.I.walking * SfxSettings.I.master;
        if (walking) { if (!footsteps.isPlaying) footsteps.Play(); }
        else if (footsteps.isPlaying) footsteps.Stop();
    }

    bool HasGroundAt(Vector3 position)
    {
        // Feet of the capsule at the candidate position.
        Vector3 feet = position + controller.center - Vector3.up * (controller.height * 0.5f);
        Vector3 origin = feet + Vector3.up * (controller.stepOffset + 0.05f);
        float distance = controller.stepOffset + 0.05f + maxDrop;
        return Physics.Raycast(origin, Vector3.down, distance, groundMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Moves the player instantly (used by doors), facing the given direction.</summary>
    public void TeleportTo(Vector3 position, float yaw)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        verticalVelocity = 0f;
        controller.enabled = true;
    }

    /// <summary>Turns the player and camera to look at a point.</summary>
    public void LookAt(Vector3 point)
    {
        Vector3 eye = cameraPivot != null ? cameraPivot.position : transform.position + Vector3.up * 1.6f;
        Vector3 d = point - eye;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -maxPitch, maxPitch);
        if (cameraPivot != null) cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
    }

    /// <summary>Editor test helper: stands the player next to a point (on free floor) looking at it.</summary>
    public bool StandNear(Vector3 point, float distance)
    {
        for (int i = 0; i < 16; i++)
        {
            float a = i * 22.5f * Mathf.Deg2Rad;
            for (float dist = distance; dist <= distance + 1.2f; dist += 0.4f)
            {
                Vector3 flat = point + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * dist;
                if (!Physics.Raycast(flat + Vector3.up * 2.5f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 feet = hit.point;
                if (Mathf.Abs(feet.y - (point.y - 0.0f)) > 2.5f) continue;
                float r = controller.radius;
                Vector3 bottom = feet + Vector3.up * (r + 0.1f), top = feet + Vector3.up * (controller.height - r);
                if (Physics.CheckCapsule(bottom, top, r, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                // the line of sight must be clear
                Vector3 eye = feet + Vector3.up * 1.6f;
                if (Physics.Linecast(eye, point, out var block, ~(1 << 2), QueryTriggerInteraction.Ignore) && (block.point - point).magnitude > 0.35f) continue;
                Vector3 centre = feet - (controller.center - Vector3.up * (controller.height * 0.5f));
                TeleportTo(centre, 0f);
                LookAt(point);
                return true;
            }
        }
        return false;
    }
}
