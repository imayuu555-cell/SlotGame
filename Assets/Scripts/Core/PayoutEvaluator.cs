using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    public enum WinKind
    {
        HorizontalLine,
        StarScatter
    }

    public struct WinHit
    {
        public WinKind kind;
        public SymbolType symbol;
        public int rowIndex;
        public int startCol;
        public int count;
        public int baseMultiplier;
        public int finalMultiplier;
        public long payoutCoins;
        public int freeSpinsAwarded;
    }

    public class PayoutEvaluationContext
    {
        public long betCoins;
        public PayoutTable payoutTable;
        public bool isFreeSpin;

        public Func<SymbolType, int, int, int> multiplierModifier;
        public Func<WinHit, long, long> payoutModifier;
    }

    public class PayoutEvaluator
    {
        private static readonly SymbolType[] NormalSymbols =
        {
            SymbolType.Cherry,
            SymbolType.Lemon,
            SymbolType.Plum,
            SymbolType.Bell,
            SymbolType.Watermelon,
            SymbolType.Diamond,
            SymbolType.Bar,
            SymbolType.Seven
        };

        public List<WinHit> Evaluate(SymbolType[,] grid, PayoutEvaluationContext context)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (context.payoutTable == null) throw new ArgumentNullException(nameof(context.payoutTable));
            if (context.betCoins < 0) throw new ArgumentOutOfRangeException(nameof(context.betCoins));
            if (grid.GetLength(0) != SlotBoard.RowCount || grid.GetLength(1) != SlotBoard.ReelCount)
            {
                throw new ArgumentException(
                    $"Board must be {SlotBoard.RowCount} rows by {SlotBoard.ReelCount} reels.", nameof(grid));
            }

            var hits = new List<WinHit>();
            for (int row = 0; row < SlotBoard.RowCount; row++)
            {
                EvaluateRow(grid, row, context, hits);
            }

            int starCount = CountStars(grid);
            if (starCount >= 3)
            {
                int multiplierCount = Math.Min(starCount, 5);
                int freeSpins = context.isFreeSpin ? 0 : GetFreeSpinAward(starCount);
                hits.Add(CreateHit(
                    WinKind.StarScatter,
                    SymbolType.Star,
                    -1,
                    -1,
                    starCount,
                    multiplierCount,
                    freeSpins,
                    context));
            }

            return hits;
        }

        public long CalculateTotalPayout(SymbolType[,] grid, PayoutEvaluationContext context)
        {
            long total = 0;
            foreach (WinHit hit in Evaluate(grid, context))
            {
                total = checked(total + hit.payoutCoins);
            }

            return total;
        }

        private static void EvaluateRow(
            SymbolType[,] grid,
            int row,
            PayoutEvaluationContext context,
            List<WinHit> hits)
        {
            foreach (SymbolType targetSymbol in NormalSymbols)
            {
                var covered = new bool[SlotBoard.ReelCount];
                for (int length = SlotBoard.ReelCount; length >= 3; length--)
                {
                    for (int start = 0; start + length <= SlotBoard.ReelCount; start++)
                    {
                        if (IsFullyCovered(covered, start, length)
                            || !IsContiguousMatch(grid, row, start, length, targetSymbol))
                        {
                            continue;
                        }

                        hits.Add(CreateHit(
                            WinKind.HorizontalLine,
                            targetSymbol,
                            row,
                            start,
                            length,
                            length,
                            0,
                            context));

                        for (int column = start; column < start + length; column++)
                        {
                            covered[column] = true;
                        }
                    }
                }
            }
        }

        private static bool IsFullyCovered(bool[] covered, int start, int length)
        {
            for (int column = start; column < start + length; column++)
            {
                if (!covered[column]) return false;
            }

            return true;
        }

        private static bool IsContiguousMatch(
            SymbolType[,] grid,
            int row,
            int startColumn,
            int length,
            SymbolType targetSymbol)
        {
            bool containsTarget = false;
            for (int offset = 0; offset < length; offset++)
            {
                SymbolType symbol = grid[row, startColumn + offset];
                if (symbol == targetSymbol)
                {
                    containsTarget = true;
                }
                else if (symbol != SymbolType.Wild)
                {
                    return false;
                }
            }

            return containsTarget;
        }

        private static WinHit CreateHit(
            WinKind kind,
            SymbolType symbol,
            int row,
            int startColumn,
            int count,
            int payoutCount,
            int freeSpins,
            PayoutEvaluationContext context)
        {
            int baseMultiplier = context.payoutTable.GetBaseMultiplier(symbol, payoutCount);
            int finalMultiplier = context.multiplierModifier == null
                ? baseMultiplier
                : context.multiplierModifier(symbol, payoutCount, baseMultiplier);
            if (finalMultiplier < 0)
            {
                throw new InvalidOperationException("A multiplier modifier cannot return a negative value.");
            }

            long payout = checked(context.betCoins * finalMultiplier);
            var hit = new WinHit
            {
                kind = kind,
                symbol = symbol,
                rowIndex = row,
                startCol = startColumn,
                count = count,
                baseMultiplier = baseMultiplier,
                finalMultiplier = finalMultiplier,
                payoutCoins = payout,
                freeSpinsAwarded = freeSpins
            };

            if (context.payoutModifier != null)
            {
                payout = context.payoutModifier(hit, payout);
                if (payout < 0)
                {
                    throw new InvalidOperationException("A payout modifier cannot return a negative value.");
                }

                hit.payoutCoins = payout;
            }

            return hit;
        }

        private static int CountStars(SymbolType[,] grid)
        {
            int count = 0;
            for (int row = 0; row < SlotBoard.RowCount; row++)
            {
                for (int column = 0; column < SlotBoard.ReelCount; column++)
                {
                    if (grid[row, column] == SymbolType.Star) count++;
                }
            }

            return count;
        }

        private static int GetFreeSpinAward(int starCount)
        {
            if (starCount >= 7) return 8;
            if (starCount >= 5) return 5;
            if (starCount >= 3) return 3;
            return 0;
        }
    }
}
