using NUnit.Framework;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Tests.EditMode
{
    public class GameProgressionTests
    {
        private GameProgressionSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<GameProgressionSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void Constructor_StartsAt1000CoinsLevel1AndOneSP()
        {
            var progression = new GameProgression(_settings);

            Assert.That(progression.Coins, Is.EqualTo(1000));
            Assert.That(progression.Level, Is.EqualTo(1));
            Assert.That(progression.SkillPoints, Is.EqualTo(1));
        }

        [Test]
        public void TryPlaceBet_DeductsOnly10CoinMultiples()
        {
            var progression = new GameProgression(_settings);

            Assert.Throws<System.ArgumentOutOfRangeException>(() => progression.TryPlaceBet(15));
            Assert.That(progression.TryPlaceBet(10), Is.True);
            Assert.That(progression.Coins, Is.EqualTo(990));
        }

        [Test]
        public void CompleteSpin_GrantsExperienceAndReachesLevel2AtTenUnits()
        {
            var progression = new GameProgression(_settings);

            for (int i = 0; i < 10; i++)
            {
                Assert.That(progression.TryPlaceBet(10), Is.True);
                progression.CompleteSpin(0);
            }

            Assert.That(progression.Level, Is.EqualTo(2));
            Assert.That(progression.Experience, Is.Zero);
        }

        [Test]
        public void CompleteSpin_GrantsSPAtPayoutThreshold()
        {
            var progression = new GameProgression(_settings);
            progression.TryPlaceBet(10);

            progression.CompleteSpin(200);

            Assert.That(progression.SkillPoints, Is.EqualTo(3));
        }

        [Test]
        public void CompleteSpin_ClearsStageAtCoinGoal()
        {
            var progression = new GameProgression(_settings);
            progression.TryPlaceBet(10);

            progression.CompleteSpin(2000);

            Assert.That(progression.State, Is.EqualTo(GameProgressState.StageCleared));
            Assert.That(progression.Coins, Is.EqualTo(2990));
        }

        [Test]
        public void MoveToNextStage_ResetsCoinsAndCarriesThirtyPercentOfEarnedSP()
        {
            var progression = new GameProgression(_settings);
            progression.TryPlaceBet(10);
            progression.CompleteSpin(200);
            progression.TryPlaceBet(10);
            progression.CompleteSpin(2000);

            progression.MoveToNextStage();

            Assert.That(progression.StageNumber, Is.EqualTo(2));
            Assert.That(progression.Coins, Is.EqualTo(1000));
            Assert.That(progression.SkillPoints, Is.EqualTo(1));
            Assert.That(progression.State, Is.EqualTo(GameProgressState.InProgress));
        }

        [Test]
        public void CompleteSpin_ReachesGameOverBelowTenCoinsWithoutFreeSpins()
        {
            var progression = new GameProgression(_settings);

            Assert.That(progression.TryPlaceBet(1010), Is.False);
            progression.TryPlaceBet(990);
            progression.CompleteSpin(0);

            Assert.That(progression.Coins, Is.EqualTo(10));
            Assert.That(progression.State, Is.EqualTo(GameProgressState.InProgress));

            progression.TryPlaceBet(10);
            progression.CompleteSpin(0);
            Assert.That(progression.State, Is.EqualTo(GameProgressState.GameOver));
        }
    }
}
