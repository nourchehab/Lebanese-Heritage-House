using UnityEngine;

/// <summary>
/// The record player in the main hall. Its record spins while the oud music plays; clicking it
/// tells the player about the oud and lets them turn the music off (or on again).
/// </summary>
public class RecordPlayerSpot : InfoSpot
{
    public Transform platter;
    [Tooltip("Turns per minute of the record (33 1/3 for an LP).")]
    public float rpm = 33.3f;

    public override string Prompt => Music.On ? "Look at the record player (music playing)" : "Look at the record player (music off)";

    public override void Interact()
    {
        PopupUI.Instance.Show(title, GameTexts.Oud);
        PopupUI.Instance.SetAction(() => Music.On ? "Turn the music off" : "Turn the music on", () => Music.Instance?.Toggle());
    }

    void Update()
    {
        if (platter != null && Music.On) platter.Rotate(Vector3.up, rpm * 6f * Time.deltaTime, Space.Self);
    }
}
