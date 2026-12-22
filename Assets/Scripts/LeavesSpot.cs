using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>The trees: a click makes the leaves rustle (a little shake and a sound) and shows the text.</summary>
public class LeavesSpot : InfoSpot
{
    public Transform[] branches;
    public AudioSource sound;
    bool shaking;

    public override void Interact()
    {
        if (!shaking) StartCoroutine(Rustle());
        if (sound != null) sound.Play();
        PopupUI.Instance.Show(title, new[] { text });
    }

    IEnumerator Rustle()
    {
        shaking = true;
        var start = new Quaternion[branches.Length];
        for (int i = 0; i < branches.Length; i++) if (branches[i] != null) start[i] = branches[i].localRotation;
        for (float t = 0; t < 2f; t += Time.deltaTime)
        {
            float a = Mathf.Sin(t * 18f) * 1.2f * (1f - t / 2f);
            for (int i = 0; i < branches.Length; i++)
                if (branches[i] != null) branches[i].localRotation = start[i] * Quaternion.Euler(a, 0f, a * 0.6f);
            yield return null;
        }
        for (int i = 0; i < branches.Length; i++) if (branches[i] != null) branches[i].localRotation = start[i];
        shaking = false;
    }
}
