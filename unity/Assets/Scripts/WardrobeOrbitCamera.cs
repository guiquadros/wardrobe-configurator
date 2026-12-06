using UnityEngine;

public sealed class WardrobeOrbitCamera : MonoBehaviour
{
    private const float DefaultDistance = 5.35f;
    private const float DefaultYaw = 38f;
    private const float DefaultPitch = 18f;

    private Vector3 target;
    private float distance = DefaultDistance;
    private float yaw = DefaultYaw;
    private float pitch = DefaultPitch;

    public void SetTarget(Vector3 value)
    {
        target = value;
        ApplyTransform();
    }

    public void ResetView()
    {
        distance = DefaultDistance;
        yaw = DefaultYaw;
        pitch = DefaultPitch;
        ApplyTransform();
    }

    private void LateUpdate()
    {
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * 5f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 4f, -8f, 75f);
        }

        var scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            distance = Mathf.Clamp(distance - scroll * 1.25f, 2.2f, 8f);
        }

        ApplyTransform();
    }

    private void ApplyTransform()
    {
        var rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = target + rotation * new Vector3(0f, 0f, -distance);
        transform.LookAt(target);
    }
}
