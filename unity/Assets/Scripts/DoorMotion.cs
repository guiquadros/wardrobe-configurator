using UnityEngine;

namespace WardrobeConfigurator
{
    public sealed partial class WardrobeDemoBootstrap
    {
        private sealed class DoorMotion
        {
            private readonly bool _animateRotation;
            private readonly Vector3 _closedPosition;
            private readonly Quaternion _closedRotation;
            private readonly float _damping;
            private readonly Vector3 _openPosition;
            private readonly Quaternion _openRotation;
            private readonly Transform _target;

            private DoorMotion(Transform target, Quaternion openRotation, float damping, bool startOpen)
            {
                _target = target;
                _animateRotation = true;
                _closedRotation = target.localRotation;
                _openRotation = openRotation;
                _damping = damping;
                if (startOpen) target.localRotation = openRotation;
            }

            private DoorMotion(Transform target, Vector3 openPosition, float damping, bool startOpen)
            {
                _target = target;
                _animateRotation = false;
                _closedPosition = target.localPosition;
                _openPosition = openPosition;
                _damping = damping;
                if (startOpen) target.localPosition = openPosition;
            }

            public static DoorMotion ForRotation(Transform target, Quaternion openRotation, float damping,
                bool startOpen)
            {
                return new DoorMotion(target, openRotation, damping, startOpen);
            }

            public static DoorMotion ForPosition(Transform target, Vector3 openPosition, float damping, bool startOpen)
            {
                return new DoorMotion(target, openPosition, damping, startOpen);
            }

            public void Tick(bool open, float deltaTime)
            {
                var blend = 1f - Mathf.Exp(-_damping * deltaTime);
                if (_animateRotation)
                    _target.localRotation =
                        Quaternion.Slerp(_target.localRotation, open ? _openRotation : _closedRotation, blend);
                else
                    _target.localPosition =
                        Vector3.Lerp(_target.localPosition, open ? _openPosition : _closedPosition, blend);
            }
        }
    }
}