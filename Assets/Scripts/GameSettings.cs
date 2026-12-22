using UnityEngine;

/// <summary>
/// Game tuning in one place: edit the asset Assets/Resources/GameSettings in the Inspector.
/// </summary>
[CreateAssetMenu(fileName = "GameSettings", menuName = "Heritage/Game Settings")]
public class GameSettings : ScriptableObject
{
    [Tooltip("Length of the countdown, in minutes. It starts when the guardian finishes talking.")]
    [Min(1)] public float timeLimitMinutes = 60f;
    [Tooltip("How many real minutes that countdown actually lasts. 20 = the in-game hour passes in 20 real minutes (the clock runs 3 times faster).")]
    [Min(1)] public float realMinutes = 20f;
    /// <summary>In-game seconds that pass per real second.</summary>
    public float ClockSpeed => timeLimitMinutes / Mathf.Max(1f, realMinutes);
    [Tooltip("The clock warns the player when this many minutes are left (it also turns red under 5).")]
    public int[] warnAtMinutes = { 30, 15, 5, 1 };

    static GameSettings instance;
    public static GameSettings I
    {
        get
        {
            if (instance == null) instance = Resources.Load<GameSettings>("GameSettings");
            if (instance == null) instance = CreateInstance<GameSettings>();
            return instance;
        }
    }
}
