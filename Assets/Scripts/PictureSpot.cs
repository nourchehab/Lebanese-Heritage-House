using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Assem Salam's picture: a click zooms in on it. When the oculus is fixed it slides aside,
/// revealing the doorknob behind it.
/// </summary>
public class PictureSpot : InfoSpot
{
    public Transform frame;
    public Vector3 slideBy = new Vector3(0.45f, -0.05f, 0f);
    public GameObject doorknob;
    public AudioSource slideSound;
    bool shifted;

    void Start() { if (doorknob != null) doorknob.SetActive(false); }

    public override void Interact() => PopupUI.Instance.Show(title, new[] { text }, picture);

    public void Shift()
    {
        if (shifted) return;
        shifted = true;
        StartCoroutine(Slide());
    }

    IEnumerator Slide()
    {
        if (doorknob != null) doorknob.SetActive(true);
        if (slideSound != null) slideSound.Play();
        Vector3 a = frame.localPosition, b = a + frame.localRotation * slideBy;
        Quaternion ra = frame.localRotation, rb = ra * Quaternion.Euler(0, 0, -8f);
        for (float t = 0; t < 1.2f; t += Time.deltaTime)
        {
            float u = Mathf.SmoothStep(0, 1, t / 1.2f);
            frame.localPosition = Vector3.Lerp(a, b, u);
            frame.localRotation = Quaternion.Slerp(ra, rb, u);
            yield return null;
        }
        frame.localPosition = b; frame.localRotation = rb;
    }
}
