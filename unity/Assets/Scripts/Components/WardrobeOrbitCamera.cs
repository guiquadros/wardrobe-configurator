using UnityEngine;

namespace WardrobeConfigurator.Components
{
    [RequireComponent(typeof(Camera))]
    public sealed class WardrobeOrbitCamera : MonoBehaviour
    {
        // Matches the front-right, lightly elevated editorial angle used by the web preview.
        // A more frontal angle keeps both doors at similar apparent widths.
        private const float defaultDistance = 5.5f;
        private const float defaultYaw = 175f;
        private const float defaultPitch = 2.25f;

        private float _distance = defaultDistance;
        private float _horizontalOffsetRatio;
        private float _pitch = defaultPitch;
        private float _yaw = defaultYaw;
        private Vector3 _target;
        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (Input.GetMouseButton(1))
            {
                _yaw += Input.GetAxis("Mouse X") * 5f;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 4f, -8f, 75f);
            }

            var scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                _distance = Mathf.Clamp(_distance - scroll * 1.25f, 2.2f, 8f);
            }

            ApplyTransform();
        }

        public void SetTarget(Vector3 value)
        {
            _target = value;
            ApplyTransform();
        }

        public void SetViewportHorizontalOffsetRatio(float value)
        {
            _horizontalOffsetRatio = value;
            ApplyTransform();
        }

        public void ResetView()
        {
            _distance = defaultDistance;
            _yaw = defaultYaw;
            _pitch = defaultPitch;
            ApplyTransform();
        }

        private void ApplyTransform()
        {
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var viewHeight = 2f * _distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var horizontalOffset = _horizontalOffsetRatio * Screen.width * viewHeight / Mathf.Max(1f, Screen.height);
            var lookTarget = _target - rotation * Vector3.right * horizontalOffset;
            transform.position = lookTarget + rotation * new Vector3(0f, 0f, -_distance);
            transform.LookAt(lookTarget);
        }
    }
}