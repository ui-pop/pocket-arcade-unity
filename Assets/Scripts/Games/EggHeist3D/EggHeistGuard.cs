using PocketArcade.Core;
using UnityEngine;

namespace PocketArcade.Games.EggHeist3D
{
    /// <summary>
    /// 3D patrolling Security Guard NPC that detects the player via vision cone + raycast and chases them.
    /// </summary>
    public class EggHeistGuard : MonoBehaviour
    {
        private Vector3[] _waypoints;
        private int _wpIndex;
        private float _patrolSpeed;
        private float _chaseSpeed;
        private float _visionRange;
        private float _visionHalfAngle;

        private GameObject _alertIcon;
        private Renderer _visorRenderer;
        private Material _patrolVisorMat;
        private Material _chaseVisorMat;
        private bool _isChasing;
        private float _loseSightTimer;

        public bool IsChasing => _isChasing;

        public void Configure(Vector3[] waypoints, float patrolSpeed, float chaseSpeed, float visionRange)
        {
            _waypoints = waypoints;
            _wpIndex = 0;
            _patrolSpeed = patrolSpeed;
            _chaseSpeed = chaseSpeed;
            _visionRange = visionRange;
            _visionHalfAngle = 58f;

            BuildVisuals();
            if (_waypoints.Length > 0)
            {
                transform.position = _waypoints[0];
            }
        }

        private void BuildVisuals()
        {
            Material uniformMat = MaterialHelper.CreateLit(new Color(0.82f, 0.16f, 0.20f), 0.35f, 0.1f);
            Material darkMat = MaterialHelper.CreateLit(new Color(0.14f, 0.15f, 0.20f), 0.3f, 0.2f);
            _patrolVisorMat = MaterialHelper.CreateLit(new Color(0.20f, 0.85f, 1f), 0.6f, 0.2f, new Color(0.1f, 0.6f, 0.9f));
            _chaseVisorMat = MaterialHelper.CreateLit(new Color(1f, 0.18f, 0.12f), 0.6f, 0.2f, new Color(1f, 0.1f, 0.05f));

            CreatePart("Body", new Vector3(0f, 1.0f, 0f), new Vector3(0.88f, 1.0f, 0.56f), uniformMat);
            CreatePart("Legs", new Vector3(0f, 0.32f, 0f), new Vector3(0.76f, 0.64f, 0.46f), darkMat);
            CreatePart("Head", new Vector3(0f, 1.80f, 0f), new Vector3(0.62f, 0.58f, 0.62f), darkMat);

            Transform visor = CreatePart("Visor", new Vector3(0f, 1.84f, 0.30f), new Vector3(0.50f, 0.18f, 0.08f), _patrolVisorMat);
            _visorRenderer = visor.GetComponent<Renderer>();

            // Vision floor indicator
            Transform cone = CreatePart("VisionIndicator", new Vector3(0f, 0.06f, 2.2f), new Vector3(2.8f, 0.04f, 4.0f),
                MaterialHelper.CreateTransparent(new Color(1f, 0.25f, 0.20f, 0.22f)));
            cone.name = "VisionCone";

            // Alert exclamation mark above head
            _alertIcon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _alertIcon.name = "AlertIcon";
            _alertIcon.transform.SetParent(transform, false);
            _alertIcon.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            _alertIcon.transform.localScale = new Vector3(0.18f, 0.55f, 0.18f);
            Object.Destroy(_alertIcon.GetComponent<Collider>());
            _alertIcon.GetComponent<Renderer>().material = _chaseVisorMat;
            _alertIcon.SetActive(false);
        }

        private Transform CreatePart(string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().material = mat;
            return go.transform;
        }

        public bool TickGuard(EggHeistPlayer player, bool playerInSafeZone, float dt)
        {
            if (player == null) return false;

            bool seesPlayer = false;
            if (!playerInSafeZone && player.InvulnTimer <= 0f)
            {
                Vector3 toPlayer = player.transform.position - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                // Guards notice player if close behind or within vision cone
                bool withinCone = dist < _visionRange && (dist < 2.8f || Vector3.Angle(transform.forward, toPlayer.normalized) < _visionHalfAngle);
                if (withinCone)
                {
                    Vector3 eyeOrigin = transform.position + Vector3.up * 1.2f;
                    Vector3 targetPos = player.transform.position + Vector3.up * 1.0f;
                    Vector3 rayDir = targetPos - eyeOrigin;
                    if (!Physics.Raycast(eyeOrigin, rayDir.normalized, out RaycastHit hit, rayDir.magnitude - 0.5f))
                    {
                        seesPlayer = true;
                    }
                    else if (hit.transform == player.transform)
                    {
                        seesPlayer = true;
                    }
                }
            }

            if (seesPlayer)
            {
                if (!_isChasing)
                {
                    ProceduralAudio.Instance?.Play(SfxType.Alert, 0.5f);
                }
                _isChasing = true;
                _loseSightTimer = 2.4f;
            }
            else if (_isChasing)
            {
                _loseSightTimer -= dt;
                if (playerInSafeZone || _loseSightTimer <= 0f)
                {
                    _isChasing = false;
                }
            }

            if (_alertIcon != null) _alertIcon.SetActive(_isChasing);
            if (_visorRenderer != null) _visorRenderer.material = _isChasing ? _chaseVisorMat : _patrolVisorMat;

            Vector3 target;
            float speed;
            if (_isChasing)
            {
                target = player.transform.position;
                speed = _chaseSpeed;
            }
            else
            {
                target = _waypoints[_wpIndex];
                speed = _patrolSpeed;
                Vector3 toWp = target - transform.position;
                toWp.y = 0f;
                if (toWp.magnitude < 0.45f)
                {
                    _wpIndex = (_wpIndex + 1) % _waypoints.Length;
                    target = _waypoints[_wpIndex];
                }
            }

            Vector3 moveDir = target - transform.position;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                moveDir.Normalize();
                transform.position += moveDir * (speed * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir, Vector3.up), dt * 8f);
            }

            // Catch check
            if (!playerInSafeZone && player.InvulnTimer <= 0f)
            {
                float catchDist = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(player.transform.position.x, 0f, player.transform.position.z));
                if (catchDist < 1.15f && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.5f)
                {
                    _isChasing = false;
                    return true;
                }
            }

            return false;
        }
    }
}
