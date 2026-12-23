using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    public class ReelStrip
    {
        public const int Length = 50;
        public const int VisibleRows = 3;

        private readonly SymbolType[] _cells = new SymbolType[Length];

        public ReelStrip(IEnumerable<SymbolType> initialCells)
        {
            if (initialCells == null) throw new ArgumentNullException(nameof(initialCells));

            int i = 0;
            foreach (var sym in initialCells)
            {
                if (i >= Length)
                {
                    throw new ArgumentException($"ReelStrip requires exactly {Length} cells; more were provided.", nameof(initialCells));
                }

                _cells[i++] = sym;
            }

            if (i != Length)
            {
                throw new ArgumentException($"ReelStrip requires exactly {Length} cells, got {i}.");
            }
        }

        public SymbolType GetCellAt(int index)
        {
            int wrapped = ((index % Length) + Length) % Length;
            return _cells[wrapped];
        }

        public void SetCellAt(int index, SymbolType symbol)
        {
            int wrapped = ((index % Length) + Length) % Length;
            _cells[wrapped] = symbol;
        }

        public int ReplaceSymbols(
            SymbolType symbol,
            int count,
            Func<SymbolType, bool> canReplace = null,
            Random random = null)
        {
            if (!IsNormalSymbol(symbol))
            {
                throw new ArgumentException("Only a normal symbol can be added by replacing reel cells.", nameof(symbol));
            }

            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (count == 0)
            {
                return 0;
            }

            canReplace = canReplace ?? (candidate => IsNormalSymbol(candidate) && candidate != symbol);
            random = random ?? new Random();

            var replaceableIndices = new List<int>();
            for (int i = 0; i < Length; i++)
            {
                SymbolType current = _cells[i];
                if (current != symbol && IsNormalSymbol(current) && canReplace(current))
                {
                    replaceableIndices.Add(i);
                }
            }

            if (replaceableIndices.Count < count)
            {
                throw new InvalidOperationException(
                    $"Cannot add {count} {symbol} symbols; only {replaceableIndices.Count} eligible cells are available.");
            }

            for (int i = 0; i < count; i++)
            {
                int selected = random.Next(i, replaceableIndices.Count);
                int index = replaceableIndices[selected];
                replaceableIndices[selected] = replaceableIndices[i];
                replaceableIndices[i] = index;
                _cells[index] = symbol;
            }

            return count;
        }

        public static bool IsNormalSymbol(SymbolType symbol)
        {
            return symbol >= SymbolType.Cherry && symbol <= SymbolType.Seven;
        }

        /// <summary>
        /// 停止位置を先頭とした連続3マス（0:上段, 1:中段, 2:下段）を返します。
        /// </summary>
        public void ReadWindow(int stopIndex, SymbolType[] outThreeCells)
        {
            if (outThreeCells == null || outThreeCells.Length < VisibleRows)
            {
                throw new ArgumentException($"Output buffer must contain at least {VisibleRows} cells.", nameof(outThreeCells));
            }

            for (int r = 0; r < VisibleRows; r++)
            {
                outThreeCells[r] = GetCellAt(stopIndex + r);
            }
        }
    }

    public class SlotBoard
    {
        public const int ReelCount = 5;
        public const int RowCount = 3;

        private readonly ReelStrip[] _reels;
        private readonly Random _rng;

        // [row (0..2), reel (0..4)]
        public SymbolType[,] Grid { get; } = new SymbolType[RowCount, ReelCount];
        public int[] LastStopIndices { get; } = new int[ReelCount];

        public SlotBoard(ReelStrip[] reels, int? seed = null)
        {
            if (reels == null || reels.Length != ReelCount)
            {
                throw new ArgumentException($"SlotBoard requires {ReelCount} reels.");
            }

            _reels = (ReelStrip[])reels.Clone();
            for (int i = 0; i < _reels.Length; i++)
            {
                if (_reels[i] == null)
                {
                    throw new ArgumentException($"Reel at index {i} is null.", nameof(reels));
                }
            }

            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public ReelStrip GetReel(int reelIndex) => _reels[reelIndex];

        public void Spin()
        {
            var window = new SymbolType[RowCount];
            for (int reel = 0; reel < ReelCount; reel++)
            {
                int stop = _rng.Next(0, ReelStrip.Length);
                LastStopIndices[reel] = stop;
                _reels[reel].ReadWindow(stop, window);

                for (int row = 0; row < RowCount; row++)
                {
                    Grid[row, reel] = window[row];
                }
            }
        }
    }
}