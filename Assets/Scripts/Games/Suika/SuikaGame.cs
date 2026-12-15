using System.Collections.Generic;
using PocketArcade.Core;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_6000_0_OR_NEWER
using PhysicsMat = UnityEngine.PhysicsMaterial;
using PhysicsMatCombine = UnityEngine.PhysicsMaterialCombine;
#else
using PhysicsMat = UnityEngine.PhysicMaterial;
using PhysicsMatCombine = UnityEngine.PhysicMaterialCombine;
#endif

namespace PocketArcade.Games.Suika
{
    /// <summary>
    /// 2.5D/3D physics Suika Game (Watermelon Game) with 11 fruit tiers, aim guide, and overflow timer.
    /// </summary>
    public class SuikaGame : IMiniGame
    {
        public MiniGameInfo Info { get; } = new MiniGameInfo
        {
            Id = "suika",
            Title = "スイカゲーム 3D",
            Subtitle = "同じフルーツを合体させて巨大スイカを作ろう！",
            Tag = "PHYSICS / MERGE",
            Is3D = true,
            AccentColor = new Color(0.96f, 0.36f, 0.42f, 1f),
            ControlsHint = "左右ドラッグ/マウス移動(またはA/D)で狙い、クリック/Spaceで落下"
        };

        private const float BoxHalfWidth = 3.2f;
        private const float BoxFloorY = -3.8f;
        private const float DangerLineY = 2.6f;
        private const float DropY = 3.7f;
        private const float DropCooldown = 0.48f;

        private GameManager _manager;
        private Transform _worldRoot;
        private RectTransform _uiRoot;

        private readonly List<SuikaFruit> _activeFruits = new List<SuikaFruit>();
        private PhysicsMat _fruitPhysMat;

        private GameObject _aimPreview;
        private GameObject _aimLine;
        private Text _nextFruitLabel;
        private Image _nextFruitDot;

        private int _currentTier;
        private int _nextTier;
        private float _aimX;
        private float _cooldownTimer;
        private float _overflowTimer;
        private int _score;
        private bool _ended;

        public void Initialize(GameManager manager, Transform worldRoot, RectTransform uiRoot)
        {
            _manager = manager;
            _worldRoot = worldRoot;
            _uiRoot = uiRoot;

            SetupCameraAndPhysics();
            BuildContainer();
            BuildUI();
            ResetState();
        }

        private void SetupCameraAndPhysics()
        {
            Physics.gravity = new Vector3(0f, -18f, 0f);
            Camera cam = _manager.MainCamera;
            cam.orthographic = false;
            cam.fieldOfView = 42f;
            cam.backgroundColor = new Color(0.11f, 0.14f, 0.22f, 1f);
            cam.transform.position = new Vector3(0f, 0.3f, -15.5f);
            cam.transform.rotation = Quaternion.Euler(2f, 0f, 0f);

            _fruitPhysMat = new PhysicsMat("FruitPhys")
            {
                bounciness = 0.18f,
                dynamicFriction = 0.28f,
                staticFriction = 0.32f,
                bounceCombine = PhysicsMatCombine.Average,
                frictionCombine = PhysicsMatCombine.Average
            };
        }

        private void BuildContainer()
        {
            Material woodMat = MaterialHelper.CreateLit(new Color(0.68f, 0.48f, 0.28f), 0.3f, 0f);
            Material backMat = MaterialHelper.CreateLit(new Color(0.16f, 0.20f, 0.30f), 0.2f, 0f);
            Material dangerMat = MaterialHelper.CreateLit(new Color(1f, 0.24f, 0.24f), 0.2f, 0f, new Color(0.9f, 0.1f, 0.1f));

            // Floor
            CreateWall("Floor", new Vector3(0f, BoxFloorY - 0.25f, 0f), new Vector3(BoxHalfWidth * 2f + 0.8f, 0.5f, 2.6f), woodMat);
            // Left & Right walls
            float wallHeight = DangerLineY - BoxFloorY + 1.2f;
            float wallCenterY = BoxFloorY + wallHeight * 0.5f;
            CreateWall("LeftWall", new Vector3(-BoxHalfWidth - 0.25f, wallCenterY, 0f), new Vector3(0.5f, wallHeight, 2.6f), woodMat);
            CreateWall("RightWall", new Vector3(BoxHalfWidth + 0.25f, wallCenterY, 0f), new Vector3(0.5f, wallHeight, 2.6f), woodMat);
            // Back wall
            CreateWall("BackWall", new Vector3(0f, wallCenterY, 1.35f), new Vector3(BoxHalfWidth * 2f + 1.0f, wallHeight + 0.6f, 0.2f), backMat);

            // Danger line bar
            GameObject dangerBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dangerBar.name = "DangerLine";
            dangerBar.transform.SetParent(_worldRoot, false);
            dangerBar.transform.position = new Vector3(0f, DangerLineY, -0.95f);
            dangerBar.transform.localScale = new Vector3(BoxHalfWidth * 2f, 0.06f, 0.06f);
            Object.Destroy(dangerBar.GetComponent<Collider>());
            dangerBar.GetComponent<Renderer>().material = dangerMat;

            // Aim guide line
            _aimLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _aimLine.name = "AimLine";
            _aimLine.transform.SetParent(_worldRoot, false);
            _aimLine.transform.localScale = new Vector3(0.05f, DropY - BoxFloorY, 0.05f);
            Object.Destroy(_aimLine.GetComponent<Collider>());
            _aimLine.GetComponent<Renderer>().material = MaterialHelper.CreateTransparent(new Color(1f, 1f, 1f, 0.35f));
        }

        private void CreateWall(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(_worldRoot, false);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().material = mat;
        }

        private void BuildUI()
        {
            // Next fruit card in top-right below HUD
            Image card = UIBuilder.CreatePanel("NextCard", _uiRoot, new Color(0.10f, 0.14f, 0.24f, 0.88f), true);
            card.rectTransform.anchorMin = new Vector2(1f, 1f);
            card.rectTransform.anchorMax = new Vector2(1f, 1f);
            card.rectTransform.pivot = new Vector2(1f, 1f);
            card.rectTransform.anchoredPosition = new Vector2(-26f, -24f);
            card.rectTransform.sizeDelta = new Vector2(220f, 140f);

            Text header = UIBuilder.CreateText("NextHeader", card.transform, "NEXT", 22, new Color(0.75f, 0.84f, 0.96f), TextAnchor.UpperCenter, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0f, 0.7f);
            header.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            header.rectTransform.offsetMin = Vector2.zero;
            header.rectTransform.offsetMax = Vector2.zero;

            _nextFruitDot = UIBuilder.CreatePanel("Dot", card.transform, Color.red, false);
            _nextFruitDot.sprite = MaterialHelper.GetCircleSprite();
            _nextFruitDot.rectTransform.anchorMin = new Vector2(0.5f, 0.45f);
            _nextFruitDot.rectTransform.anchorMax = new Vector2(0.5f, 0.45f);
            _nextFruitDot.rectTransform.sizeDelta = new Vector2(48f, 48f);

            _nextFruitLabel = UIBuilder.CreateText("NextName", card.transform, "", 22, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            _nextFruitLabel.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            _nextFruitLabel.rectTransform.anchorMax = new Vector2(1f, 0.30f);
            _nextFruitLabel.rectTransform.offsetMin = Vector2.zero;
            _nextFruitLabel.rectTransform.offsetMax = Vector2.zero;
        }

        private void ResetState()
        {
            foreach (SuikaFruit fruit in _activeFruits)
            {
                if (fruit != null) Object.Destroy(fruit.gameObject);
            }
            _activeFruits.Clear();

            _score = 0;
            _aimX = 0f;
            _cooldownTimer = 0f;
            _overflowTimer = 0f;
            _ended = false;

            _currentTier = Random.Range(0, SuikaConfig.MaxDroppableTier);
            _nextTier = Random.Range(0, SuikaConfig.MaxDroppableTier);
            RefreshAimPreview();
            RefreshNextUI();
        }

        private void RefreshAimPreview()
        {
            if (_aimPreview != null) Object.Destroy(_aimPreview);

            FruitTierDef def = SuikaConfig.Tiers[_currentTier];
            _aimPreview = CreateFruitVisual("AimPreview", def);
            _aimPreview.transform.SetParent(_worldRoot, false);
            _aimPreview.transform.localScale = Vector3.one * (def.Radius * 2f);
            UpdateAimPosition();
        }

        private void RefreshNextUI()
        {
            FruitTierDef next = SuikaConfig.Tiers[_nextTier];
            if (_nextFruitDot != null) _nextFruitDot.color = next.Color;
            if (_nextFruitLabel != null) _nextFruitLabel.text = next.Name;
        }

        private GameObject CreateFruitVisual(string name, FruitTierDef def)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            Object.Destroy(sphere.GetComponent<Collider>());
            sphere.GetComponent<Renderer>().material = MaterialHelper.CreateLit(def.Color, 0.62f, 0.04f);

            // Cute top stem/leaf marker so rotation is visible
            GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stem.name = "Stem";
            stem.transform.SetParent(sphere.transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            stem.transform.localScale = new Vector3(0.14f, 0.16f, 0.14f);
            Object.Destroy(stem.GetComponent<Collider>());
            stem.GetComponent<Renderer>().material = MaterialHelper.CreateLit(def.AccentColor, 0.3f, 0f);

            return sphere;
        }

        private SuikaFruit SpawnPhysicsFruit(int tier, Vector3 position, bool popEffect)
        {
            FruitTierDef def = SuikaConfig.Tiers[tier];
            GameObject go = CreateFruitVisual($"Fruit_{tier}_{def.Name}", def);
            go.transform.SetParent(_worldRoot, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = 0.5f;
            col.material = _fruitPhysMat;

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = def.Mass;
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = 0.25f;
            rb.angularDamping = 0.6f;
#else
            rb.drag = 0.25f;
            rb.angularDrag = 0.6f;
#endif
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezePositionZ
                           | RigidbodyConstraints.FreezeRotationX
                           | RigidbodyConstraints.FreezeRotationY;

            SuikaFruit fruit = go.AddComponent<SuikaFruit>();
            fruit.Init(this, tier, def.Radius * 2f, popEffect);
            _activeFruits.Add(fruit);
            return fruit;
        }

        public void RequestMerge(SuikaFruit a, SuikaFruit b)
        {
            if (_ended || a == null || b == null || a.IsMerging || b.IsMerging) return;

            a.IsMerging = true;
            b.IsMerging = true;

            int tier = a.Tier;
            Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;

            _activeFruits.Remove(a);
            _activeFruits.Remove(b);
            Object.Destroy(a.gameObject);
            Object.Destroy(b.gameObject);

            FruitTierDef def = SuikaConfig.Tiers[tier];
            _score += def.MergeScore;
            _manager.ReportScore(_score);
            ProceduralAudio.Instance?.Play(SfxType.Merge, 0.65f, 0.08f);

            if (tier + 1 < SuikaConfig.Tiers.Length)
            {
                SpawnPhysicsFruit(tier + 1, mid, true);
                if (tier + 1 == SuikaConfig.Tiers.Length - 1)
                {
                    _manager.SetStatusText("★ スイカ完成！おめでとう！そのままハイスコアを目指そう！ ★");
                }
            }
            else
            {
                // Two watermelons merge into a huge bonus!
                _score += 3000;
                _manager.ReportScore(_score);
                ProceduralAudio.Instance?.Play(SfxType.Win);
            }
        }

        private void UpdateAimPosition()
        {
            FruitTierDef def = SuikaConfig.Tiers[_currentTier];
            float limit = BoxHalfWidth - def.Radius - 0.08f;
            _aimX = Mathf.Clamp(_aimX, -limit, limit);

            if (_aimPreview != null)
            {
                _aimPreview.transform.position = new Vector3(_aimX, DropY, 0f);
                _aimPreview.SetActive(_cooldownTimer <= 0f);
            }
            if (_aimLine != null)
            {
                _aimLine.transform.position = new Vector3(_aimX, (DropY + BoxFloorY) * 0.5f, 0.3f);
                _aimLine.SetActive(_cooldownTimer <= 0f);
            }
        }

        private void DropCurrentFruit()
        {
            if (_cooldownTimer > 0f || _ended) return;

            SpawnPhysicsFruit(_currentTier, new Vector3(_aimX, DropY, 0f), false);
            ProceduralAudio.Instance?.Play(SfxType.Place, 0.5f);

            _currentTier = _nextTier;
            _nextTier = Random.Range(0, SuikaConfig.MaxDroppableTier + 1);
            _cooldownTimer = DropCooldown;

            RefreshAimPreview();
            RefreshNextUI();
        }

        public void Tick(float deltaTime)
        {
            if (_ended) return;

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= deltaTime;
            }

            // Keyboard aiming
            float horiz = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(horiz) > 0.01f)
            {
                _aimX += horiz * 6.5f * deltaTime;
            }

            // Pointer aiming (ignore top HUD bar area)
            bool pointerInPlayArea = Input.mousePosition.y < Screen.height * 0.86f;
            if (pointerInPlayArea && (Input.GetMouseButton(0) || Input.GetAxis("Mouse X") != 0f))
            {
                Ray ray = _manager.MainCamera.ScreenPointToRay(Input.mousePosition);
                Plane playPlane = new Plane(Vector3.forward, Vector3.zero);
                if (playPlane.Raycast(ray, out float enter))
                {
                    Vector3 worldPt = ray.GetPoint(enter);
                    _aimX = worldPt.x;
                }
            }

            UpdateAimPosition();

            if (Input.GetKeyDown(KeyCode.Space) || (pointerInPlayArea && Input.GetMouseButtonUp(0)))
            {
                DropCurrentFruit();
            }

            // Overflow check
            bool anyOverflow = false;
            for (int i = _activeFruits.Count - 1; i >= 0; i--)
            {
                SuikaFruit f = _activeFruits[i];
                if (f == null)
                {
                    _activeFruits.RemoveAt(i);
                    continue;
                }
                if (f.Age > 1.35f)
                {
                    float topY = f.transform.position.y + SuikaConfig.Tiers[f.Tier].Radius;
                    if (topY > DangerLineY)
                    {
                        anyOverflow = true;
                        break;
                    }
                }
            }

            if (anyOverflow)
            {
                _overflowTimer += deltaTime;
                _manager.SetStatusText($"⚠ ラインオーバー警告！ {Mathf.Max(0f, 2.5f - _overflowTimer):0.0}秒");
                if (_overflowTimer >= 2.5f)
                {
                    _ended = true;
                    int coins = Mathf.Max(10, _score / 40);
                    _manager.EndGame(false, _score, "フルーツがラインからあふれました！", coins);
                }
            }
            else if (_overflowTimer > 0f)
            {
                _overflowTimer = 0f;
                _manager.SetStatusText(Info.ControlsHint);
            }
        }

        public void FixedTick(float fixedDeltaTime) { }

        public void Restart()
        {
            ResetState();
        }

        public void Cleanup()
        {
            _activeFruits.Clear();
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
        }
    }
}
