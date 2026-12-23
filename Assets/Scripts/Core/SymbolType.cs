using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Core
{
    public enum SymbolType
    {
        Cherry = 0, // チェリー
        Lemon = 1,  // レモン
        Plum = 2,   // プラム
        Bell = 3,   // ベル
        Watermelon = 4, // スイカ
        Diamond = 5,    // ダイヤ
        Bar = 6,        // BAR
        Seven = 7,      // 7
        Star = 8,       // スター（スキャッター）
        Wild = 9        // ワイルド（通常絵柄のみ代用）
    }

    [Serializable]
    public struct SymbolMultiplierEntry
    {
        public SymbolType symbol;
        public int match3Multiplier;
        public int match4Multiplier;
        public int match5Multiplier;

        public int GetMultiplier(int count, Func<SymbolType, int, int, int> modifier = null)
        {
            int baseMult = count switch
            {
                5 => match5Multiplier,
                4 => match4Multiplier,
                3 => match3Multiplier,
                _ => 0
            };

            return modifier != null ? modifier(symbol, count, baseMult) : baseMult;
        }
    }

    [CreateAssetMenu(fileName = "PayoutTable", menuName = "SlotGame/Payout Table")]
    public class PayoutTable : ScriptableObject
    {
        [SerializeField] private List<SymbolMultiplierEntry> entries = new List<SymbolMultiplierEntry>();

        private Dictionary<SymbolType, SymbolMultiplierEntry> _lookup;

        private void OnEnable()
        {
            EnsureDefaultEntries();
            RebuildLookup();
        }

        private void EnsureDefaultEntries()
        {
            if (entries == null)
            {
                entries = new List<SymbolMultiplierEntry>();
            }

            if (entries.Count != 0)
            {
                return;
            }

            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Cherry, match3Multiplier = 2, match4Multiplier = 4, match5Multiplier = 8 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Lemon, match3Multiplier = 2, match4Multiplier = 5, match5Multiplier = 10 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Plum, match3Multiplier = 3, match4Multiplier = 6, match5Multiplier = 12 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Bell, match3Multiplier = 4, match4Multiplier = 8, match5Multiplier = 16 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Watermelon, match3Multiplier = 5, match4Multiplier = 10, match5Multiplier = 20 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Diamond, match3Multiplier = 8, match4Multiplier = 16, match5Multiplier = 32 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Bar, match3Multiplier = 10, match4Multiplier = 20, match5Multiplier = 40 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Seven, match3Multiplier = 15, match4Multiplier = 30, match5Multiplier = 60 });
            entries.Add(new SymbolMultiplierEntry { symbol = SymbolType.Star, match3Multiplier = 5, match4Multiplier = 10, match5Multiplier = 20 });
        }

        public void RebuildLookup()
        {
            _lookup = new Dictionary<SymbolType, SymbolMultiplierEntry>();
            foreach (var entry in entries)
            {
                if (_lookup.ContainsKey(entry.symbol))
                {
                    throw new InvalidOperationException($"Payout table contains duplicate entry for {entry.symbol}.");
                }

                _lookup[entry.symbol] = entry;
            }
        }

        public int GetBaseMultiplier(SymbolType symbol, int count)
        {
            return GetMultiplier(symbol, count);
        }

        public int GetMultiplier(SymbolType symbol, int count, Func<SymbolType, int, int, int> modifier = null)
        {
            EnsureDefaultEntries();
            if (_lookup == null || _lookup.Count != entries.Count)
            {
                RebuildLookup();
            }

            if (!_lookup.TryGetValue(symbol, out var entry))
            {
                return 0;
            }

            int multiplier = entry.GetMultiplier(count);
            if (multiplier < 0)
            {
                throw new InvalidOperationException($"Payout multiplier for {symbol} cannot be negative.");
            }

            int adjustedMultiplier = modifier != null ? modifier(symbol, count, multiplier) : multiplier;
            if (adjustedMultiplier < 0)
            {
                throw new InvalidOperationException($"Modified payout multiplier for {symbol} cannot be negative.");
            }

            return adjustedMultiplier;
        }
    }
}