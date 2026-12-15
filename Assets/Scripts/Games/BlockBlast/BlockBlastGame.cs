using PocketArcade.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade.Games.BlockBlast
{
    /// <summary>
    /// Interactive uGUI implementation of 8x8 Block Blast with tap-to-place and drag-and-drop preview.
    /// </summary>
    public class BlockBlastGame : IMiniGame
    {
        public MiniGameInfo Info { get; } = new MiniGameInfo
        {
            Id = "block_blast",
            Title = "ブロックブラスト",
            Subtitle = "8×8の盤面にブロックをはめて縦横一列を消そう！",
            Tag = "PUZZLE / COMBO",
            Is3D = false,
            AccentColor = new Color(0.24f, 0.56f, 0.98f, 1f),
            ControlsHint = "下のブロックをタップまたはドラッグして盤面に配置"
        };

        private static readonly Color EmptyCellColor = new Color(0.14f, 0.18f, 0.28f, 1f);
        private static readonly Color[] PiecePalette =
        {
            EmptyCellColor,
            new Color(0.98f, 0.34f, 0.38f, 1f), // Red
            new Color(1.00f, 0.62f, 0.18f, 1f), // Orange
            new Color(0.98f, 0.84f, 0.22f, 1f), // Yellow
            new Color(0.24f, 0.82f, 0.48f, 1f), // Green
            new Color(0.20f, 0.78f, 0.96f, 1f), // Cyan
            new Color(0.42f, 0.46f, 0.98f, 1f), // Indigo
            new Color(0.84f, 0.36f, 0.94f, 1f)  // Purple
        };

        private GameManager _manager;
        private RectTransform _uiRoot;
        private BlockBlastLogic _logic;

        private readonly Image[,] _boardCells = new Image[BlockBlastLogic.BoardSize, BlockBlastLogic.BoardSize];
        private RectTransform _boardRect;
        private readonly RectTransform[] _traySlots = new RectTransform[BlockBlastLogic.TraySize];
        private readonly Image[] _traySlotBgs = new Image[BlockBlastLogic.TraySize];

        private int _selectedTrayIndex = -1;
        private bool _isDragging;
        private int _hoverRow = -1;
        private int _hoverCol = -1;
        private Text _feedbackText;
        private float _feedbackTimer;

        public void Initialize(GameManager manager, Transform worldRoot, RectTransform uiRoot)
        {
            _manager = manager;
            _uiRoot = uiRoot;
            _logic = new BlockBlastLogic();

            BuildUI();
            RefreshAllVisuals();
        }

        private void BuildUI()
        {
            // Dark arcade backdrop
            Image bg = UIBuilder.CreatePanel("BlockBlastBG", _uiRoot, new Color(0.08f, 0.10f, 0.17f, 1f), false);
            UIBuilder.StretchFill(bg.rectTransform);

            // Board container
            Image boardFrame = UIBuilder.CreatePanel("BoardFrame", _uiRoot, new Color(0.10f, 0.13f, 0.21f, 1f), true);
            _boardRect = boardFrame.rectTransform;
            _boardRect.anchorMin = new Vector2(0.5f, 0.57f);
            _boardRect.anchorMax = new Vector2(0.5f, 0.57f);
            _boardRect.sizeDelta = new Vector2(820f, 820f);

            GridLayoutGroup grid = boardFrame.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(92f, 92f);
            grid.spacing = new Vector2(8f, 8f);
            grid.padding = new RectOffset(14, 14, 14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = BlockBlastLogic.BoardSize;

            for (int r = 0; r < BlockBlastLogic.BoardSize; r++)
            {
                for (int c = 0; c < BlockBlastLogic.BoardSize; c++)
                {
                    int row = r;
                    int col = c;
                    Image cell = UIBuilder.CreatePanel($"Cell_{r}_{c}", boardFrame.transform, EmptyCellColor, true);
                    _boardCells[r, c] = cell;

                    UIBuilder.AddPointerListener(cell.gameObject, EventTriggerType.PointerEnter, _ =>
                    {
                        if (_selectedTrayIndex >= 0 && !_isDragging)
                        {
                            _hoverRow = row;
                            _hoverCol = col;
                            RefreshBoardVisuals();
                        }
                    });
                    UIBuilder.AddPointerListener(cell.gameObject, EventTriggerType.PointerClick, _ =>
                    {
                        if (_selectedTrayIndex >= 0)
                        {
                            TryPlaceSelected(row, col);
                        }
                    });
                }
            }

            // Combo / Feedback label
            _feedbackText = UIBuilder.CreateText(
                "Feedback",
                _uiRoot,
                "",
                36,
                new Color(1f, 0.88f, 0.32f, 1f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            _feedbackText.rectTransform.anchorMin = new Vector2(0.1f, 0.26f);
            _feedbackText.rectTransform.anchorMax = new Vector2(0.9f, 0.32f);
            _feedbackText.rectTransform.offsetMin = Vector2.zero;
            _feedbackText.rectTransform.offsetMax = Vector2.zero;

            // Tray container at bottom
            RectTransform trayBar = UIBuilder.CreateRect("TrayBar", _uiRoot);
            trayBar.anchorMin = new Vector2(0.5f, 0.13f);
            trayBar.anchorMax = new Vector2(0.5f, 0.13f);
            trayBar.sizeDelta = new Vector2(920f, 270f);

            HorizontalLayoutGroup hlg = trayBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            for (int i = 0; i < BlockBlastLogic.TraySize; i++)
            {
                int slotIdx = i;
                Image slotBg = UIBuilder.CreatePanel($"TraySlot_{i}", trayBar, new Color(0.12f, 0.16f, 0.25f, 1f), true);
                _traySlotBgs[i] = slotBg;
                _traySlots[i] = slotBg.rectTransform;

                UIBuilder.AddPointerListener(slotBg.gameObject, EventTriggerType.PointerDown, data =>
                {
                    if (_logic.Tray[slotIdx] == null) return;
                    ProceduralAudio.Instance?.Play(SfxType.Click, 0.45f);
                    _selectedTrayIndex = slotIdx;
                    _isDragging = true;
                    UpdateHoverFromScreenPos(data.position);
                    RefreshAllVisuals();
                });

                UIBuilder.AddPointerListener(slotBg.gameObject, EventTriggerType.Drag, data =>
                {
                    if (!_isDragging || _selectedTrayIndex != slotIdx) return;
                    UpdateHoverFromScreenPos(data.position);
                    RefreshBoardVisuals();
                });

                UIBuilder.AddPointerListener(slotBg.gameObject, EventTriggerType.PointerUp, data =>
                {
                    if (!_isDragging || _selectedTrayIndex != slotIdx) return;
                    _isDragging = false;
                    if (UpdateHoverFromScreenPos(data.position))
                    {
                        TryPlaceSelected(_hoverRow, _hoverCol);
                    }
                    else
                    {
                        // Keep selected so user can also tap a board cell
                        _hoverRow = -1;
                        _hoverCol = -1;
                        RefreshAllVisuals();
                    }
                });
            }
        }

        private bool UpdateHoverFromScreenPos(Vector2 screenPos)
        {
            if (_selectedTrayIndex < 0 || _logic.Tray[_selectedTrayIndex] == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_boardRect, screenPos, null, out Vector2 local))
            {
                _hoverRow = -1;
                _hoverCol = -1;
                return false;
            }

            Rect rect = _boardRect.rect;
            float normX = (local.x - rect.xMin) / rect.width;
            float normY = (rect.yMax - local.y) / rect.height; // Top-to-bottom row

            if (normX < -0.05f || normX > 1.05f || normY < -0.05f || normY > 1.05f)
            {
                _hoverRow = -1;
                _hoverCol = -1;
                return false;
            }

            BlockPiece piece = _logic.Tray[_selectedTrayIndex];
            int centerCol = Mathf.FloorToInt(normX * BlockBlastLogic.BoardSize);
            int centerRow = Mathf.FloorToInt(normY * BlockBlastLogic.BoardSize);

            _hoverRow = Mathf.Clamp(centerRow - piece.Height / 2, 0, BlockBlastLogic.BoardSize - piece.Height);
            _hoverCol = Mathf.Clamp(centerCol - piece.Width / 2, 0, BlockBlastLogic.BoardSize - piece.Width);
            return true;
        }

        private void TryPlaceSelected(int anchorRow, int anchorCol)
        {
            if (_selectedTrayIndex < 0) return;
            PlaceResult res = _logic.TryPlace(_selectedTrayIndex, anchorRow, anchorCol);
            if (!res.Placed)
            {
                ProceduralAudio.Instance?.Play(SfxType.Error, 0.4f);
                return;
            }

            if (res.LinesCleared > 0)
            {
                ProceduralAudio.Instance?.Play(SfxType.LineClear);
                ShowFeedback(res.ComboStreak > 1
                    ? $"{res.LinesCleared} LINE CLEAR!  {res.ComboStreak}x COMBO! (+{res.PointsEarned})"
                    : $"{res.LinesCleared} LINE CLEAR! (+{res.PointsEarned})");
            }
            else
            {
                ProceduralAudio.Instance?.Play(SfxType.Place);
            }

            _selectedTrayIndex = -1;
            _hoverRow = -1;
            _hoverCol = -1;
            _manager.ReportScore(_logic.Score);
            RefreshAllVisuals();

            if (res.GameOver)
            {
                int coins = Mathf.Max(5, _logic.Score / 100);
                _manager.EndGame(false, _logic.Score, "置ける場所がなくなりました！", coins);
            }
        }

        private void ShowFeedback(string message)
        {
            if (_feedbackText == null) return;
            _feedbackText.text = message;
            _feedbackTimer = 1.6f;
        }

        private void RefreshAllVisuals()
        {
            RefreshBoardVisuals();
            RefreshTrayVisuals();
        }

        private void RefreshBoardVisuals()
        {
            for (int r = 0; r < BlockBlastLogic.BoardSize; r++)
            {
                for (int c = 0; c < BlockBlastLogic.BoardSize; c++)
                {
                    int val = _logic.Board[r, c];
                    _boardCells[r, c].color = val >= 0 && val < PiecePalette.Length ? PiecePalette[val] : EmptyCellColor;
                }
            }

            // Ghost preview
            if (_selectedTrayIndex >= 0 && _hoverRow >= 0 && _hoverCol >= 0)
            {
                BlockPiece piece = _logic.Tray[_selectedTrayIndex];
                if (piece != null)
                {
                    bool valid = _logic.CanPlace(piece, _hoverRow, _hoverCol);
                    Color baseCol = PiecePalette[piece.ColorIndex];
                    Color ghostCol = valid
                        ? new Color(baseCol.r, baseCol.g, baseCol.b, 0.55f)
                        : new Color(1f, 0.2f, 0.2f, 0.45f);

                    foreach (CellCoord cell in piece.Cells)
                    {
                        int r = _hoverRow + cell.Row;
                        int c = _hoverCol + cell.Col;
                        if (r >= 0 && r < BlockBlastLogic.BoardSize && c >= 0 && c < BlockBlastLogic.BoardSize)
                        {
                            _boardCells[r, c].color = Color.Lerp(_boardCells[r, c].color, ghostCol, 0.7f);
                        }
                    }
                }
            }
        }

        private void RefreshTrayVisuals()
        {
            for (int i = 0; i < BlockBlastLogic.TraySize; i++)
            {
                RectTransform slot = _traySlots[i];
                for (int k = slot.childCount - 1; k >= 0; k--)
                {
                    Object.Destroy(slot.GetChild(k).gameObject);
                }

                bool selected = i == _selectedTrayIndex;
                _traySlotBgs[i].color = selected
                    ? new Color(0.20f, 0.28f, 0.44f, 1f)
                    : new Color(0.12f, 0.16f, 0.25f, 1f);

                BlockPiece piece = _logic.Tray[i];
                if (piece == null) continue;

                float cellSize = 36f;
                float gap = 5f;
                float totalW = piece.Width * cellSize + (piece.Width - 1) * gap;
                float totalH = piece.Height * cellSize + (piece.Height - 1) * gap;

                Color color = PiecePalette[piece.ColorIndex];
                foreach (CellCoord cell in piece.Cells)
                {
                    Image block = UIBuilder.CreatePanel("MiniCell", slot, color, true);
                    block.raycastTarget = false;
                    RectTransform rt = block.rectTransform;
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(cellSize, cellSize);
                    float x = -totalW * 0.5f + cell.Col * (cellSize + gap) + cellSize * 0.5f;
                    float y = totalH * 0.5f - cell.Row * (cellSize + gap) - cellSize * 0.5f;
                    rt.anchoredPosition = new Vector2(x, y);
                }
            }
        }

        public void Tick(float deltaTime)
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= deltaTime;
                if (_feedbackTimer <= 0f && _feedbackText != null)
                {
                    _feedbackText.text = "";
                }
            }
        }

        public void FixedTick(float fixedDeltaTime) { }

        public void Restart()
        {
            _logic.Reset();
            _selectedTrayIndex = -1;
            _isDragging = false;
            _hoverRow = -1;
            _hoverCol = -1;
            if (_feedbackText != null) _feedbackText.text = "";
            RefreshAllVisuals();
        }

        public void Cleanup() { }
    }
}
