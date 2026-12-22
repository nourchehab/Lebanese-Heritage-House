using UnityEngine;

/// <summary>
/// A door the player uses with a click or E. The scanned doors are solid, so instead of
/// opening, it moves the player to <see cref="destination"/> (an empty object on the other
/// side, facing the way the player should look), with a short fade.
/// </summary>
public class DoorPortal : Interactable
{
    public enum Requirement { None, GuardDone, Doorknob }

    [Tooltip("Shown after the click hint, e.g. \"Go inside\".")]
    public string promptText = "Go through the door";
    [Tooltip("Where the player arrives. Its blue (forward) arrow is the direction they will face.")]
    public Transform destination;
    public Requirement requires = Requirement.None;
    [TextArea] public string lockedMessage = "The door is locked.";
    [Tooltip("Only usable from the side this object's blue (forward) arrow points to.")]
    public bool oneSided = true;

    public override string Prompt => promptText;

    public override bool CanInteract(Vector3 playerPosition)
    {
        if (!oneSided) return true;
        Vector3 offset = playerPosition - transform.position;
        offset.y = 0f;
        return Vector3.Dot(offset, transform.forward) > 0f;
    }

    bool Unlocked =>
        requires == Requirement.None
        || (requires == Requirement.GuardDone && GameState.GuardDone)
        || (requires == Requirement.Doorknob && GameState.HasDoorknob);

    public override void Interact()
    {
        if (destination == null || FirstPersonController.Instance == null) return;
        if (!Unlocked)
        {
            GameHUD.Instance?.ShowDialogue(new[] { new GameHUD.Line("", lockedMessage) });
            return;
        }
        Sfx.Play("door", SfxSettings.I.door); // persistent source: finishes while the next room appears
        GameFlow.Instance?.FadeThrough(() =>
            FirstPersonController.Instance.TeleportTo(destination.position, destination.eulerAngles.y));
        if (GameFlow.Instance == null) FirstPersonController.Instance.TeleportTo(destination.position, destination.eulerAngles.y);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        if (destination == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(FocusPosition, destination.position);
        Gizmos.DrawRay(destination.position + Vector3.up, destination.forward * 0.6f);
    }
}
