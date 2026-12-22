using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sound effects from Assets/Resources/SFX. One-shots play on a source that lives across
/// scene loads, so a sound started by a click still finishes when the click closes a window,
/// changes room or reloads the scene.
/// </summary>
public static class Sfx
{
    static AudioSource source;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out var c) || c == null)
        {
            c = Resources.Load<AudioClip>("SFX/" + name);
            clips[name] = c;
        }
        return c;
    }

    /// <summary>Plays a sound once (2D) at the given volume (times the master volume).</summary>
    public static void Play(string name, float volume)
    {
        var clip = Clip(name);
        if (clip == null) return;
        if (source == null)
        {
            var go = new GameObject("SFX");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true; // still heard on the pause screen
        }
        source.PlayOneShot(clip, volume * SfxSettings.I.master);
    }

    /// <summary>The shared click sound of every button.</summary>
    public static void Button() => Play("button", SfxSettings.I.button);

    /// <summary>A dedicated source on an object, for sounds that loop or must be stopped/restarted.</summary>
    public static AudioSource Source(GameObject host, string clipName, bool loop, bool spatial = false)
    {
        var s = host.AddComponent<AudioSource>();
        s.clip = Clip(clipName);
        s.loop = loop;
        s.playOnAwake = false;
        s.spatialBlend = spatial ? 1f : 0f;
        if (spatial) { s.minDistance = 1.5f; s.maxDistance = 15f; s.rolloffMode = AudioRolloffMode.Linear; }
        return s;
    }
}
