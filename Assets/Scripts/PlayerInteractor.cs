using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// On the player: finds what the crosshair points at (an object with an <see cref="Interactable"/>
/// and a collider), shows "[Click / E] ..." and uses it on a click or E. Things without a
/// collider in view (e.g. doors) are found by distance and facing instead.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Tooltip("How far the crosshair reaches (metres).")]
    public float reach = 4.5f;
    [Range(0f, 1f)] public float facingThreshold = 0.75f;

    Camera cam;
    Interactable current;

    void Awake() => cam = GetComponentInChildren<Camera>();

    void Update()
    {
        var hud = GameHUD.Instance;
        bool busy = GameState.UIOpen || (hud != null && hud.DialogueOpen)
                    || (ItemRevealUI.Instance != null && ItemRevealUI.Instance.Busy)
                    || (GameFlow.Instance != null && GameFlow.Instance.MenuOpen)
                    || Cursor.lockState != CursorLockMode.Locked
                    // nothing can be used until the guardian has finished talking
                    || !GameState.GuardDone
                    || (FirstPersonController.Instance != null && FirstPersonController.Instance.MovementLocked)
                    || (SubtitleUI.Instance != null && SubtitleUI.Instance.Showing);
        if (busy) { current = null; hud?.SetPrompt(null); return; }

        current = FindTarget();
        hud?.SetPrompt(current != null ? current.Prompt : null);

        var kb = Keyboard.current; var mouse = Mouse.current;
        bool use = (kb != null && kb.eKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (current != null && use)
        {
            // Clicking an object (which opens its pop-up or mini-game) gives the button click;
            // doors have their own door sound.
            if (!(current is DoorPortal)) Sfx.Button();
            current.Interact();
        }
    }

    Interactable FindTarget()
    {
        if (cam == null) return null;
        // 1. What the crosshair is on.
        var ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            var it = hit.collider.GetComponentInParent<Interactable>();
            if (it != null && it.isActiveAndEnabled && it.CanInteract(transform.position)
                && hit.distance <= Mathf.Max(it.radius, 1.5f) + 1.5f) return it;
        }
        // 2. Otherwise the closest thing in front of the player within its radius.
        Vector3 eye = cam.transform.position, look = cam.transform.forward;
        Interactable best = null;
        float bestScore = float.MinValue;
        foreach (var it in Interactable.All)
        {
            if (!it.isActiveAndEnabled || !it.CanInteract(transform.position)) continue;
            Vector3 to = it.FocusPosition - eye;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            if (flat.magnitude > it.radius || Mathf.Abs(to.y) > 3f) continue;
            float facing = Vector3.Dot(look, to.normalized);
            if (facing < facingThreshold) continue;
            float score = facing - flat.magnitude * 0.2f;
            if (score > bestScore) { bestScore = score; best = it; }
        }
        return best;
    }
}
