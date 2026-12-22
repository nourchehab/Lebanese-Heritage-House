using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>The traditional heater: a click lights it up (flame, glow, sound) and shows its text.</summary>
public class HeaterSpot : InfoSpot
{
    public Light glow;
    public GameObject flame;
    public AudioSource ignite;

    [Tooltip("Seconds the heater burns before it goes out by itself.")]
    public float burnSeconds = 15f;

    AudioSource fireSound;
    Coroutine burning;

    public override void Interact()
    {
        SetOn(!GameState.HeaterOn);
        if (GameState.HeaterOn && ignite != null) ignite.Play();
        if (GameState.HeaterOn) PopupUI.Instance.Show(title, new[] { text });
    }

    void SetOn(bool on)
    {
        GameState.HeaterOn = on;
        if (glow != null) glow.enabled = on;
        if (flame != null) flame.SetActive(on);
        if (fireSound == null) fireSound = Sfx.Source(gameObject, "fire", true, spatial: true);
        if (burning != null) { StopCoroutine(burning); burning = null; }
        if (on)
        {
            fireSound.volume = SfxSettings.I.fire * SfxSettings.I.master;
            fireSound.Play();
            burning = StartCoroutine(BurnOut());
        }
        else fireSound.Stop();
    }

    IEnumerator BurnOut()
    {
        yield return new WaitForSeconds(burnSeconds);
        burning = null;
        SetOn(false);
    }

    float baseIntensity = -1f;

    Vector3 flameScale;

    void Update()
    {
        if (!GameState.HeaterOn) return;
        float f = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, 0.3f); // a gentle flicker
        if (glow != null)
        {
            if (baseIntensity < 0f) baseIntensity = glow.intensity;
            glow.intensity = baseIntensity * f;
        }
        if (flame != null && flame.transform.childCount > 0)
        {
            var t = flame.transform.GetChild(0);
            if (flameScale == Vector3.zero) flameScale = t.localScale;
            t.localScale = new Vector3(flameScale.x * (0.95f + 0.05f * f), flameScale.y * f, flameScale.z);
        }
    }

    public override string Prompt => GameState.HeaterOn ? "Turn the heater off" : promptText;
}
