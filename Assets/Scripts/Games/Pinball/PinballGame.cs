using PocketArcade.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_6000_0_OR_NEWER
using PhysicsMat = UnityEngine.PhysicsMaterial;
using PhysicsMatCombine = UnityEngine.PhysicsMaterialCombine;
#else
using PhysicsMat = UnityEngine.PhysicMaterial;
using PhysicsMatCombine = UnityEngine.PhysicMaterialCombine;
#endif

namespace PocketArcade.Games.Pinball
{
    /// <summary>
    /// Full 3D arcade Pinball table with neon bumpers, slingshots, spring plunger, and touch/keyboard flippers.
    /// </summary>
    public class PinballGame : IMiniGame
    {
        public MiniGameInfo Info { get; } = new MiniGameInfo
        {
            Id = "pinball",
            Title = "ネオンピンボール 3D",
            Subtitle = "3D物理フリッパーでバンパーを狙い高得点を叩き出せ！",
            Tag = "3D PHYSICS / ARCADE",
            Is3D = true,
            AccentColor = new Color(0.86f, 0.30f, 0.94f, 1f),
            ControlsHint = "左/右キー(A/D)または画面左右ボタンでフリッパー、Space長押しで発射"
        };

        private const float TableHalfW = 4.6f;
        private const float TableHalfL = 8.4f;
        private const float PlungerLaneX = 4.05f;
        private const float DrainZ = -8.2f;

        private GameManager _manager;
        private Transform _worldRoot;
        private RectTransform _uiRoot;

        private PinballFlipper _leftFlipper;
        private PinballFlipper _rightFlipper;
        private Rigidbody _ballRb;
        private GameObject _ballGo;
        private Image _chargeFill;

        private bool _touchLeft;
        private bool _touchRight;
        private bool _touchLaunch;
        private float _plungerCharge;
        private bool _ballInShooter;
        private int _ballsRemaining;
        private int _score;
        private bool _ended;

        public void Initialize(GameManager manager, Transform worldRoot, RectTransform uiRoot)
        {
            _manager = manager;
            _worldRoot = worldRoot;
            _uiRoot = uiRoot;

            SetupCameraAndGravity();
            BuildTable();
            BuildTouchUI();
            ResetMatch();
        }

        private void SetupCameraAndGravity()
        {
            // Simulated tilted table gravity along -Z while keeping the table flat on Y=0
            Physics.gravity = new Vector3(0f, -18f, -12.5f);

            Camera cam = _manager.MainCamera;
            cam.orthographic = false;
            cam.fieldOfView = 46f;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.11f, 1f);
            cam.transform.position = new Vector3(0f, 17.5f, -13.2f);
            cam.transform.rotation = Quaternion.Euler(54f, 0f, 0f);
        }

        private void BuildTable()
        {
            Material floorMat = MaterialHelper.CreateCheckerboard(
                new Color(0.09f, 0.11f, 0.22f),
                new Color(0.12f, 0.15f, 0.28f),
                12);
            Material wallMat = MaterialHelper.CreateLit(new Color(0.22f, 0.26f, 0.42f), 0.6f, 0.4f);
            Material neonCyan = MaterialHelper.CreateLit(new Color(0.15f, 0.85f, 1f), 0.7f, 0.2f, new Color(0.1f, 0.7f, 0.95f));
            Material neonPink = MaterialHelper.CreateLit(new Color(1f, 0.22f, 0.68f), 0.7f, 0.2f, new Color(0.95f, 0.12f, 0.55f));
            Material neonGold = MaterialHelper.CreateLit(new Color(1f, 0.82f, 0.18f), 0.7f, 0.3f, new Color(0.95f, 0.65f, 0.08f));

            // Playfield surface
            CreateBox("Playfield", new Vector3(0f, -0.25f, 0f), new Vector3(TableHalfW * 2f + 0.6f, 0.5f, TableHalfL * 2f + 0.6f), floorMat);

            // Outer walls
            CreateBox("WallLeft", new Vector3(-TableHalfW, 0.5f, 0f), new Vector3(0.45f, 1.2f, TableHalfL * 2f + 0.6f), wallMat);
            CreateBox("WallRight", new Vector3(TableHalfW, 0.5f, 0f), new Vector3(0.45f, 1.2f, TableHalfL * 2f + 0.6f), wallMat);
            CreateBox("WallTop", new Vector3(0f, 0.5f, TableHalfL), new Vector3(TableHalfW * 2f + 0.6f, 1.2f, 0.45f), wallMat);

            // Top angled arch corners so launched ball curves cleanly into playfield
            CreateBox("ArchTopRight", new Vector3(3.6f, 0.5f, 7.2f), new Vector3(2.8f, 1.2f, 0.4f), neonCyan, 42f);
            CreateBox("ArchTopLeft", new Vector3(-3.6f, 0.5f, 7.2f), new Vector3(2.8f, 1.2f, 0.4f), neonCyan, -42f);

            // Plunger lane divider wall
            CreateBox("ShooterDivider", new Vector3(3.45f, 0.5f, -1.6f), new Vector3(0.28f, 1.1f, 12.6f), wallMat);
            // Plunger floor stopper
            CreateBox("ShooterBottom", new Vector3(PlungerLaneX, 0.5f, -7.8f), new Vector3(1.1f, 1.1f, 0.4f), neonGold);

            // Bottom drain funnels guiding ball toward flippers
            CreateBox("FunnelLeft", new Vector3(-2.95f, 0.5f, -5.0f), new Vector3(2.8f, 1.0f, 0.35f), neonCyan, 28f);
            CreateBox("FunnelRight", new Vector3(2.05f, 0.5f, -5.0f), new Vector3(2.8f, 1.0f, 0.35f), neonCyan, -28f);

            // Slingshot bumpers above flippers
            CreateBumper("SlingshotLeft", new Vector3(-2.6f, 0.55f, -2.4f), new Vector3(0.9f, 0.9f, 0.9f), neonPink, 14f, 150);
            CreateBumper("SlingshotRight", new Vector3(1.7f, 0.55f, -2.4f), new Vector3(0.9f, 0.9f, 0.9f), neonPink, 14f, 150);

            // Classic triangle of main bumpers
            CreateBumper("BumperTop", new Vector3(-0.45f, 0.55f, 3.8f), new Vector3(1.35f, 0.95f, 1.35f), neonGold, 16f, 250);
            CreateBumper("BumperMidLeft", new Vector3(-2.15f, 0.55f, 1.8f), new Vector3(1.25f, 0.95f, 1.25f), neonCyan, 15f, 200);
            CreateBumper("BumperMidRight", new Vector3(1.25f, 0.55f, 1.8f), new Vector3(1.25f, 0.95f, 1.25f), neonPink, 15f, 200);

            // Bonus mini targets near top
            CreateBumper("TargetLeft", new Vector3(-1.8f, 0.55f, 5.8f), new Vector3(0.75f, 0.85f, 0.75f), neonGold, 12f, 300);
            CreateBumper("TargetRight", new Vector3(0.9f, 0.55f, 5.8f), new Vector3(0.75f, 0.85f, 0.75f), neonGold, 12f, 300);

            // Left & Right 3D Flippers
            _leftFlipper = CreateFlipper("LeftFlipper", new Vector3(-1.85f, 0.45f, -5.85f), true, neonCyan);
            _rightFlipper = CreateFlipper("RightFlipper", new Vector3(0.95f, 0.45f, -5.85f), false, neonCyan);
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material mat, float yawDeg = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_worldRoot, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            return go;
        }

        private void CreateBumper(string name, Vector3 pos, Vector3 scale, Material mat, float force, int points)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(_worldRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = new Material(mat);

            PinballBumper bumper = go.AddComponent<PinballBumper>();
            Color glow = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : mat.color;
            bumper.Configure(force, points, glow, AddScore);
        }

        private PinballFlipper CreateFlipper(string name, Vector3 pivotPos, bool isLeft, Material mat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(_worldRoot, false);
            pivot.transform.position = pivotPos;

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            blade.transform.SetParent(pivot.transform, false);
            float dir = isLeft ? 1f : -1f;
            blade.transform.localPosition = new Vector3(dir * 0.62f, 0f, 0f);
            blade.transform.localScale = new Vector3(1.45f, 0.72f, 0.34f);
            blade.GetComponent<Renderer>().material = mat;

            PinballFlipper flipper = pivot.AddComponent<PinballFlipper>();
            if (isLeft)
            {
                flipper.Configure(28f, -34f);
            }
            else
            {
                flipper.Configure(-28f, 34f);
            }
            return flipper;
        }

        private void BuildTouchUI()
        {
            // Left Flipper touch pad
            Image leftBtn = UIBuilder.CreatePanel("LeftFlipperBtn", _uiRoot, new Color(0.14f, 0.46f, 0.78f, 0.55f), true);
            leftBtn.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftBtn.rectTransform.anchorMax = new Vector2(0.36f, 0.14f);
            leftBtn.rectTransform.offsetMin = new Vector2(24f, 24f);
            leftBtn.rectTransform.offsetMax = new Vector2(-10f, -10f);
            Text lTxt = UIBuilder.CreateText("Label", leftBtn.transform, "◀ LEFT", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFill(lTxt.rectTransform);
            UIBuilder.AddPointerListener(leftBtn.gameObject, EventTriggerType.PointerDown, _ => _touchLeft = true);
            UIBuilder.AddPointerListener(leftBtn.gameObject, EventTriggerType.PointerUp, _ => _touchLeft = false);
            UIBuilder.AddPointerListener(leftBtn.gameObject, EventTriggerType.PointerExit, _ => _touchLeft = false);

            // Launch Plunger button in center bottom
            Image launchBtn = UIBuilder.CreatePanel("LaunchBtn", _uiRoot, new Color(0.86f, 0.52f, 0.14f, 0.72f), true);
            launchBtn.rectTransform.anchorMin = new Vector2(0.37f, 0f);
            launchBtn.rectTransform.anchorMax = new Vector2(0.63f, 0.14f);
            launchBtn.rectTransform.offsetMin = new Vector2(8f, 24f);
            launchBtn.rectTransform.offsetMax = new Vector2(-8f, -10f);
            Text cTxt = UIBuilder.CreateText("Label", launchBtn.transform, "LAUNCH", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFill(cTxt.rectTransform);
            UIBuilder.AddPointerListener(launchBtn.gameObject, EventTriggerType.PointerDown, _ => _touchLaunch = true);
            UIBuilder.AddPointerListener(launchBtn.gameObject, EventTriggerType.PointerUp, _ => { _touchLaunch = false; ReleasePlunger(); });

            // Plunger charge meter above Launch button
            Image chargeBg = UIBuilder.CreatePanel("ChargeBg", _uiRoot, new Color(0.12f, 0.16f, 0.25f, 0.85f), true);
            chargeBg.rectTransform.anchorMin = new Vector2(0.37f, 0.145f);
            chargeBg.rectTransform.anchorMax = new Vector2(0.63f, 0.175f);
            chargeBg.rectTransform.offsetMin = new Vector2(8f, 0f);
            chargeBg.rectTransform.offsetMax = new Vector2(-8f, 0f);

            _chargeFill = UIBuilder.CreatePanel("ChargeFill", chargeBg.transform, new Color(1f, 0.82f, 0.20f, 1f), true);
            _chargeFill.rectTransform.anchorMin = Vector2.zero;
            _chargeFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _chargeFill.rectTransform.offsetMin = Vector2.zero;
            _chargeFill.rectTransform.offsetMax = Vector2.zero;

            // Right Flipper touch pad
            Image rightBtn = UIBuilder.CreatePanel("RightFlipperBtn", _uiRoot, new Color(0.14f, 0.46f, 0.78f, 0.55f), true);
            rightBtn.rectTransform.anchorMin = new Vector2(0.64f, 0f);
            rightBtn.rectTransform.anchorMax = new Vector2(1f, 0.14f);
            rightBtn.rectTransform.offsetMin = new Vector2(10f, 24f);
            rightBtn.rectTransform.offsetMax = new Vector2(-24f, -10f);
            Text rTxt = UIBuilder.CreateText("Label", rightBtn.transform, "RIGHT ▶", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFill(rTxt.rectTransform);
            UIBuilder.AddPointerListener(rightBtn.gameObject, EventTriggerType.PointerDown, _ => _touchRight = true);
            UIBuilder.AddPointerListener(rightBtn.gameObject, EventTriggerType.PointerUp, _ => _touchRight = false);
            UIBuilder.AddPointerListener(rightBtn.gameObject, EventTriggerType.PointerExit, _ => _touchRight = false);
        }

        private void ResetMatch()
        {
            _score = 0;
            _ballsRemaining = 3;
            _ended = false;
            _plungerCharge = 0f;
            SpawnBallInShooter();
            UpdateStatus();
        }

        private void SpawnBallInShooter()
        {
            if (_ballGo != null) Object.Destroy(_ballGo);

            _ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _ballGo.name = "Pinball";
            _ballGo.transform.SetParent(_worldRoot, false);
            _ballGo.transform.position = new Vector3(PlungerLaneX, 0.42f, -6.9f);
            _ballGo.transform.localScale = Vector3.one * 0.62f;
            _ballGo.GetComponent<Renderer>().material = MaterialHelper.CreateLit(new Color(0.90f, 0.94f, 1f), 0.95f, 0.85f);

            PhysicsMat ballPhys = new PhysicsMat("PinballPhys")
            {
                bounciness = 0.62f,
                dynamicFriction = 0.04f,
                staticFriction = 0.04f,
                bounceCombine = PhysicsMatCombine.Maximum
            };
            _ballGo.GetComponent<SphereCollider>().material = ballPhys;

            _ballRb = _ballGo.AddComponent<Rigidbody>();
            _ballRb.mass = 1.0f;
#if UNITY_6000_0_OR_NEWER
            _ballRb.linearDamping = 0.05f;
            _ballRb.angularDamping = 0.1f;
#else
            _ballRb.drag = 0.05f;
            _ballRb.angularDrag = 0.1f;
#endif
            _ballRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _ballRb.constraints = RigidbodyConstraints.FreezePositionY;

            _ballInShooter = true;
            _plungerCharge = 0f;
        }

        private void AddScore(int pts)
        {
            if (_ended) return;
            _score += pts;
            _manager.ReportScore(_score);
        }

        private void ReleasePlunger()
        {
            if (!_ballInShooter || _ballRb == null || _plungerCharge < 0.08f) return;

            float power = Mathf.Lerp(16f, 34f, _plungerCharge);
            _ballRb.AddForce(Vector3.forward * power, ForceMode.Impulse);
            ProceduralAudio.Instance?.Play(SfxType.Launch, 0.55f);
            _plungerCharge = 0f;
            _ballInShooter = false;
        }

        private void UpdateStatus()
        {
            _manager.SetStatusText($"BALLS: {_ballsRemaining}   |   Space/LAUNCH長押しで発射、A/Dまたは左右ボタンでフリッパー");
        }

        public void Tick(float deltaTime)
        {
            if (_ended) return;

            bool leftHeld = _touchLeft || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.Z);
            bool rightHeld = _touchRight || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.M);

            _leftFlipper?.SetPressed(leftHeld);
            _rightFlipper?.SetPressed(rightHeld);

            // Detect if ball is still in shooter lane
            if (_ballGo != null)
            {
                Vector3 pos = _ballGo.transform.position;
                _ballInShooter = pos.x > 3.55f && pos.z < -4.5f;

                // Drain detection
                if (pos.z < DrainZ && pos.x < 3.4f)
                {
                    _ballsRemaining--;
                    ProceduralAudio.Instance?.Play(SfxType.Error);
                    if (_ballsRemaining <= 0)
                    {
                        _ended = true;
                        int coins = Mathf.Max(10, _score / 60);
                        _manager.EndGame(false, _score, "3球すべてドレインしました！", coins);
                        return;
                    }
                    SpawnBallInShooter();
                    UpdateStatus();
                }
            }

            // Plunger charging
            bool charging = _touchLaunch || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.DownArrow);
            if (_ballInShooter && charging)
            {
                _plungerCharge = Mathf.Clamp01(_plungerCharge + deltaTime * 1.15f);
            }
            if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.DownArrow))
            {
                ReleasePlunger();
            }

            if (_chargeFill != null)
            {
                _chargeFill.rectTransform.anchorMax = new Vector2(_plungerCharge, 1f);
            }
        }

        public void FixedTick(float fixedDeltaTime)
        {
            if (_ballRb != null)
            {
#if UNITY_6000_0_OR_NEWER
                if (_ballRb.linearVelocity.magnitude > 36f)
                {
                    _ballRb.linearVelocity = _ballRb.linearVelocity.normalized * 36f;
                }
#else
                if (_ballRb.velocity.magnitude > 36f)
                {
                    _ballRb.velocity = _ballRb.velocity.normalized * 36f;
                }
#endif
            }
        }

        public void Restart()
        {
            ResetMatch();
        }

        public void Cleanup()
        {
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
        }
    }
}
