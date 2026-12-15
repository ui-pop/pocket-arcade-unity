using UnityEngine;

namespace PocketArcade.Games.Suika
{
    /// <summary>
    /// Attached to each 3D fruit sphere in Suika Game to handle merge detection and pop animation.
    /// </summary>
    public class SuikaFruit : MonoBehaviour
    {
        public int Tier { get; private set; }
        public bool IsMerging { get; set; }
        public float Age { get; private set; }

        private SuikaGame _game;
        private float _popTimer;
        private Vector3 _targetScale;

        public void Init(SuikaGame game, int tier, float targetDiameter, bool popEffect)
        {
            _game = game;
            Tier = tier;
            IsMerging = false;
            Age = 0f;
            _targetScale = Vector3.one * targetDiameter;

            if (popEffect)
            {
                transform.localScale = _targetScale * 0.55f;
                _popTimer = 0.18f;
            }
            else
            {
                transform.localScale = _targetScale;
            }
        }

        private void Update()
        {
            Age += Time.deltaTime;
            if (_popTimer > 0f)
            {
                _popTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(_popTimer / 0.18f);
                float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
                transform.localScale = _targetScale * Mathf.Lerp(0.55f, overshoot, t);
                if (_popTimer <= 0f)
                {
                    transform.localScale = _targetScale;
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsMerging || _game == null) return;

            SuikaFruit other = collision.gameObject.GetComponent<SuikaFruit>();
            if (other == null || other.IsMerging) return;
            if (other.Tier != Tier) return;

            // Deterministic tie-breaker so only one of the two fruits requests the merge
            if (GetInstanceID() < other.GetInstanceID())
            {
                _game.RequestMerge(this, other);
            }
        }
    }
}
