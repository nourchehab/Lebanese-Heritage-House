using UnityEngine;

/// <summary>
/// The background oud music (from the record player in the main hall). It plays from the start,
/// quiet in the courtyard, louder in the connecting room and loudest in the main hall, always
/// kept low enough to stay in the background. The record player turns it on and off.
/// Volumes: Assets/Resources/SfxSettings (Music). The music file: Assets/Resources/SFX/oud_music.
/// </summary>
public class Music : MonoBehaviour
{
    public static Music Instance { get; private set; }
    /// <summary>Whether the record is playing (on by default; kept if the game restarts).</summary>
    public static bool On = true;

    AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("Music");
        DontDestroyOnLoad(go);
        go.AddComponent<Music>();
    }

    void Awake()
    {
        Instance = this;
        source = Sfx.Source(gameObject, "oud_music", true);
        source.volume = 0f;
        if (source.clip != null) source.Play();
    }

    public void Toggle() => On = !On;

    void Update()
    {
        var s = SfxSettings.I;
        float area = s.musicHall;
        var p = FirstPersonController.Instance;
        if (p != null)
        {
            float y = p.transform.position.y;          // the three areas sit at different heights in the scene
            area = y > -20f ? s.musicCourtyard : y > -90f ? s.musicConnectingRoom : s.musicHall;
        }
        float target = On ? s.musicVolume * area * s.master : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * 0.25f);
    }
}
