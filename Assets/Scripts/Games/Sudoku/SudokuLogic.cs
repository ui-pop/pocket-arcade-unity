using System;

namespace PocketArcade.Games.Sudoku
{
    public enum SudokuDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    /// <summary>
    /// Pure C# 9x9 Sudoku generator, validator, notes manager, and hint provider.
    /// </summary>
    public class SudokuLogic
    {
        public const int Size = 9;
        public const int MaxMistakes = 3;

        public readonly int[,] Solution = new int[Size, Size];
        public readonly int[,] Board = new int[Size, Size];
        public readonly bool[,] IsFixed = new bool[Size, Size];
        public readonly int[,] NotesMask = new int[Size, Size];

        public int Mistakes { get; private set; }
        public int HintsUsed { get; private set; }
        public SudokuDifficulty Difficulty { get; private set; }

        private readonly Random _rng;

        public SudokuLogic(int? seed = null)
        {
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public void Generate(SudokuDifficulty difficulty)
        {
            Difficulty = difficulty;
            Mistakes = 0;
            HintsUsed = 0;
            Array.Clear(Solution, 0, Solution.Length);
            Array.Clear(Board, 0, Board.Length);
            Array.Clear(IsFixed, 0, IsFixed.Length);
            Array.Clear(NotesMask, 0, NotesMask.Length);

            // Fill diagonal 3x3 boxes independently first for fast random seed
            for (int box = 0; box < Size; box += 3)
            {
                FillBox(box, box);
            }

            SolveBacktrack(Solution, 0, 0);

            // Copy solution into playable board
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    Board[r, c] = Solution[r, c];
                    IsFixed[r, c] = true;
                }
            }

            int cluesToKeep = difficulty == SudokuDifficulty.Easy ? 42 :
                              difficulty == SudokuDifficulty.Normal ? 33 : 26;
            int toRemove = 81 - cluesToKeep;

            int[] indices = new int[81];
            for (int i = 0; i < 81; i++) indices[i] = i;
            Shuffle(indices);

            int removed = 0;
            for (int i = 0; i < 81 && removed < toRemove; i++)
            {
                int r = indices[i] / Size;
                int c = indices[i] % Size;
                Board[r, c] = 0;
                IsFixed[r, c] = false;
                removed++;
            }
        }

        private void FillBox(int startRow, int startCol)
        {
            int[] nums = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            Shuffle(nums);
            int idx = 0;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    Solution[startRow + r, startCol + c] = nums[idx++];
                }
            }
        }

        private bool SolveBacktrack(int[,] grid, int row, int col)
        {
            if (row == Size) return true;
            int nextRow = col == Size - 1 ? row + 1 : row;
            int nextCol = col == Size - 1 ? 0 : col + 1;

            if (grid[row, col] != 0)
            {
                return SolveBacktrack(grid, nextRow, nextCol);
            }

            int[] candidates = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            Shuffle(candidates);

            for (int i = 0; i < 9; i++)
            {
                int val = candidates[i];
                if (IsValidPlacement(grid, row, col, val))
                {
                    grid[row, col] = val;
                    if (SolveBacktrack(grid, nextRow, nextCol)) return true;
                    grid[row, col] = 0;
                }
            }
            return false;
        }

        public static bool IsValidPlacement(int[,] grid, int row, int col, int value)
        {
            for (int i = 0; i < Size; i++)
            {
                if (grid[row, i] == value) return false;
                if (grid[i, col] == value) return false;
            }
            int boxR = (row / 3) * 3;
            int boxC = (col / 3) * 3;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    if (grid[boxR + r, boxC + c] == value) return false;
                }
            }
            return true;
        }

        public bool PlaceNumber(int row, int col, int value, out bool isCorrect)
        {
            isCorrect = false;
            if (row < 0 || row >= Size || col < 0 || col >= Size) return false;
            if (IsFixed[row, col]) return false;

            if (value == 0)
            {
                Board[row, col] = 0;
                NotesMask[row, col] = 0;
                isCorrect = true;
                return true;
            }

            Board[row, col] = value;
            NotesMask[row, col] = 0;
            isCorrect = Solution[row, col] == value;
            if (!isCorrect)
            {
                Mistakes++;
            }
            else
            {
                ClearNotesForPeer(row, col, value);
            }
            return true;
        }

        public void ToggleNote(int row, int col, int value)
        {
            if (row < 0 || row >= Size || col < 0 || col >= Size) return;
            if (IsFixed[row, col] || Board[row, col] != 0) return;
            if (value < 1 || value > 9) return;
            NotesMask[row, col] ^= (1 << value);
        }

        public bool ApplyHint(out int hintRow, out int hintCol)
        {
            hintRow = -1;
            hintCol = -1;
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (Board[r, c] != Solution[r, c])
                    {
                        Board[r, c] = Solution[r, c];
                        IsFixed[r, c] = true;
                        NotesMask[r, c] = 0;
                        HintsUsed++;
                        hintRow = r;
                        hintCol = c;
                        return true;
                    }
                }
            }
            return false;
        }

        public bool IsComplete()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (Board[r, c] != Solution[r, c]) return false;
                }
            }
            return true;
        }

        public int CalculateScore(float elapsedSeconds)
        {
            int baseScore = Difficulty == SudokuDifficulty.Easy ? 600 :
                            Difficulty == SudokuDifficulty.Normal ? 1000 : 1600;
            int timeBonus = Math.Max(0, 600 - (int)elapsedSeconds);
            int penalty = Mistakes * 150 + HintsUsed * 120;
            return Math.Max(100, baseScore + timeBonus - penalty);
        }

        private void ClearNotesForPeer(int row, int col, int value)
        {
            int bit = ~(1 << value);
            for (int i = 0; i < Size; i++)
            {
                NotesMask[row, i] &= bit;
                NotesMask[i, col] &= bit;
            }
            int boxR = (row / 3) * 3;
            int boxC = (col / 3) * 3;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    NotesMask[boxR + r, boxC + c] &= bit;
                }
            }
        }

        private void Shuffle(int[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                int tmp = array[i];
                array[i] = array[j];
                array[j] = tmp;
            }
        }
    }
}
