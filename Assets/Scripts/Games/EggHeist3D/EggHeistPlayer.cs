using PocketArcade.Core;
using UnityEngine;

namespace PocketArcade.Games.EggHeist3D
{
    /// <summary>
    /// Roblox-style blocky 3D character controller with procedural walk animation, sprint stamina, and egg carrying.
    /// </summary>
    public class EggHeistPlayer : MonoBehaviour
    {
        public CharacterController Controller { get; private set; }
        public Transform CarryAnchor { get; private set; }
        public EggItem CarriedEgg { get; set; }
        public float Stamina { get; private set; } = 1f;
        public float InvulnTimer { get; set; }

        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;

        private Vector3 _velocity;
        private float _walkCycle;
        private float _speedBoostTimer;

        private const float BaseSpeed = 7.4f;
        private const float SprintMultiplier = 1.48f;
        private const float JumpSpeed = 9.2f;
        private const float Gravity = -24f;

        public void BuildVisuals()
        {
            Controller = gameObject.AddComponent<CharacterController>();
            Controller.height = 1.9f;
            Controller.radius = 0.42f;
            Controller.center = new Vector3(0f, 0.95f, 0f);

            Material headMat = MaterialHelper.CreateLit(new Color(1.0f, 0.85f, 0.32f), 0.4f, 0f);
            Material torsoMat = MaterialHelper.CreateLit(new Color(0.18f, 0.56f, 0.96f), 0.4f, 0f);
            Material legMat = MaterialHelper.CreateLit(new Color(0.18f, 0.24f, 0.36f), 0.3f, 0f);
            Material eyeMat = MaterialHelper.CreateLit(new Color(0.08f, 0.08f, 0.12f), 0.2f, 0f);

            // Torso
            CreatePart("Torso", new Vector3(0f, 1.05f, 0f), new Vector3(0.76f, 0.78f, 0.42f), torsoMat);
            // Head
            Transform head = CreatePart("Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.56f, 0.56f, 0.56f), headMat);
            // Eyes
            CreatePart("EyeL", new Vector3(-0.13f, 0.05f, 0.27f), new Vector3(0.09f, 0.11f, 0.05f), eyeMat, head);
            CreatePart("EyeR", new Vector3(0.13f, 0.05f, 0.27f), new Vector3(0.09f, 0.11f, 0.05f), eyeMat, head);

            // Limbs
            _leftArm = CreatePart("LeftArm", new Vector3(-0.54f, 1.05f, 0f), new Vector3(0.26f, 0.72f, 0.28f), headMat);
            _rightArm = CreatePart("RightArm", new Vector3(0.54f, 1.05f, 0f), new Vector3(0.26f, 0.72f, 0.28f), headMat);
            _leftLeg = CreatePart("LeftLeg", new Vector3(-0.20f, 0.36f, 0f), new Vector3(0.30f, 0.72f, 0.32f), legMat);
            _rightLeg = CreatePart("RightLeg", new Vector3(0.20f, 0.36f, 0f), new Vector3(0.30f, 0.72f, 0.32f), legMat);

            // Carry anchor above head
            GameObject anchor = new GameObject("CarryAnchor");
            anchor.transform.SetParent(transform, false);
            anchor.transform.localPosition = new Vector3(0f, 2.55f, 0.1f);
            CarryAnchor = anchor.transform;
        }

        private Transform CreatePart(string name, Vector3 localPos, Vector3 scale, Material mat, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().material = mat;
            return go.transform;
        }

        public void TriggerJumpPad(float boostHeightSpeed)
        {
            _velocity.y = boostHeightSpeed;
            ProceduralAudio.Instance?.Play(SfxType.Jump, 0.65f, 0.08f);
        }

        public void TriggerSpeedBoost(float duration)
        {
            _speedBoostTimer = Mathf.Max(_speedBoostTimer, duration);
            ProceduralAudio.Instance?.Play(SfxType.Coin, 0.45f);
        }

        public void TeleportTo(Vector3 pos)
        {
            if (Controller == null) return;
            Controller.enabled = false;
            transform.position = pos;
            _velocity = Vector3.zero;
            Controller.enabled = true;
        }

        public void MoveTick(Vector2 moveInput, bool jumpPressed, bool sprintHeld, float dt)
        {
            if (Controller == null) return;

            if (InvulnTimer > 0f) InvulnTimer -= dt;
            if (_speedBoostTimer > 0f) _speedBoostTimer -= dt;

            Vector3 dir = new Vector3(moveInput.x, 0f, moveInput.y);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            bool isMoving = dir.sqrMagnitude > 0.01f;
            bool sprinting = sprintHeld && isMoving && Stamina > 0.05f;
            if (sprinting)
            {
                Stamina = Mathf.Max(0f, Stamina - dt * 0.42f);
            }
            else
            {
                Stamina = Mathf.Min(1f, Stamina + dt * 0.28f);
            }

            float speed = BaseSpeed;
            if (sprinting) speed *= SprintMultiplier;
            if (_speedBoostTimer > 0f) speed *= 1.45f;
            if (CarriedEgg != null) speed *= CarriedEgg.SpeedMultiplier;

            if (Controller.isGrounded)
            {
                if (_velocity.y < 0f) _velocity.y = -2f;
                if (jumpPressed)
                {
                    _velocity.y = JumpSpeed;
                    ProceduralAudio.Instance?.Play(SfxType.Jump, 0.45f);
                }
            }
            else
            {
                _velocity.y += Gravity * dt;
            }

            Vector3 totalMove = dir * speed + new Vector3(0f, _velocity.y, 0f);
            Controller.Move(totalMove * dt);

            if (isMoving)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 14f);
            }

            AnimateLimbs(isMoving ? speed : 0f, dt);
        }

        private void AnimateLimbs(float moveSpeed, float dt)
        {
            if (moveSpeed > 0.1f)
            {
                _walkCycle += dt * moveSpeed * 1.6f;
                float swing = Mathf.Sin(_walkCycle) * 38f;
                _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

                if (CarriedEgg != null)
                {
                    _leftArm.localRotation = Quaternion.Euler(-150f, 0f, 0f);
                    _rightArm.localRotation = Quaternion.Euler(-150f, 0f, 0f);
                }
                else
                {
                    _leftArm.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, 0f);
                    _rightArm.localRotation = Quaternion.Euler(swing * 0.85f, 0f, 0f);
                }
            }
            else
            {
                _leftLeg.localRotation = Quaternion.Slerp(_leftLeg.localRotation, Quaternion.identity, dt * 10f);
                _rightLeg.localRotation = Quaternion.Slerp(_rightLeg.localRotation, Quaternion.identity, dt * 10f);
                Quaternion armTarget = CarriedEgg != null ? Quaternion.Euler(-150f, 0f, 0f) : Quaternion.identity;
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, armTarget, dt * 10f);
                _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, armTarget, dt * 10f);
            }
        }
    }
}
