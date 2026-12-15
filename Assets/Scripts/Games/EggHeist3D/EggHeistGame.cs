using System.Collections.Generic;
using PocketArcade.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade.Games.EggHeist3D
{
    /// <summary>
    /// 3D Roblox-style "Steal the Egg" stealth-action minigame with patrolling guards, jump pads, speed boosts, and virtual controls.
    /// </summary>
    public class EggHeistGame : IMiniGame
    {
        public MiniGameInfo Info { get; } = new MiniGameInfo
        {
            Id = "egg_heist_3d",
            Title = "たまご泥棒 3D (EGG HEIST)",
            Subtitle = "警備員の目を盗んでレア卵を自分の拠点へ持ち帰れ！",
            Tag = "3D STEALTH / ROBLOX-STYLE",
            Is3D = true,
            AccentColor = new Color(1.00f, 0.56f, 0.16f, 1f),
            ControlsHint = "WASD/スティックで移動、Spaceでジャンプ、Shiftでダッシュ！緑の拠点へ卵を持ち帰ろう"
        };

        private const float ArenaHalfX = 14f;
        private const float ArenaHalfZ = 18f;
        private const float SafeZoneMaxZ = -11.5f;
        private const float RoundDuration = 90f;

        private GameManager _manager;
        private Transform _worldRoot;
        private RectTransform _uiRoot;

        private EggHeistPlayer _player;
        private readonly List<EggItem> _eggs = new List<EggItem>();
        private readonly List<EggHeistGuard> _guards = new List<EggHeistGuard>();
        private readonly List<Vector3> _jumpPads = new List<Vector3>();
        private readonly List<Vector3> _speedPads = new List<Vector3>();

        // Virtual touch controls
        private RectTransform _joyBg;
        private RectTransform _joyKnob;
        private Vector2 _joyInput;
        private bool _touchJump;
        private bool _touchSprint;
        private Image _staminaFill;

        private int _score;
        private int _eggsBanked;
        private int _lives;
        private float _timeRemaining;
        private bool _ended;

        public void Initialize(GameManager manager, Transform worldRoot, RectTransform uiRoot)
        {
            _manager = manager;
            _worldRoot = worldRoot;
            _uiRoot = uiRoot;

            SetupCamera();
            BuildArena();
            SpawnPlayer();
            SpawnEggs();
            SpawnGuards();
            BuildTouchUI();
            ResetMatchState();
        }

        private void SetupCamera()
        {
            Camera cam = _manager.MainCamera;
            cam.orthographic = false;
            cam.fieldOfView = 52f;
            cam.backgroundColor = new Color(0.45f, 0.74f, 0.98f, 1f);
        }

        private void BuildArena()
        {
            Material grassMat = MaterialHelper.CreateCheckerboard(
                new Color(0.28f, 0.68f, 0.34f),
                new Color(0.24f, 0.62f, 0.30f),
                16);
            Material safeMat = MaterialHelper.CreateLit(new Color(0.18f, 0.85f, 0.45f), 0.4f, 0f, new Color(0.05f, 0.45f, 0.2f));
            Material vaultMat = MaterialHelper.CreateLit(new Color(0.95f, 0.78f, 0.22f), 0.5f, 0.3f, new Color(0.4f, 0.3f, 0.05f));
            Material wallMat = MaterialHelper.CreateLit(new Color(0.32f, 0.36f, 0.46f), 0.3f, 0.1f);
            Material coverMat = MaterialHelper.CreateLit(new Color(0.86f, 0.42f, 0.26f), 0.3f, 0f);
            Material jumpPadMat = MaterialHelper.CreateLit(new Color(0.16f, 0.84f, 1f), 0.7f, 0.2f, new Color(0.08f, 0.55f, 0.85f));
            Material speedPadMat = MaterialHelper.CreateLit(new Color(1f, 0.86f, 0.12f), 0.7f, 0.2f, new Color(0.75f, 0.55f, 0.05f));

            // Main floor
            CreateBlock("ArenaFloor", new Vector3(0f, -0.5f, 0f), new Vector3(ArenaHalfX * 2f + 2f, 1f, ArenaHalfZ * 2f + 2f), grassMat);

            // Safe Base (South)
            CreateBlock("SafeBaseFloor", new Vector3(0f, 0.03f, -14.8f), new Vector3(12f, 0.08f, 6.2f), safeMat, false);
            CreateBlock("SafeArchL", new Vector3(-5.8f, 2.0f, SafeZoneMaxZ), new Vector3(0.6f, 4f, 0.6f), safeMat);
            CreateBlock("SafeArchR", new Vector3(5.8f, 2.0f, SafeZoneMaxZ), new Vector3(0.6f, 4f, 0.6f), safeMat);
            CreateBlock("SafeArchTop", new Vector3(0f, 3.8f, SafeZoneMaxZ), new Vector3(12.2f, 0.55f, 0.6f), safeMat);

            // Egg Vault / Nest (North)
            CreateBlock("VaultFloor", new Vector3(0f, 0.04f, 12.8f), new Vector3(16f, 0.1f, 8.2f), vaultMat, false);

            // Outer boundary walls
            CreateBlock("BoundaryN", new Vector3(0f, 1.5f, ArenaHalfZ + 0.5f), new Vector3(ArenaHalfX * 2f + 2f, 3f, 1f), wallMat);
            CreateBlock("BoundaryS", new Vector3(0f, 1.5f, -ArenaHalfZ - 0.5f), new Vector3(ArenaHalfX * 2f + 2f, 3f, 1f), wallMat);
            CreateBlock("BoundaryW", new Vector3(-ArenaHalfX - 0.5f, 1.5f, 0f), new Vector3(1f, 3f, ArenaHalfZ * 2f + 2f), wallMat);
            CreateBlock("BoundaryE", new Vector3(ArenaHalfX + 0.5f, 1.5f, 0f), new Vector3(1f, 3f, ArenaHalfZ * 2f + 2f), wallMat);

            // Cover walls & Roblox obby blocks for stealth and line-of-sight breaking
            CreateBlock("CoverMidCenter", new Vector3(0f, 1.3f, -1.5f), new Vector3(6.5f, 2.6f, 1.2f), coverMat);
            CreateBlock("CoverLeft1", new Vector3(-7.5f, 1.3f, -5.5f), new Vector3(4.5f, 2.6f, 1.2f), coverMat);
            CreateBlock("CoverRight1", new Vector3(7.5f, 1.3f, -5.5f), new Vector3(4.5f, 2.6f, 1.2f), coverMat);
            CreateBlock("CoverLeft2", new Vector3(-6.2f, 1.4f, 4.8f), new Vector3(1.4f, 2.8f, 5.2f), coverMat);
            CreateBlock("CoverRight2", new Vector3(6.2f, 1.4f, 4.8f), new Vector3(1.4f, 2.8f, 5.2f), coverMat);
            CreateBlock("VaultBarrier", new Vector3(0f, 1.2f, 8.2f), new Vector3(5.6f, 2.4f, 1.1f), wallMat);

            // Jump Pads (bounce player onto/over cover walls)
            _jumpPads.Clear();
            AddPad("JumpPadL", new Vector3(-10.5f, 0.1f, -1.5f), jumpPadMat, _jumpPads);
            AddPad("JumpPadR", new Vector3(10.5f, 0.1f, -1.5f), jumpPadMat, _jumpPads);

            // Speed Boost Pads on escape lanes
            _speedPads.Clear();
            AddPad("SpeedPadL", new Vector3(-9.5f, 0.1f, -8.5f), speedPadMat, _speedPads);
            AddPad("SpeedPadR", new Vector3(9.5f, 0.1f, -8.5f), speedPadMat, _speedPads);
            AddPad("SpeedPadMid", new Vector3(0f, 0.1f, 3.2f), speedPadMat, _speedPads);
        }

        private void AddPad(string name, Vector3 pos, Material mat, List<Vector3> list)
        {
            CreateBlock(name, pos, new Vector3(2.2f, 0.18f, 2.2f), mat, false);
            list.Add(pos);
        }

        private GameObject CreateBlock(string name, Vector3 pos, Vector3 scale, Material mat, bool solid = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_worldRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            if (!solid) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private void SpawnPlayer()
        {
            GameObject playerGo = new GameObject("EggHeistPlayer");
            playerGo.transform.SetParent(_worldRoot, false);
            _player = playerGo.AddComponent<EggHeistPlayer>();
            _player.BuildVisuals();
        }

        private void SpawnEggs()
        {
            _eggs.Clear();
            CreateEgg("EggCommon1", EggRarity.Common, new Vector3(-5.2f, 1.1f, 11.4f), new Color(0.98f, 0.96f, 0.88f));
            CreateEgg("EggCommon2", EggRarity.Common, new Vector3(5.2f, 1.1f, 11.4f), new Color(0.98f, 0.96f, 0.88f));
            CreateEgg("EggGold1", EggRarity.Gold, new Vector3(-3.0f, 1.2f, 14.2f), new Color(1.0f, 0.82f, 0.15f));
            CreateEgg("EggGold2", EggRarity.Gold, new Vector3(3.0f, 1.2f, 14.2f), new Color(1.0f, 0.82f, 0.15f));
            CreateEgg("EggRainbow", EggRarity.Rainbow, new Vector3(0f, 1.35f, 15.6f), Color.magenta);
        }

        private void CreateEgg(string name, EggRarity rarity, Vector3 pos, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(_worldRoot, false);
            go.transform.localScale = rarity == EggRarity.Rainbow ? new Vector3(0.95f, 1.28f, 0.95f) : new Vector3(0.80f, 1.08f, 0.80f);
            Object.Destroy(go.GetComponent<Collider>());

            Color? emission = rarity == EggRarity.Common ? (Color?)null : color * 0.45f;
            Material mat = MaterialHelper.CreateLit(color, 0.75f, rarity == EggRarity.Gold ? 0.55f : 0.1f, emission);

            EggItem item = go.AddComponent<EggItem>();
            item.Configure(rarity, pos, mat);
            _eggs.Add(item);
        }

        private void SpawnGuards()
        {
            _guards.Clear();

            // Guard 1: patrols front of the Vault
            CreateGuard("Guard_VaultFront", new[]
            {
                new Vector3(-7.5f, 0f, 9.8f),
                new Vector3(7.5f, 0f, 9.8f)
            }, 4.2f, 6.9f, 8.5f);

            // Guard 2: patrols midfield left-right
            CreateGuard("Guard_Midfield", new[]
            {
                new Vector3(9.5f, 0f, 1.8f),
                new Vector3(-9.5f, 0f, 1.8f),
                new Vector3(-9.5f, 0f, -4.0f),
                new Vector3(9.5f, 0f, -4.0f)
            }, 4.5f, 7.1f, 8.2f);

            // Guard 3: guards the Rainbow Egg backline
            CreateGuard("Guard_Rainbow", new[]
            {
                new Vector3(-4.5f, 0f, 15.2f),
                new Vector3(4.5f, 0f, 15.2f),
                new Vector3(4.5f, 0f, 12.2f),
                new Vector3(-4.5f, 0f, 12.2f)
            }, 3.8f, 6.7f, 7.8f);
        }

        private void CreateGuard(string name, Vector3[] waypoints, float patrolSpeed, float chaseSpeed, float vision)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_worldRoot, false);
            EggHeistGuard guard = go.AddComponent<EggHeistGuard>();
            guard.Configure(waypoints, patrolSpeed, chaseSpeed, vision);
            _guards.Add(guard);
        }

        private void BuildTouchUI()
        {
            // Virtual Joystick (bottom-left)
            Image joyBase = UIBuilder.CreatePanel("JoystickBase", _uiRoot, new Color(0.10f, 0.14f, 0.22f, 0.55f), false);
            joyBase.sprite = MaterialHelper.GetCircleSprite();
            _joyBg = joyBase.rectTransform;
            _joyBg.anchorMin = new Vector2(0f, 0f);
            _joyBg.anchorMax = new Vector2(0f, 0f);
            _joyBg.pivot = new Vector2(0.5f, 0.5f);
            _joyBg.anchoredPosition = new Vector2(180f, 190f);
            _joyBg.sizeDelta = new Vector2(230f, 230f);

            Image knob = UIBuilder.CreatePanel("Knob", joyBase.transform, new Color(1f, 1f, 1f, 0.85f), false);
            knob.sprite = MaterialHelper.GetCircleSprite();
            knob.raycastTarget = false;
            _joyKnob = knob.rectTransform;
            _joyKnob.anchorMin = new Vector2(0.5f, 0.5f);
            _joyKnob.anchorMax = new Vector2(0.5f, 0.5f);
            _joyKnob.sizeDelta = new Vector2(92f, 92f);

            UIBuilder.AddPointerListener(joyBase.gameObject, EventTriggerType.PointerDown, UpdateJoystick);
            UIBuilder.AddPointerListener(joyBase.gameObject, EventTriggerType.Drag, UpdateJoystick);
            UIBuilder.AddPointerListener(joyBase.gameObject, EventTriggerType.PointerUp, _ => ResetJoystick());

            // Jump button (bottom-right)
            Image jumpBtn = UIBuilder.CreatePanel("JumpBtn", _uiRoot, new Color(0.20f, 0.74f, 0.96f, 0.72f), false);
            jumpBtn.sprite = MaterialHelper.GetCircleSprite();
            jumpBtn.rectTransform.anchorMin = new Vector2(1f, 0f);
            jumpBtn.rectTransform.anchorMax = new Vector2(1f, 0f);
            jumpBtn.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            jumpBtn.rectTransform.anchoredPosition = new Vector2(-130f, 150f);
            jumpBtn.rectTransform.sizeDelta = new Vector2(146f, 146f);
            Text jTxt = UIBuilder.CreateText("Lbl", jumpBtn.transform, "JUMP", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFill(jTxt.rectTransform);
            UIBuilder.AddPointerListener(jumpBtn.gameObject, EventTriggerType.PointerDown, _ => _touchJump = true);

            // Dash button (above-left of Jump)
            Image dashBtn = UIBuilder.CreatePanel("DashBtn", _uiRoot, new Color(1.0f, 0.58f, 0.16f, 0.72f), false);
            dashBtn.sprite = MaterialHelper.GetCircleSprite();
            dashBtn.rectTransform.anchorMin = new Vector2(1f, 0f);
            dashBtn.rectTransform.anchorMax = new Vector2(1f, 0f);
            dashBtn.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dashBtn.rectTransform.anchoredPosition = new Vector2(-285f, 120f);
            dashBtn.rectTransform.sizeDelta = new Vector2(126f, 126f);
            Text dTxt = UIBuilder.CreateText("Lbl", dashBtn.transform, "DASH", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIBuilder.StretchFill(dTxt.rectTransform);
            UIBuilder.AddPointerListener(dashBtn.gameObject, EventTriggerType.PointerDown, _ => _touchSprint = true);
            UIBuilder.AddPointerListener(dashBtn.gameObject, EventTriggerType.PointerUp, _ => _touchSprint = false);
            UIBuilder.AddPointerListener(dashBtn.gameObject, EventTriggerType.PointerExit, _ => _touchSprint = false);

            // Stamina gauge bar
            Image stamBg = UIBuilder.CreatePanel("StaminaBg", _uiRoot, new Color(0.10f, 0.14f, 0.22f, 0.78f), true);
            stamBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            stamBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            stamBg.rectTransform.pivot = new Vector2(1f, 0f);
            stamBg.rectTransform.anchoredPosition = new Vector2(-42f, 250f);
            stamBg.rectTransform.sizeDelta = new Vector2(280f, 26f);

            _staminaFill = UIBuilder.CreatePanel("StaminaFill", stamBg.transform, new Color(1f, 0.80f, 0.18f, 1f), true);
            _staminaFill.rectTransform.anchorMin = Vector2.zero;
            _staminaFill.rectTransform.anchorMax = Vector2.one;
            _staminaFill.rectTransform.offsetMin = Vector2.zero;
            _staminaFill.rectTransform.offsetMax = Vector2.zero;
        }

        private void UpdateJoystick(PointerEventData data)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_joyBg, data.position, null, out Vector2 local)) return;
            float radius = _joyBg.sizeDelta.x * 0.42f;
            Vector2 clamped = Vector2.ClampMagnitude(local, radius);
            _joyKnob.anchoredPosition = clamped;
            _joyInput = clamped / radius;
        }

        private void ResetJoystick()
        {
            _joyInput = Vector2.zero;
            if (_joyKnob != null) _joyKnob.anchoredPosition = Vector2.zero;
        }

        private void ResetMatchState()
        {
            _score = 0;
            _eggsBanked = 0;
            _lives = 3;
            _timeRemaining = RoundDuration;
            _ended = false;
            ResetJoystick();

            if (_player.CarriedEgg != null)
            {
                _player.CarriedEgg.ReturnToNest(_worldRoot);
                _player.CarriedEgg = null;
            }
            foreach (EggItem egg in _eggs)
            {
                egg.ReturnToNest(_worldRoot);
            }

            _player.TeleportTo(new Vector3(0f, 0.2f, -14.8f));
            _player.InvulnTimer = 0f;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            string carryText = _player.CarriedEgg != null ? $"所持中: {_player.CarriedEgg.Rarity} (+{_player.CarriedEgg.Points})" : "卵を盗みにいこう！";
            _manager.SetStatusText($"TIME: {Mathf.CeilToInt(_timeRemaining)}s  |  LIFE: {_lives}  |  持ち帰り: {_eggsBanked}個  |  {carryText}");
        }

        public void Tick(float deltaTime)
        {
            if (_ended || _player == null) return;

            _timeRemaining -= deltaTime;
            if (_timeRemaining <= 0f)
            {
                _ended = true;
                int coins = Mathf.Max(15, _score / 25);
                _manager.EndGame(true, _score, $"タイムアップ！ {_eggsBanked}個の卵を盗み出しました！", coins);
                return;
            }

            // Combine keyboard & virtual joystick input
            Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (_joyInput.sqrMagnitude > 0.01f) move = _joyInput;

            bool jump = _touchJump || Input.GetKeyDown(KeyCode.Space);
            _touchJump = false;
            bool sprint = _touchSprint || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            _player.MoveTick(move, jump, sprint, deltaTime);

            if (_staminaFill != null)
            {
                _staminaFill.rectTransform.anchorMax = new Vector2(_player.Stamina, 1f);
            }

            Vector3 pPos = _player.transform.position;
            bool inSafeZone = pPos.z <= SafeZoneMaxZ && Mathf.Abs(pPos.x) <= 6.0f;

            // Check Jump Pads
            foreach (Vector3 pad in _jumpPads)
            {
                if (Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(pad.x, pad.z)) < 1.3f && pPos.y < 0.7f)
                {
                    _player.TriggerJumpPad(15.5f);
                }
            }

            // Check Speed Pads
            foreach (Vector3 pad in _speedPads)
            {
                if (Vector2.Distance(new Vector2(pPos.x, pPos.z), new Vector2(pad.x, pad.z)) < 1.3f && pPos.y < 0.7f)
                {
                    _player.TriggerSpeedBoost(3.0f);
                }
            }

            // Pick up an egg if hands are free
            if (_player.CarriedEgg == null)
            {
                foreach (EggItem egg in _eggs)
                {
                    if (egg.IsCarried) continue;
                    if (Vector3.Distance(pPos + Vector3.up * 0.9f, egg.transform.position) < 1.55f)
                    {
                        _player.CarriedEgg = egg;
                        egg.AttachToCarryAnchor(_player.CarryAnchor);
                        ProceduralAudio.Instance?.Play(SfxType.Coin, 0.55f);
                        UpdateStatus();
                        break;
                    }
                }
            }
            else if (inSafeZone)
            {
                // Bank the carried egg!
                EggItem egg = _player.CarriedEgg;
                _score += egg.Points;
                _eggsBanked++;
                _player.CarriedEgg = null;
                egg.ReturnToNest(_worldRoot);

                ProceduralAudio.Instance?.Play(SfxType.LineClear, 0.65f);
                _manager.ReportScore(_score);
                UpdateStatus();
            }

            // Update Guards
            foreach (EggHeistGuard guard in _guards)
            {
                if (guard.TickGuard(_player, inSafeZone, deltaTime))
                {
                    OnPlayerCaught();
                    if (_ended) return;
                    break;
                }
            }

            // Third-person smooth follow camera
            Camera cam = _manager.MainCamera;
            Vector3 desiredCam = pPos + new Vector3(0f, 10.5f, -9.8f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desiredCam, deltaTime * 6.5f);
            cam.transform.LookAt(pPos + new Vector3(0f, 1.2f, 1.8f));

            if (Mathf.FloorToInt(_timeRemaining) != Mathf.FloorToInt(_timeRemaining + deltaTime))
            {
                UpdateStatus();
            }
        }

        private void OnPlayerCaught()
        {
            ProceduralAudio.Instance?.Play(SfxType.Caught);
            _lives--;

            if (_player.CarriedEgg != null)
            {
                _player.CarriedEgg.ReturnToNest(_worldRoot);
                _player.CarriedEgg = null;
            }

            if (_lives <= 0)
            {
                _ended = true;
                int coins = Mathf.Max(10, _score / 30);
                _manager.EndGame(false, _score, $"警備員に3回捕まりました！ 持ち帰り: {_eggsBanked}個", coins);
                return;
            }

            _player.TeleportTo(new Vector3(0f, 0.2f, -14.8f));
            _player.InvulnTimer = 2.0f;
            UpdateStatus();
        }

        public void FixedTick(float fixedDeltaTime) { }

        public void Restart()
        {
            ResetMatchState();
        }

        public void Cleanup()
        {
            _eggs.Clear();
            _guards.Clear();
            _jumpPads.Clear();
            _speedPads.Clear();
        }
    }
}
