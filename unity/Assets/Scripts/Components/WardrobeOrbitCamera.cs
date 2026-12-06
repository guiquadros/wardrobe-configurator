using UnityEngine;

namespace WardrobeConfigurator.Components
{
    public sealed class WardrobeOrbitCamera : MonoBehaviour
    {
        // Matches the front-right, lightly elevated editorial angle used by the web preview.
        // ApplyTransform orbits from -Z, so 216° places this camera at +X / +Z.
        private const float defaultDistance = 6.35f;
        private const float defaultYaw = 216f;
        private const float defaultPitch = 12f;

        private float _distance = defaultDistance;
        private float _pitch = defaultPitch;
        private float _yaw = defaultYaw;
        private Vector3 _target;

        private void LateUpdate()
        {
            if (Input.GetMouseButton(1))
            {
                _yaw += Input.GetAxis("Mouse X") * 5f;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 4f, -8f, 75f);
            }

            var scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f) _distance = Mathf.Clamp(_distance - scroll * 1.25f, 2.2f, 8f);

            ApplyTransform();
        }

        public void SetTarget(Vector3 value)
        {
            _target = value;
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
            transform.position = _target + rotation * new Vector3(0f, 0f, -_distance);
            transform.LookAt(_target);
        }
    }
}