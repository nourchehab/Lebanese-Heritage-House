using UnityEngine;

/// <summary>
/// Courtyard nature sounds (birds, wind). Full volume in the courtyard, dimmed inside the house.
/// Volumes and fade time: Assets/Resources/SfxSettings.
/// </summary>
public class Ambience : MonoBehaviour
{
    AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (FindAnyObjectByType<Ambience>() != null) return;
        var go = new GameObject("Ambience");
        DontDestroyOnLoad(go);
        go.AddComponent<Ambience>();
    }

    void Awake()
    {
        source = Sfx.Source(gameObject, "ambience_courtyard", true);
        source.volume = 0f;
        if (source.clip != null) source.Play();
    }

    void Update()
    {
        var p = FirstPersonController.Instance;
        // The courtyard is at ground level; the rooms of the house sit far below it in the scene.
        bool outside = p == null || p.transform.position.y > -20f;
        var s = SfxSettings.I;
        float target = (outside ? s.ambienceOutside : s.ambienceInside) * s.master;
        float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, s.ambienceFade);
        source.volume = Mathf.MoveTowards(source.volume, target, step * Mathf.Max(s.ambienceOutside, 0.05f));
    }
}
