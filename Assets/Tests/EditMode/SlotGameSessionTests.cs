using NUnit.Framework;
using SlotGame.Core;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Tests.EditMode
{
    public class SlotGameSessionTests
    {
        private PayoutTable _payoutTable;
        private GameProgressionSettings _progressionSettings;

        [SetUp]
        public void SetUp()
        {
            _payoutTable = ScriptableObject.CreateInstance<PayoutTable>();
            _progressionSettings = ScriptableObject.CreateInstance<GameProgressionSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_payoutTable);
            Object.DestroyImmediate(_progressionSettings);
        }

        [Test]
        public void TrySpinPaid_DeductsBetPaysOutAndAwardsFreeSpins()
        {
            var session = CreateAllStarSession();

            SpinAttempt attempt = session.TrySpinPaid(10);

            Assert.That(attempt.Succeeded, Is.True);
            Assert.That(attempt.Result.IsFreeSpin, Is.False);
            Assert.That(attempt.Result.PayoutCoins, Is.EqualTo(200));
            Assert.That(attempt.Result.FreeSpinsAwarded, Is.EqualTo(8));
            Assert.That(attempt.Result.FreeSpinsRemaining, Is.EqualTo(8));
            Assert.That(session.Progression.Coins, Is.EqualTo(1190));
            Assert.That(session.Progression.FreeSpins, Is.EqualTo(8));
        }

        [Test]
        public void TrySpinPaid_RejectsInsufficientCoinsWithoutChangingProgress()
        {
            var session = CreateAllStarSession();

            SpinAttempt attempt = session.TrySpinPaid(1010);

            Assert.That(attempt.Succeeded, Is.False);
            Assert.That(attempt.RejectionReason, Is.EqualTo(SpinRejectionReason.InsufficientCoins));
            Assert.That(session.Progression.Coins, Is.EqualTo(1000));
        }

        [Test]
        public void TrySpinFree_ConsumesOneFreeSpinAndDoesNotRetriggerFreeSpins()
        {
            var session = CreateAllStarSession();
            session.TrySpinPaid(10);
            SpinAttempt attempt = session.TrySpinFree();

            Assert.That(attempt.Succeeded, Is.True);
            Assert.That(attempt.Result.IsFreeSpin, Is.True);
            Assert.That(attempt.Result.FreeSpinsAwarded, Is.Zero);
            Assert.That(attempt.Result.FreeSpinsRemaining, Is.EqualTo(7));
            Assert.That(session.Progression.SkillPoints, Is.EqualTo(16));
        }

        [Test]
        public void TrySpinPaid_RequiresPendingFreeSpinsToBePlayedFirst()
        {
            var session = CreateAllStarSession();
            session.TrySpinPaid(10);

            SpinAttempt attempt = session.TrySpinPaid(10);

            Assert.That(attempt.Succeeded, Is.False);
            Assert.That(
                attempt.RejectionReason,
                Is.EqualTo(SpinRejectionReason.FreeSpinsMustBePlayedFirst));
        }

        [Test]
        public void TrySpinFree_CompletesStageOnlyAfterAllAwardedFreeSpinsArePlayed()
        {
            var session = CreateAllStarSession();
            session.PayoutModifier = (hit, payout) => payout + 1000;
            session.TrySpinPaid(10);

            Assert.That(session.Progression.State, Is.EqualTo(GameProgressState.InProgress));

            session.PayoutModifier = (hit, payout) => 0;
            for (int i = 0; i < 8; i++)
            {
                session.TrySpinFree();
            }

            Assert.That(session.Progression.FreeSpins, Is.Zero);
            Assert.That(session.Progression.State, Is.EqualTo(GameProgressState.StageCleared));
        }

        private SlotGameSession CreateAllStarSession()
        {
            var reels = new ReelStrip[SlotBoard.ReelCount];
            for (int reelIndex = 0; reelIndex < SlotBoard.ReelCount; reelIndex++)
            {
                var cells = new List<SymbolType>(ReelStrip.Length);
                for (int cellIndex = 0; cellIndex < ReelStrip.Length; cellIndex++)
                {
                    cells.Add(SymbolType.Star);
                }

                reels[reelIndex] = new ReelStrip(cells);
            }

            return new SlotGameSession(reels, _payoutTable, _progressionSettings, 1234);
        }
    }
}
