using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace SlotGame.Core
{
    [Serializable]
    public struct SymbolCount
    {
        public SymbolType symbol;
        public int count;
    }

    [CreateAssetMenu(fileName = "SlotMachineConfig", menuName = "SlotGame/Slot Machine Config")]
    public class SlotMachineConfig : ScriptableObject
    {
        [SerializeField] private List<SymbolCount> normalSymbolCounts = new List<SymbolCount>
        {
            new SymbolCount { symbol = SymbolType.Cherry, count = 10 },
            new SymbolCount { symbol = SymbolType.Lemon, count = 8 },
            new SymbolCount { symbol = SymbolType.Watermelon, count = 7 },
            new SymbolCount { symbol = SymbolType.Plum, count = 6 },
            new SymbolCount { symbol = SymbolType.Bell, count = 5 },
            new SymbolCount { symbol = SymbolType.Diamond, count = 4 },
            new SymbolCount { symbol = SymbolType.Bar, count = 3 },
            new SymbolCount { symbol = SymbolType.Seven, count = 2 }
        };

        [SerializeField] private int[] starCountsByReel = { 3, 2, 3, 2, 3 };
        [SerializeField] private int[] wildCountsByReel = { 2, 3, 2, 3, 2 };

        public ReelStrip[] CreateReels(int? seed = null)
        {
            ValidateConfiguration();
            var random = seed.HasValue ? new Random(seed.Value) : new Random();
            var reels = new ReelStrip[SlotBoard.ReelCount];

            for (int reelIndex = 0; reelIndex < SlotBoard.ReelCount; reelIndex++)
            {
                var cells = new List<SymbolType>(ReelStrip.Length);
                foreach (SymbolCount entry in normalSymbolCounts)
                {
                    for (int i = 0; i < entry.count; i++)
                    {
                        cells.Add(entry.symbol);
                    }
                }

                for (int i = 0; i < starCountsByReel[reelIndex]; i++)
                {
                    cells.Add(SymbolType.Star);
                }

                for (int i = 0; i < wildCountsByReel[reelIndex]; i++)
                {
                    cells.Add(SymbolType.Wild);
                }

                Shuffle(cells, random);
                reels[reelIndex] = new ReelStrip(cells);
            }

            return reels;
        }

        public void AddSymbolsToEachReel(
            ReelStrip[] reels,
            SymbolType symbol,
            int countPerReel,
            Func<SymbolType, bool> canReplace = null,
            int? seed = null)
        {
            if (reels == null || reels.Length != SlotBoard.ReelCount)
            {
                throw new ArgumentException($"Exactly {SlotBoard.ReelCount} reels are required.", nameof(reels));
            }

            var random = seed.HasValue ? new Random(seed.Value) : new Random();
            foreach (ReelStrip reel in reels)
            {
                if (reel == null) throw new ArgumentException("Reel collection contains a null reel.", nameof(reels));
                reel.ReplaceSymbols(symbol, countPerReel, canReplace, random);
            }
        }

        private void ValidateConfiguration()
        {
            if (normalSymbolCounts == null)
            {
                throw new InvalidOperationException("Normal symbol counts are not configured.");
            }

            int normalTotal = 0;
            var symbols = new HashSet<SymbolType>();
            foreach (SymbolCount entry in normalSymbolCounts)
            {
                if (!ReelStrip.IsNormalSymbol(entry.symbol))
                {
                    throw new InvalidOperationException($"{entry.symbol} is not a normal symbol.");
                }

                if (entry.count < 0)
                {
                    throw new InvalidOperationException($"Count for {entry.symbol} cannot be negative.");
                }

                if (!symbols.Add(entry.symbol))
                {
                    throw new InvalidOperationException($"Normal symbol {entry.symbol} is configured more than once.");
                }

                normalTotal += entry.count;
            }

            if (normalTotal != 45)
            {
                throw new InvalidOperationException($"Normal symbols must total 45 cells per reel; found {normalTotal}.");
            }

            if (starCountsByReel == null || wildCountsByReel == null
                || starCountsByReel.Length != SlotBoard.ReelCount
                || wildCountsByReel.Length != SlotBoard.ReelCount)
            {
                throw new InvalidOperationException($"Special symbol counts must be configured for {SlotBoard.ReelCount} reels.");
            }

            for (int reelIndex = 0; reelIndex < SlotBoard.ReelCount; reelIndex++)
            {
                if (starCountsByReel[reelIndex] < 0 || wildCountsByReel[reelIndex] < 0
                    || normalTotal + starCountsByReel[reelIndex] + wildCountsByReel[reelIndex] != ReelStrip.Length)
                {
                    throw new InvalidOperationException($"Symbol counts for reel {reelIndex} must total {ReelStrip.Length}.");
                }
            }
        }

        private static void Shuffle<T>(IList<T> items, Random random)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int selected = random.Next(i + 1);
                T value = items[i];
                items[i] = items[selected];
                items[selected] = value;
            }
        }
    }
}
