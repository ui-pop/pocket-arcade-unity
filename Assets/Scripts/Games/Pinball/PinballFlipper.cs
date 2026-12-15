using PocketArcade.Core;
using UnityEngine;

namespace PocketArcade.Games.Pinball
{
    /// <summary>
    /// 3D HingeJoint-driven pinball flipper with snappy spring response.
    /// </summary>
    public class PinballFlipper : MonoBehaviour
    {
        private HingeJoint _hinge;
        private float _restAngle;
        private float _pressedAngle;
        private bool _wasPressed;

        public void Configure(float restAngle, float pressedAngle)
        {
            _restAngle = restAngle;
            _pressedAngle = pressedAngle;

            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 2.5f;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            _hinge = gameObject.AddComponent<HingeJoint>();
            _hinge.axis = Vector3.up;
            _hinge.anchor = Vector3.zero;
            _hinge.useSpring = true;
            _hinge.useLimits = true;

            JointLimits limits = new JointLimits
            {
                min = Mathf.Min(restAngle, pressedAngle),
                max = Mathf.Max(restAngle, pressedAngle)
            };
            _hinge.limits = limits;

            ApplySpring(false);
        }

        public void SetPressed(bool pressed)
        {
            if (pressed && !_wasPressed)
            {
                ProceduralAudio.Instance?.Play(SfxType.Flipper, 0.45f);
            }
            _wasPressed = pressed;
            ApplySpring(pressed);
        }

        private void ApplySpring(bool pressed)
        {
            if (_hinge == null) return;
            JointSpring spring = new JointSpring
            {
                spring = 12000f,
                damper = 180f,
                targetPosition = pressed ? _pressedAngle : _restAngle
            };
            _hinge.spring = spring;
        }
    }
}
