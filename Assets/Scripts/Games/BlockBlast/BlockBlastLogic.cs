using System;
using System.Collections.Generic;

namespace PocketArcade.Games.BlockBlast
{
    public struct CellCoord
    {
        public int Row;
        public int Col;

        public CellCoord(int row, int col)
        {
            Row = row;
            Col = col;
        }
    }

    public class BlockPiece
    {
        public CellCoord[] Cells;
        public int ColorIndex;
        public int Width;
        public int Height;

        public BlockPiece(CellCoord[] cells, int colorIndex)
        {
            Cells = cells;
            ColorIndex = colorIndex;
            int maxR = 0;
            int maxC = 0;
            foreach (CellCoord c in cells)
            {
                if (c.Row > maxR) maxR = c.Row;
                if (c.Col > maxC) maxC = c.Col;
            }
            Height = maxR + 1;
            Width = maxC + 1;
        }
    }

    public struct PlaceResult
    {
        public bool Placed;
        public int LinesCleared;
        public int PointsEarned;
        public int ComboStreak;
        public bool TrayRefilled;
        public bool GameOver;
    }

    /// <summary>
    /// Pure C# rules engine for 8x8 Block Blast.
    /// </summary>
    public class BlockBlastLogic
    {
        public const int BoardSize = 8;
        public const int TraySize = 3;

        // 0 = empty, >0 = color index (1..7)
        public readonly int[,] Board = new int[BoardSize, BoardSize];
        public readonly BlockPiece[] Tray = new BlockPiece[TraySize];

        public int Score { get; private set; }
        public int ComboStreak { get; private set; }

        private readonly Random _rng;

        private static readonly CellCoord[][] ShapeLibrary =
        {
            // Singles & lines
            new[] { new CellCoord(0, 0) },
            new[] { new CellCoord(0, 0), new CellCoord(0, 1) },
            new[] { new CellCoord(0, 0), new CellCoord(1, 0) },
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2) },
            new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0) },
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2), new CellCoord(0, 3) },
            new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0), new CellCoord(3, 0) },
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2), new CellCoord(0, 3), new CellCoord(0, 4) },
            new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0), new CellCoord(3, 0), new CellCoord(4, 0) },
            // Squares
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(1, 0), new CellCoord(1, 1) },
            new[] {
                new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2),
                new CellCoord(1, 0), new CellCoord(1, 1), new CellCoord(1, 2),
                new CellCoord(2, 0), new CellCoord(2, 1), new CellCoord(2, 2)
            },
            // L & corners
            new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(1, 1) },
            new[] { new CellCoord(0, 1), new CellCoord(1, 0), new CellCoord(1, 1) },
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(1, 0) },
            new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0), new CellCoord(2, 1) },
            new[] { new CellCoord(0, 1), new CellCoord(1, 1), new CellCoord(2, 1), new CellCoord(2, 0) },
            // T & Z
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(0, 2), new CellCoord(1, 1) },
            new[] { new CellCoord(0, 0), new CellCoord(0, 1), new CellCoord(1, 1), new CellCoord(1, 2) },
        };

        public BlockBlastLogic(int? seed = null)
        {
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
            Reset();
        }

        public void Reset()
        {
            Array.Clear(Board, 0, Board.Length);
            Score = 0;
            ComboStreak = 0;
            RefillTray();
        }

        public void RefillTray()
        {
            for (int i = 0; i < TraySize; i++)
            {
                CellCoord[] shape = ShapeLibrary[_rng.Next(ShapeLibrary.Length)];
                int color = _rng.Next(1, 8);
                Tray[i] = new BlockPiece(shape, color);
            }
        }

        public bool CanPlace(BlockPiece piece, int anchorRow, int anchorCol)
        {
            if (piece == null) return false;
            foreach (CellCoord c in piece.Cells)
            {
                int r = anchorRow + c.Row;
                int col = anchorCol + c.Col;
                if (r < 0 || r >= BoardSize || col < 0 || col >= BoardSize) return false;
                if (Board[r, col] != 0) return false;
            }
            return true;
        }

        public PlaceResult TryPlace(int trayIndex, int anchorRow, int anchorCol)
        {
            PlaceResult result = new PlaceResult();
            if (trayIndex < 0 || trayIndex >= TraySize) return result;

            BlockPiece piece = Tray[trayIndex];
            if (!CanPlace(piece, anchorRow, anchorCol)) return result;

            foreach (CellCoord c in piece.Cells)
            {
                Board[anchorRow + c.Row, anchorCol + c.Col] = piece.ColorIndex;
            }

            Tray[trayIndex] = null;
            result.Placed = true;

            // Detect full rows and columns simultaneously
            List<int> fullRows = new List<int>();
            List<int> fullCols = new List<int>();

            for (int r = 0; r < BoardSize; r++)
            {
                bool full = true;
                for (int c = 0; c < BoardSize; c++)
                {
                    if (Board[r, c] == 0) { full = false; break; }
                }
                if (full) fullRows.Add(r);
            }

            for (int c = 0; c < BoardSize; c++)
            {
                bool full = true;
                for (int r = 0; r < BoardSize; r++)
                {
                    if (Board[r, c] == 0) { full = false; break; }
                }
                if (full) fullCols.Add(c);
            }

            foreach (int r in fullRows)
            {
                for (int c = 0; c < BoardSize; c++) Board[r, c] = 0;
            }
            foreach (int c in fullCols)
            {
                for (int r = 0; r < BoardSize; r++) Board[r, c] = 0;
            }

            int lines = fullRows.Count + fullCols.Count;
            result.LinesCleared = lines;

            int points = piece.Cells.Length * 10;
            if (lines > 0)
            {
                ComboStreak++;
                points += lines * lines * 100 * ComboStreak;
            }
            else
            {
                ComboStreak = 0;
            }

            Score += points;
            result.PointsEarned = points;
            result.ComboStreak = ComboStreak;

            bool allEmpty = true;
            for (int i = 0; i < TraySize; i++)
            {
                if (Tray[i] != null) { allEmpty = false; break; }
            }
            if (allEmpty)
            {
                RefillTray();
                result.TrayRefilled = true;
            }

            result.GameOver = !HasAnyValidMove();
            return result;
        }

        public bool HasAnyValidMove()
        {
            for (int i = 0; i < TraySize; i++)
            {
                BlockPiece piece = Tray[i];
                if (piece == null) continue;

                for (int r = 0; r < BoardSize; r++)
                {
                    for (int c = 0; c < BoardSize; c++)
                    {
                        if (CanPlace(piece, r, c)) return true;
                    }
                }
            }
            return false;
        }
    }
}
