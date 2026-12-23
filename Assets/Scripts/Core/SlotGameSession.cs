using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SlotGame.Core
{
    public enum SpinRejectionReason
    {
        None,
        InsufficientCoins,
        FreeSpinsMustBePlayedFirst,
        NoFreeSpinsAvailable
    }

    public sealed class SpinResult
    {
        private readonly SymbolType[,] _board;
        private readonly int[] _stopIndices;

        public long BetCoins { get; }
        public long PayoutCoins { get; }
        public bool IsFreeSpin { get; }
        public int StarCount { get; }
        public int FreeSpinsAwarded { get; }
        public int FreeSpinsRemaining { get; }
        public IReadOnlyList<WinHit> Hits { get; }

        internal SpinResult(
            long betCoins,
            long payoutCoins,
            bool isFreeSpin,
            int starCount,
            int freeSpinsAwarded,
            int freeSpinsRemaining,
            SymbolType[,] board,
            int[] stopIndices,
            IList<WinHit> hits)
        {
            BetCoins = betCoins;
            PayoutCoins = payoutCoins;
            IsFreeSpin = isFreeSpin;
            StarCount = starCount;
            FreeSpinsAwarded = freeSpinsAwarded;
            FreeSpinsRemaining = freeSpinsRemaining;
            _board = (SymbolType[,])board.Clone();
            _stopIndices = (int[])stopIndices.Clone();
            Hits = new ReadOnlyCollection<WinHit>(new List<WinHit>(hits));
        }

        public SymbolType GetSymbolAt(int row, int reel)
        {
            return _board[row, reel];
        }

        public int GetStopIndex(int reel)
        {
            return _stopIndices[reel];
        }
    }

    public sealed class SpinAttempt
    {
        public bool Succeeded => Result != null;
        public SpinRejectionReason RejectionReason { get; }
        public SpinResult Result { get; }

        internal SpinAttempt(SpinRejectionReason rejectionReason, SpinResult result)
        {
            RejectionReason = rejectionReason;
            Result = result;
        }
    }

    public sealed class SlotGameSession
    {
        private readonly PayoutTable _payoutTable;
        private readonly SlotBoard _board;
        private readonly PayoutEvaluator _payoutEvaluator = new PayoutEvaluator();
        private long _freeSpinBetCoins;

        public GameProgression Progression { get; }

        public Func<SymbolType, int, int, int> MultiplierModifier { get; set; }
        public Func<WinHit, long, long> PayoutModifier { get; set; }

        public SlotGameSession(
            SlotMachineConfig reelConfig,
            PayoutTable payoutTable,
            GameProgressionSettings progressionSettings,
            int? seed = null)
            : this(
                CreateReels(reelConfig, seed),
                payoutTable,
                progressionSettings,
                GetBoardSeed(seed))
        {
        }

        public SlotGameSession(
            ReelStrip[] reels,
            PayoutTable payoutTable,
            GameProgressionSettings progressionSettings,
            int? seed = null)
        {
            if (payoutTable == null) throw new ArgumentNullException(nameof(payoutTable));
            if (progressionSettings == null) throw new ArgumentNullException(nameof(progressionSettings));

            _payoutTable = payoutTable;
            _board = new SlotBoard(reels, seed);
            Progression = new GameProgression(progressionSettings);
        }

        public SpinAttempt TrySpinPaid(long betCoins)
        {
            if (Progression.FreeSpins > 0)
            {
                return new SpinAttempt(SpinRejectionReason.FreeSpinsMustBePlayedFirst, null);
            }

            if (Progression.State != GameProgressState.InProgress)
            {
                throw new InvalidOperationException($"Game cannot progress while in state {Progression.State}.");
            }

            if (betCoins < Progression.BetUnit || betCoins % Progression.BetUnit != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(betCoins), $"Bet must be a positive multiple of {Progression.BetUnit}.");
            }

            if (betCoins > Progression.Coins)
            {
                return new SpinAttempt(SpinRejectionReason.InsufficientCoins, null);
            }

            return new SpinAttempt(SpinRejectionReason.None, ResolveSpin(betCoins, false));
        }

        public SpinAttempt TrySpinFree()
        {
            if (Progression.FreeSpins <= 0)
            {
                return new SpinAttempt(SpinRejectionReason.NoFreeSpinsAvailable, null);
            }

            if (_freeSpinBetCoins <= 0)
            {
                throw new InvalidOperationException("The wager for the pending free spins is unavailable.");
            }

            if (Progression.State != GameProgressState.InProgress)
            {
                throw new InvalidOperationException($"Game cannot progress while in state {Progression.State}.");
            }

            return new SpinAttempt(SpinRejectionReason.None, ResolveSpin(_freeSpinBetCoins, true));
        }

        public void AddSymbolsToEachReel(
            SymbolType symbol,
            int countPerReel,
            Func<SymbolType, bool> canReplace = null,
            int? seed = null)
        {
            for (int reelIndex = 0; reelIndex < SlotBoard.ReelCount; reelIndex++)
            {
                _board.GetReel(reelIndex).ReplaceSymbols(
                    symbol,
                    countPerReel,
                    canReplace,
                    seed.HasValue ? new Random(unchecked(seed.Value + reelIndex)) : null);
            }
        }

        private SpinResult ResolveSpin(long betCoins, bool isFreeSpin)
        {
            _board.Spin();
            var context = new PayoutEvaluationContext
            {
                betCoins = betCoins,
                payoutTable = _payoutTable,
                isFreeSpin = isFreeSpin,
                multiplierModifier = MultiplierModifier,
                payoutModifier = PayoutModifier
            };

            var hits = _payoutEvaluator.Evaluate(_board.Grid, context);
            long payoutCoins = 0;
            int freeSpinsAwarded = 0;
            foreach (WinHit hit in hits)
            {
                payoutCoins = checked(payoutCoins + hit.payoutCoins);
                freeSpinsAwarded = checked(freeSpinsAwarded + hit.freeSpinsAwarded);
            }

            int starCount = CountStars(_board.Grid);
            if (isFreeSpin)
            {
                Progression.CompleteFreeSpin(payoutCoins, starCount);
                if (Progression.FreeSpins == 0)
                {
                    _freeSpinBetCoins = 0;
                }
            }
            else
            {
                if (!Progression.TryPlaceBet(betCoins))
                {
                    throw new InvalidOperationException("The bet became unavailable before the spin was committed.");
                }

                Progression.CompleteSpin(payoutCoins, freeSpinsAwarded);
                _freeSpinBetCoins = freeSpinsAwarded > 0 ? betCoins : 0;
            }

            return new SpinResult(
                betCoins,
                payoutCoins,
                isFreeSpin,
                starCount,
                freeSpinsAwarded,
                Progression.FreeSpins,
                _board.Grid,
                _board.LastStopIndices,
                hits);
        }

        private static int CountStars(SymbolType[,] grid)
        {
            int count = 0;
            for (int row = 0; row < SlotBoard.RowCount; row++)
            {
                for (int reel = 0; reel < SlotBoard.ReelCount; reel++)
                {
                    if (grid[row, reel] == SymbolType.Star) count++;
                }
            }

            return count;
        }

        private static ReelStrip[] CreateReels(SlotMachineConfig config, int? seed)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return config.CreateReels(seed);
        }

        private static int? GetBoardSeed(int? seed)
        {
            return seed.HasValue ? unchecked(seed.Value ^ 0x5F3759DF) : (int?)null;
        }
    }
}
