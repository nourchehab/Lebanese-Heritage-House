using UnityEngine;
using UnityEngine.InputSystem;

// Simple viewer: WASD to move, Q/E down/up, hold the right mouse button to look around, Shift to go faster.
public class WalkAroundCamera : MonoBehaviour
{
    public float speed = 1.6f;
    public float lookSpeed = 0.12f;
    float yaw, pitch;

    void Start()
    {
        var e = transform.eulerAngles;
        yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    void Update()
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            var d = mouse.delta.ReadValue();
            yaw += d.x * lookSpeed;
            pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -85f, 85f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
        if (kb == null) return;
        var move = Vector3.zero;
        if (kb.wKey.isPressed) move += transform.forward;
        if (kb.sKey.isPressed) move -= transform.forward;
        if (kb.dKey.isPressed) move += transform.right;
        if (kb.aKey.isPressed) move -= transform.right;
        if (kb.eKey.isPressed) move += Vector3.up;
        if (kb.qKey.isPressed) move -= Vector3.up;
        float s = speed * (kb.leftShiftKey.isPressed ? 2.5f : 1f);
        transform.position += move * s * Time.deltaTime;
    }
}
