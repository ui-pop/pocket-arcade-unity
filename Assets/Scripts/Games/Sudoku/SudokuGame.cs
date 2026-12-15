using System.Text;
using PocketArcade.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade.Games.Sudoku
{
    /// <summary>
    /// Interactive 9x9 Sudoku uGUI minigame with difficulty selection, notes mode, hints, and keyboard input.
    /// </summary>
    public class SudokuGame : IMiniGame
    {
        public MiniGameInfo Info { get; } = new MiniGameInfo
        {
            Id = "sudoku",
            Title = "数独 (SUDOKU)",
            Subtitle = "論理パズルで頭をリフレッシュ！メモ・ヒント機能付き",
            Tag = "LOGIC / BRAIN",
            Is3D = false,
            AccentColor = new Color(0.18f, 0.74f, 0.62f, 1f),
            ControlsHint = "マスを選んで下の数字ボタン(または1〜9キー)で入力"
        };

        private GameManager _manager;
        private RectTransform _uiRoot;
        private SudokuLogic _logic;

        private readonly Image[,] _cellBgs = new Image[9, 9];
        private readonly Text[,] _cellTexts = new Text[9, 9];
        private readonly Button[] _diffButtons = new Button[3];
        private Image _notesBtnBg;

        private int _selRow = -1;
        private int _selCol = -1;
        private bool _notesMode;
        private float _elapsedSeconds;
        private SudokuDifficulty _difficulty = SudokuDifficulty.Easy;

        public void Initialize(GameManager manager, Transform worldRoot, RectTransform uiRoot)
        {
            _manager = manager;
            _uiRoot = uiRoot;
            _logic = new SudokuLogic();

            BuildUI();
            StartNewPuzzle(_difficulty);
        }

        private void BuildUI()
        {
            Image bg = UIBuilder.CreatePanel("SudokuBG", _uiRoot, new Color(0.08f, 0.11f, 0.16f, 1f), false);
            UIBuilder.StretchFill(bg.rectTransform);

            // Difficulty selector bar
            RectTransform diffBar = UIBuilder.CreateRect("DiffBar", _uiRoot);
            diffBar.anchorMin = new Vector2(0.5f, 0.94f);
            diffBar.anchorMax = new Vector2(0.5f, 0.94f);
            diffBar.sizeDelta = new Vector2(820f, 72f);

            HorizontalLayoutGroup diffHlg = diffBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            diffHlg.spacing = 18f;
            diffHlg.childControlWidth = true;
            diffHlg.childControlHeight = true;
            diffHlg.childForceExpandWidth = true;
            diffHlg.childForceExpandHeight = true;

            string[] diffLabels = { "かんたん (EASY)", "ふつう (NORMAL)", "むずかしい (HARD)" };
            for (int i = 0; i < 3; i++)
            {
                SudokuDifficulty diff = (SudokuDifficulty)i;
                _diffButtons[i] = UIBuilder.CreateButton(
                    $"Diff_{diff}",
                    diffBar,
                    diffLabels[i],
                    new Color(0.16f, 0.22f, 0.32f, 1f),
                    Color.white,
                    24,
                    () =>
                    {
                        ProceduralAudio.Instance?.Play(SfxType.Click);
                        StartNewPuzzle(diff);
                    });
            }

            // 9x9 Board Frame (built as 3x3 blocks of 3x3 cells for crisp thick borders)
            Image boardFrame = UIBuilder.CreatePanel("BoardFrame", _uiRoot, new Color(0.82f, 0.88f, 0.96f, 1f), true);
            boardFrame.rectTransform.anchorMin = new Vector2(0.5f, 0.59f);
            boardFrame.rectTransform.anchorMax = new Vector2(0.5f, 0.59f);
            boardFrame.rectTransform.sizeDelta = new Vector2(840f, 840f);

            GridLayoutGroup outerGrid = boardFrame.gameObject.AddComponent<GridLayoutGroup>();
            outerGrid.cellSize = new Vector2(268f, 268f);
            outerGrid.spacing = new Vector2(9f, 9f);
            outerGrid.padding = new RectOffset(9, 9, 9, 9);
            outerGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            outerGrid.constraintCount = 3;

            for (int boxR = 0; boxR < 3; boxR++)
            {
                for (int boxC = 0; boxC < 3; boxC++)
                {
                    Image boxPanel = UIBuilder.CreatePanel($"Box_{boxR}_{boxC}", boardFrame.transform, new Color(0.24f, 0.30f, 0.42f, 1f), false);
                    GridLayoutGroup innerGrid = boxPanel.gameObject.AddComponent<GridLayoutGroup>();
                    innerGrid.cellSize = new Vector2(86f, 86f);
                    innerGrid.spacing = new Vector2(3f, 3f);
                    innerGrid.padding = new RectOffset(2, 2, 2, 2);
                    innerGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    innerGrid.constraintCount = 3;

                    for (int r = 0; r < 3; r++)
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            int row = boxR * 3 + r;
                            int col = boxC * 3 + c;
                            Button cellBtn = UIBuilder.CreateButton(
                                $"Cell_{row}_{col}",
                                boxPanel.transform,
                                "",
                                new Color(0.12f, 0.16f, 0.24f, 1f),
                                Color.white,
                                40,
                                () => SelectCell(row, col),
                                false);
                            _cellBgs[row, col] = cellBtn.GetComponent<Image>();

                            Text txt = UIBuilder.CreateText("Val", cellBtn.transform, "", 40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                            UIBuilder.StretchFill(txt.rectTransform);
                            _cellTexts[row, col] = txt;
                        }
                    }
                }
            }

            // Tool row (Notes, Erase, Hint)
            RectTransform toolRow = UIBuilder.CreateRect("ToolRow", _uiRoot);
            toolRow.anchorMin = new Vector2(0.5f, 0.24f);
            toolRow.anchorMax = new Vector2(0.5f, 0.24f);
            toolRow.sizeDelta = new Vector2(840f, 82f);

            HorizontalLayoutGroup toolHlg = toolRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            toolHlg.spacing = 20f;
            toolHlg.childControlWidth = true;
            toolHlg.childControlHeight = true;
            toolHlg.childForceExpandWidth = true;
            toolHlg.childForceExpandHeight = true;

            Button notesBtn = UIBuilder.CreateButton(
                "NotesBtn",
                toolRow,
                "メモ: OFF",
                new Color(0.18f, 0.24f, 0.36f, 1f),
                Color.white,
                26,
                ToggleNotesMode);
            _notesBtnBg = notesBtn.GetComponent<Image>();

            UIBuilder.CreateButton(
                "EraseBtn",
                toolRow,
                "消す (ERASE)",
                new Color(0.28f, 0.22f, 0.30f, 1f),
                Color.white,
                26,
                () => InputDigit(0));

            UIBuilder.CreateButton(
                "HintBtn",
                toolRow,
                "ヒント (HINT)",
                new Color(0.76f, 0.54f, 0.16f, 1f),
                Color.white,
                26,
                UseHint);

            // Number pad 1..9
            RectTransform padRow = UIBuilder.CreateRect("NumberPad", _uiRoot);
            padRow.anchorMin = new Vector2(0.5f, 0.12f);
            padRow.anchorMax = new Vector2(0.5f, 0.12f);
            padRow.sizeDelta = new Vector2(880f, 108f);

            HorizontalLayoutGroup padHlg = padRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            padHlg.spacing = 10f;
            padHlg.childControlWidth = true;
            padHlg.childControlHeight = true;
            padHlg.childForceExpandWidth = true;
            padHlg.childForceExpandHeight = true;

            for (int n = 1; n <= 9; n++)
            {
                int digit = n;
                UIBuilder.CreateButton(
                    $"Num_{digit}",
                    padRow,
                    digit.ToString(),
                    new Color(0.16f, 0.26f, 0.42f, 1f),
                    Color.white,
                    38,
                    () => InputDigit(digit));
            }
        }

        private void StartNewPuzzle(SudokuDifficulty diff)
        {
            _difficulty = diff;
            _logic.Generate(diff);
            _selRow = -1;
            _selCol = -1;
            _elapsedSeconds = 0f;

            for (int i = 0; i < 3; i++)
            {
                Image img = _diffButtons[i].GetComponent<Image>();
                img.color = i == (int)diff
                    ? new Color(0.18f, 0.72f, 0.58f, 1f)
                    : new Color(0.16f, 0.22f, 0.32f, 1f);
            }

            RefreshBoard();
            UpdateStatus();
        }

        private void SelectCell(int row, int col)
        {
            ProceduralAudio.Instance?.Play(SfxType.Click, 0.35f);
            _selRow = row;
            _selCol = col;
            RefreshBoard();
        }

        private void ToggleNotesMode()
        {
            _notesMode = !_notesMode;
            ProceduralAudio.Instance?.Play(SfxType.Click);
            if (_notesBtnBg != null)
            {
                _notesBtnBg.color = _notesMode
                    ? new Color(0.20f, 0.62f, 0.90f, 1f)
                    : new Color(0.18f, 0.24f, 0.36f, 1f);
                Text lbl = _notesBtnBg.GetComponentInChildren<Text>();
                if (lbl != null) lbl.text = _notesMode ? "メモ: ON" : "メモ: OFF";
            }
        }

        private void InputDigit(int digit)
        {
            if (_selRow < 0 || _selCol < 0) return;

            if (_notesMode && digit > 0)
            {
                _logic.ToggleNote(_selRow, _selCol, digit);
                ProceduralAudio.Instance?.Play(SfxType.Click, 0.4f);
                RefreshBoard();
                return;
            }

            if (!_logic.PlaceNumber(_selRow, _selCol, digit, out bool isCorrect)) return;

            if (digit == 0)
            {
                ProceduralAudio.Instance?.Play(SfxType.Click, 0.4f);
            }
            else if (isCorrect)
            {
                ProceduralAudio.Instance?.Play(SfxType.Place);
            }
            else
            {
                ProceduralAudio.Instance?.Play(SfxType.Error);
            }

            RefreshBoard();
            UpdateStatus();

            if (_logic.Mistakes >= SudokuLogic.MaxMistakes)
            {
                _manager.EndGame(false, 0, "ミスが3回に達しました！もう一度チャレンジしよう。", 5);
            }
            else if (_logic.IsComplete())
            {
                int finalScore = _logic.CalculateScore(_elapsedSeconds);
                _manager.ReportScore(finalScore);
                int coins = Mathf.Max(20, finalScore / 30);
                _manager.EndGame(true, finalScore, $"クリアタイム: {FormatTime(_elapsedSeconds)}  /  難易度: {_difficulty}", coins);
            }
        }

        private void UseHint()
        {
            if (_logic.ApplyHint(out int r, out int c))
            {
                ProceduralAudio.Instance?.Play(SfxType.Coin, 0.5f);
                _selRow = r;
                _selCol = c;
                RefreshBoard();
                UpdateStatus();

                if (_logic.IsComplete())
                {
                    int finalScore = _logic.CalculateScore(_elapsedSeconds);
                    _manager.ReportScore(finalScore);
                    _manager.EndGame(true, finalScore, $"クリアタイム: {FormatTime(_elapsedSeconds)}", 15);
                }
            }
        }

        private void RefreshBoard()
        {
            int selectedVal = (_selRow >= 0 && _selCol >= 0) ? _logic.Board[_selRow, _selCol] : 0;

            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    int val = _logic.Board[r, c];
                    bool isSelected = r == _selRow && c == _selCol;
                    bool samePeer = _selRow >= 0 && (r == _selRow || c == _selCol || (r / 3 == _selRow / 3 && c / 3 == _selCol / 3));
                    bool sameNumber = selectedVal > 0 && val == selectedVal;
                    bool isWrong = val > 0 && val != _logic.Solution[r, c];

                    Color bgColor = new Color(0.12f, 0.16f, 0.24f, 1f);
                    if (samePeer) bgColor = new Color(0.17f, 0.22f, 0.34f, 1f);
                    if (sameNumber) bgColor = new Color(0.22f, 0.36f, 0.56f, 1f);
                    if (isSelected) bgColor = new Color(0.24f, 0.54f, 0.84f, 1f);
                    if (isWrong) bgColor = new Color(0.62f, 0.18f, 0.22f, 1f);
                    _cellBgs[r, c].color = bgColor;

                    Text txt = _cellTexts[r, c];
                    if (val > 0)
                    {
                        txt.text = val.ToString();
                        txt.fontSize = 42;
                        txt.fontStyle = _logic.IsFixed[r, c] ? FontStyle.Bold : FontStyle.Normal;
                        txt.color = isWrong ? new Color(1f, 0.78f, 0.78f, 1f) :
                                    _logic.IsFixed[r, c] ? Color.white : new Color(0.55f, 0.92f, 1f, 1f);
                    }
                    else
                    {
                        int mask = _logic.NotesMask[r, c];
                        if (mask != 0)
                        {
                            txt.text = FormatNotes(mask);
                            txt.fontSize = 18;
                            txt.fontStyle = FontStyle.Normal;
                            txt.color = new Color(0.75f, 0.82f, 0.94f, 0.9f);
                        }
                        else
                        {
                            txt.text = "";
                        }
                    }
                }
            }
        }

        private static string FormatNotes(int mask)
        {
            StringBuilder sb = new StringBuilder();
            for (int n = 1; n <= 9; n++)
            {
                if ((mask & (1 << n)) != 0)
                {
                    if (sb.Length > 0) sb.Append(' ');
                    sb.Append(n);
                }
            }
            return sb.ToString();
        }

        private void UpdateStatus()
        {
            _manager.SetStatusText($"TIME: {FormatTime(_elapsedSeconds)}   |   MISTAKES: {_logic.Mistakes}/{SudokuLogic.MaxMistakes}   |   HINTS: {_logic.HintsUsed}");
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }

        public void Tick(float deltaTime)
        {
            _elapsedSeconds += deltaTime;
            if (Mathf.FloorToInt(_elapsedSeconds) != Mathf.FloorToInt(_elapsedSeconds - deltaTime))
            {
                UpdateStatus();
            }

            // Keyboard shortcuts 1..9 & Backspace
            for (int n = 1; n <= 9; n++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + n) || Input.GetKeyDown(KeyCode.Keypad0 + n))
                {
                    InputDigit(n);
                }
            }
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Alpha0))
            {
                InputDigit(0);
            }
        }

        public void FixedTick(float fixedDeltaTime) { }

        public void Restart()
        {
            StartNewPuzzle(_difficulty);
        }

        public void Cleanup() { }
    }
}
