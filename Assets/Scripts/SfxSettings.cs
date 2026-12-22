using UnityEngine;

/// <summary>
/// Volumes of every sound effect, in one place. Edit them on the asset
/// Assets/Resources/SfxSettings (select it in the Project window; changes apply even while playing).
/// </summary>
[CreateAssetMenu(fileName = "SfxSettings", menuName = "Heritage/Sound Settings")]
public class SfxSettings : ScriptableObject
{
    [Range(0, 1)] public float master = 1f;
    [Header("Player")]
    [Range(0, 1)] public float walking = 0.55f;
    [Header("Interface")]
    [Range(0, 1)] public float button = 0.8f;
    [Range(0, 1)] public float page = 0.9f;
    [Header("World")]
    [Range(0, 1)] public float door = 0.9f;
    [Range(0, 1)] public float fire = 0.8f;
    [Tooltip("Courtyard nature sounds while outside.")]
    [Range(0, 1)] public float ambienceOutside = 0.45f;
    [Tooltip("Courtyard nature sounds heard from inside the house (dimmed).")]
    [Range(0, 1)] public float ambienceInside = 0.08f;
    [Tooltip("Seconds the nature sounds take to dim or come back.")]
    public float ambienceFade = 1.5f;
    [Header("Music (oud record)")]
    [Tooltip("Loudest the music gets (in the main hall).")]
    [Range(0, 1)] public float musicVolume = 0.35f;
    [Tooltip("Share of that volume in each area.")]
    [Range(0, 1)] public float musicCourtyard = 0.25f;
    [Range(0, 1)] public float musicConnectingRoom = 0.6f;
    [Range(0, 1)] public float musicHall = 1f;
    [Header("Mini-games")]
    [Range(0, 1)] public float oculus = 0.9f;
    [Range(0, 1)] public float coinFlip = 0.9f;
    [Range(0, 1)] public float coinLand = 0.9f;

    static SfxSettings instance;
    public static SfxSettings I
    {
        get
        {
            if (instance == null) instance = Resources.Load<SfxSettings>("SfxSettings");
            if (instance == null) instance = CreateInstance<SfxSettings>(); // defaults if the asset is missing
            return instance;
        }
    }
}
