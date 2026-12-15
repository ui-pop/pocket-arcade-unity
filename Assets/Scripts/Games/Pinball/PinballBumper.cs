using System;
using PocketArcade.Core;
using UnityEngine;

namespace PocketArcade.Games.Pinball
{
    /// <summary>
    /// 3D neon bumper / target that bounces the pinball, flashes emission, and awards points.
    /// </summary>
    public class PinballBumper : MonoBehaviour
    {
        private float _bounceForce;
        private int _points;
        private Action<int> _onScore;
        private Material _mat;
        private Color _baseEmission;
        private Vector3 _baseScale;
        private float _flashTimer;

        public void Configure(float bounceForce, int points, Color glowColor, Action<int> onScore)
        {
            _bounceForce = bounceForce;
            _points = points;
            _onScore = onScore;
            _baseScale = transform.localScale;
            _baseEmission = glowColor * 0.45f;

            Renderer rend = GetComponent<Renderer>();
            if (rend != null)
            {
                _mat = rend.material;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            Rigidbody ballRb = collision.rigidbody;
            if (ballRb == null) return;

            Vector3 pushDir = (collision.transform.position - transform.position);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = Vector3.forward;
            pushDir.Normalize();

            ballRb.AddForce(pushDir * _bounceForce, ForceMode.Impulse);
            _flashTimer = 0.18f;
            transform.localScale = _baseScale * 1.18f;

            ProceduralAudio.Instance?.Play(SfxType.Bumper, 0.55f, 0.1f);
            _onScore?.Invoke(_points);
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_flashTimer / 0.18f);
                transform.localScale = Vector3.Lerp(_baseScale, _baseScale * 1.18f, t);
                if (_mat != null && _mat.HasProperty("_EmissionColor"))
                {
                    _mat.SetColor("_EmissionColor", Color.Lerp(_baseEmission, _baseEmission * 3.5f, t));
                }
            }
        }
    }
}
