using System.Collections.Generic;
using PocketArcade.Games.BlockBlast;
using PocketArcade.Games.EggHeist3D;
using PocketArcade.Games.Pinball;
using PocketArcade.Games.Sudoku;
using PocketArcade.Games.Suika;
using UnityEngine;

namespace PocketArcade.Core
{
    /// <summary>
    /// Central orchestrator that owns the minigame registry, active game lifecycle, camera reset, and HUD updates.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private readonly List<IMiniGame> _games = new List<IMiniGame>();
        private readonly Dictionary<string, IMiniGame> _gamesById = new Dictionary<string, IMiniGame>();

        private Canvas _gameUiCanvas;
        private Canvas _chromeCanvas;
        private RectTransform _gameUiRoot;
        private Transform _worldRoot;
        private HubUI _hubUI;

        private IMiniGame _activeGame;
        private bool _isGameEnded;
        private int _currentScore;

        public IReadOnlyList<IMiniGame> RegisteredGames => _games;
        public Camera MainCamera { get; private set; }
        public Light MainLight { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureCameraAndLight();
            RegisterAllGames();
            BuildContainers();
            ReturnToHub();
        }

        private void EnsureCameraAndLight()
        {
            MainCamera = Camera.main;
            if (MainCamera == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                MainCamera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            ResetCameraToDefault();

#if UNITY_6000_0_OR_NEWER
            MainLight = FindFirstObjectByType<Light>();
#else
            MainLight = FindObjectOfType<Light>();
#endif
            if (MainLight == null)
            {
                GameObject lightGo = new GameObject("Directional Light");
                MainLight = lightGo.AddComponent<Light>();
                MainLight.type = LightType.Directional;
                MainLight.intensity = 1.15f;
                MainLight.color = new Color(1f, 0.96f, 0.88f, 1f);
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        public void ResetCameraToDefault()
        {
            if (MainCamera == null) return;
            MainCamera.orthographic = false;
            MainCamera.fieldOfView = 60f;
            MainCamera.clearFlags = CameraClearFlags.SolidColor;
            MainCamera.backgroundColor = new Color(0.06f, 0.08f, 0.14f, 1f);
            MainCamera.transform.position = new Vector3(0f, 1f, -10f);
            MainCamera.transform.rotation = Quaternion.identity;
        }

        private void RegisterAllGames()
        {
            Register(new BlockBlastGame());
            Register(new SudokuGame());
            Register(new SuikaGame());
            Register(new PinballGame());
            Register(new EggHeistGame());
        }

        private void Register(IMiniGame game)
        {
            _games.Add(game);
            _gamesById[game.Info.Id] = game;
        }

        private void BuildContainers()
        {
            GameObject worldGo = new GameObject("ActiveGameWorld");
            worldGo.transform.SetParent(transform, false);
            _worldRoot = worldGo.transform;

            // Game-specific UI sits below Hub/HUD chrome
            _gameUiCanvas = UIBuilder.CreateRootCanvas("GameUICanvas", 10);
            _gameUiCanvas.transform.SetParent(transform, false);
            _gameUiRoot = UIBuilder.CreateRect("GameUIRoot", _gameUiCanvas.transform);
            UIBuilder.StretchFill(_gameUiRoot, 0f, 0f, 0f, 182f);

            // Hub / Top HUD / Result Modal sit on top
            _chromeCanvas = UIBuilder.CreateRootCanvas("ChromeCanvas", 50);
            _chromeCanvas.transform.SetParent(transform, false);
            _hubUI = new HubUI(this, _chromeCanvas.GetComponent<RectTransform>());
        }

        public void LaunchGame(string gameId)
        {
            if (!_gamesById.TryGetValue(gameId, out IMiniGame game)) return;

            CleanupActiveGame();
            ResetCameraToDefault();

            _activeGame = game;
            _isGameEnded = false;
            _currentScore = 0;

            SaveManager.IncrementPlayCount(game.Info.Id);
            _hubUI.ShowInGameHud(game.Info);
            _hubUI.UpdateScore(0, SaveManager.GetHighScore(game.Info.Id));

            _activeGame.Initialize(this, _worldRoot, _gameUiRoot);
        }

        public void RestartActiveGame()
        {
            if (_activeGame == null) return;
            _isGameEnded = false;
            _currentScore = 0;
            _hubUI.HideModal();
            _hubUI.UpdateScore(0, SaveManager.GetHighScore(_activeGame.Info.Id));
            _hubUI.UpdateStatus(_activeGame.Info.ControlsHint);
            _activeGame.Restart();
        }

        public void ReturnToHub()
        {
            CleanupActiveGame();
            ResetCameraToDefault();
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
            _hubUI.ShowHub();
        }

        public void ReportScore(int score)
        {
            _currentScore = score;
            if (_activeGame == null) return;
            int best = SaveManager.GetHighScore(_activeGame.Info.Id);
            if (score > best)
            {
                SaveManager.TrySetHighScore(_activeGame.Info.Id, score);
                best = score;
            }
            _hubUI.UpdateScore(score, best);
        }

        public void SetStatusText(string status)
        {
            _hubUI.UpdateStatus(status);
        }

        public void EndGame(bool isVictory, int finalScore, string details, int coinsReward = 0)
        {
            if (_isGameEnded || _activeGame == null) return;
            _isGameEnded = true;

            bool isNewRecord = SaveManager.TrySetHighScore(_activeGame.Info.Id, finalScore);
            int best = SaveManager.GetHighScore(_activeGame.Info.Id);
            if (coinsReward > 0) SaveManager.AddCoins(coinsReward);

            ProceduralAudio.Instance?.Play(isVictory ? SfxType.Win : SfxType.GameOver);

            string recordBadge = isNewRecord && finalScore > 0 ? "\n★ NEW RECORD! ★" : "";
            string coinLine = coinsReward > 0 ? $"\n+{coinsReward} COINS 獲得!" : "";
            string body = $"{details}\n\nSCORE: {finalScore}   (BEST: {best}){recordBadge}{coinLine}";
            _hubUI.ShowModal(isVictory ? "CLEAR!" : "GAME OVER", body, isVictory);
        }

        private void CleanupActiveGame()
        {
            if (_activeGame != null)
            {
                _activeGame.Cleanup();
                _activeGame = null;
            }

            for (int i = _worldRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_worldRoot.GetChild(i).gameObject);
            }
            for (int i = _gameUiRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_gameUiRoot.GetChild(i).gameObject);
            }
        }

        private void Update()
        {
            if (_activeGame != null && !_isGameEnded)
            {
                _activeGame.Tick(Time.deltaTime);
            }

            if (Input.GetKeyDown(KeyCode.Escape) && _activeGame != null)
            {
                ReturnToHub();
            }
        }

        private void FixedUpdate()
        {
            if (_activeGame != null && !_isGameEnded)
            {
                _activeGame.FixedTick(Time.fixedDeltaTime);
            }
        }
    }
}
