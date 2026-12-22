using UnityEngine;

/// <summary>Keeps a quad turned toward the camera (used for the soft halos of the ambient lights).</summary>
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, Vector3.up);
    }
}
