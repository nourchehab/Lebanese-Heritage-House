using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>The courtyard fountain: a click makes it shoot out water (with its sound) and shows its text.</summary>
public class FountainSpot : InfoSpot
{
    public ParticleSystem water;
    public AudioSource sound;
    public float seconds = 10f;
    [Tooltip("Seconds of water to watch before the text appears.")]
    public float popupDelay = 2.5f;
    Coroutine running;
    bool popupPending;

    public override bool CanInteract(Vector3 playerPosition) => !popupPending;

    public override void Interact()
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Spray());
        StartCoroutine(PopupLater());
    }

    IEnumerator PopupLater()
    {
        popupPending = true;
        yield return new WaitForSeconds(popupDelay);
        popupPending = false;
        PopupUI.Instance.Show(title, new[] { text });
    }

    IEnumerator Spray()
    {
        if (water != null) water.Play(true);
        if (sound != null) { sound.volume = 0.8f; if (!sound.isPlaying) sound.Play(); }
        yield return new WaitForSeconds(seconds);
        if (water != null) water.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (sound != null)
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { sound.volume = Mathf.Lerp(0.8f, 0f, t / 1.5f); yield return null; }
        if (sound != null) sound.Stop();
        running = null;
    }
}
