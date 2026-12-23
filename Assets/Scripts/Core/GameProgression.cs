using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Core
{
    public enum GameProgressState
    {
        InProgress,
        StageCleared,
        GameOver
    }

    [Serializable]
    public struct PayoutSkillPointReward
    {
        public int minimumMultiplier;
        public int skillPoints;
    }

    [CreateAssetMenu(fileName = "GameProgressionSettings", menuName = "SlotGame/Progression Settings")]
    public class GameProgressionSettings : ScriptableObject
    {
        [SerializeField] private long startingCoins = 1000;
        [SerializeField] private int betUnit = 10;
        [SerializeField] private long defeatCoinThreshold = 10;
        [SerializeField] private int startingLevel = 1;
        [SerializeField] private int startingSkillPoints = 1;
        [SerializeField] private int experiencePerBetUnit = 1;
        [SerializeField] private int firstLevelExperienceRequirement = 10;
        [SerializeField] private int experienceRequirementIncreasePerLevel = 5;
        [SerializeField] private int skillPointsPerLevel = 1;
        [SerializeField] private int stageSkillPointCarryPercent = 30;
        [SerializeField] private int endlessStageGoalMultiplierPercent = 150;
        [SerializeField] private List<long> stageCoinGoals = new List<long>
        {
            2000, 3000, 4500, 6750, 10125
        };
        [SerializeField] private List<PayoutSkillPointReward> payoutSkillPointRewards =
            new List<PayoutSkillPointReward>
            {
                new PayoutSkillPointReward { minimumMultiplier = 10, skillPoints = 1 },
                new PayoutSkillPointReward { minimumMultiplier = 20, skillPoints = 2 },
                new PayoutSkillPointReward { minimumMultiplier = 30, skillPoints = 3 }
            };
        [SerializeField] private int freeSpinStarSkillPointsPerStarAboveTwo = 1;

        public long StartingCoins => startingCoins;
        public int BetUnit => betUnit;
        public long DefeatCoinThreshold => defeatCoinThreshold;
        public int StartingLevel => startingLevel;
        public int StartingSkillPoints => startingSkillPoints;
        public int ExperiencePerBetUnit => experiencePerBetUnit;
        public int SkillPointsPerLevel => skillPointsPerLevel;
        public decimal StageSkillPointCarryRate => stageSkillPointCarryPercent / 100m;

        public decimal GetExperienceRequirement(int currentLevel)
        {
            ValidateConfiguration();
            if (currentLevel < startingLevel) throw new ArgumentOutOfRangeException(nameof(currentLevel));
            return (decimal)firstLevelExperienceRequirement
                + (decimal)(currentLevel - startingLevel) * experienceRequirementIncreasePerLevel;
        }

        public long GetStageCoinGoal(int stageNumber)
        {
            ValidateConfiguration();
            if (stageNumber < 1) throw new ArgumentOutOfRangeException(nameof(stageNumber));
            if (stageNumber <= stageCoinGoals.Count)
            {
                return stageCoinGoals[stageNumber - 1];
            }

            decimal goal = stageCoinGoals[stageCoinGoals.Count - 1];
            for (int stage = stageCoinGoals.Count + 1; stage <= stageNumber; stage++)
            {
                goal = decimal.Ceiling(goal * endlessStageGoalMultiplierPercent / 100m);
                if (goal > long.MaxValue)
                {
                    throw new OverflowException($"Coin goal for stage {stageNumber} exceeds the supported range.");
                }
            }

            return (long)goal;
        }

        public int GetPayoutSkillPointReward(long payoutCoins, long betCoins)
        {
            if (payoutCoins < 0) throw new ArgumentOutOfRangeException(nameof(payoutCoins));
            if (betCoins <= 0) throw new ArgumentOutOfRangeException(nameof(betCoins));
            ValidateConfiguration();

            decimal multiplier = (decimal)payoutCoins / betCoins;
            int reward = 0;
            int highestQualifiedThreshold = -1;
            foreach (PayoutSkillPointReward entry in payoutSkillPointRewards)
            {
                if (entry.minimumMultiplier <= multiplier
                    && entry.minimumMultiplier >= highestQualifiedThreshold)
                {
                    highestQualifiedThreshold = entry.minimumMultiplier;
                    reward = entry.skillPoints;
                }
            }

            return reward;
        }

        public int GetFreeSpinStarSkillPoints(int starCount)
        {
            if (starCount < 0) throw new ArgumentOutOfRangeException(nameof(starCount));
            return checked(Math.Max(0, starCount - 2) * freeSpinStarSkillPointsPerStarAboveTwo);
        }

        public void ValidateConfiguration()
        {
            if (startingCoins < 0) throw new InvalidOperationException("Starting coins cannot be negative.");
            if (betUnit <= 0) throw new InvalidOperationException("Bet unit must be positive.");
            if (defeatCoinThreshold < 0) throw new InvalidOperationException("Defeat coin threshold cannot be negative.");
            if (startingLevel < 1) throw new InvalidOperationException("Starting level must be at least one.");
            if (startingSkillPoints < 0 || skillPointsPerLevel < 0)
                throw new InvalidOperationException("Skill point values cannot be negative.");
            if (experiencePerBetUnit < 0 || firstLevelExperienceRequirement <= 0
                || experienceRequirementIncreasePerLevel < 0)
                throw new InvalidOperationException("Experience settings are invalid.");
            if (stageSkillPointCarryPercent < 0 || stageSkillPointCarryPercent > 100)
                throw new InvalidOperationException("Stage SP carry rate must be between zero and 100 percent.");
            if (endlessStageGoalMultiplierPercent < 100)
                throw new InvalidOperationException("Endless stage goal multiplier must be at least 100 percent.");
            if (stageCoinGoals == null || stageCoinGoals.Count == 0)
                throw new InvalidOperationException("At least one stage coin goal must be configured.");

            long previousGoal = 0;
            foreach (long goal in stageCoinGoals)
            {
                if (goal <= previousGoal)
                    throw new InvalidOperationException("Stage coin goals must be positive and strictly increasing.");
                previousGoal = goal;
            }

            if (payoutSkillPointRewards == null)
                throw new InvalidOperationException("Payout SP rewards are not configured.");
            foreach (PayoutSkillPointReward reward in payoutSkillPointRewards)
            {
                if (reward.minimumMultiplier < 0 || reward.skillPoints < 0)
                    throw new InvalidOperationException("Payout SP rewards cannot be negative.");
            }

            if (freeSpinStarSkillPointsPerStarAboveTwo < 0)
                throw new InvalidOperationException("Free-spin star SP reward cannot be negative.");
        }
    }

    public class GameProgression
    {
        private readonly GameProgressionSettings _settings;
        private long _pendingBet;
        private long _skillPointsEarnedThisStage;

        public long Coins { get; private set; }
        public int Level { get; private set; }
        public decimal Experience { get; private set; }
        public int SkillPoints { get; private set; }
        public int BetUnit => _settings.BetUnit;
        public int FreeSpins { get; private set; }
        public int StageNumber { get; private set; }
        public GameProgressState State { get; private set; }
        public long StageCoinGoal => _settings.GetStageCoinGoal(StageNumber);

        public GameProgression(GameProgressionSettings settings)
        {
            _settings = settings != null
                ? settings
                : throw new ArgumentNullException(nameof(settings));
            settings.ValidateConfiguration();

            Coins = settings.StartingCoins;
            Level = settings.StartingLevel;
            SkillPoints = settings.StartingSkillPoints;
            StageNumber = 1;
            State = GameProgressState.InProgress;
        }

        public bool TryPlaceBet(long betCoins)
        {
            EnsureCanProgress();
            if (_pendingBet != 0) throw new InvalidOperationException("A bet is already awaiting its spin result.");
            if (betCoins < _settings.BetUnit || betCoins % _settings.BetUnit != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(betCoins), $"Bet must be a positive multiple of {_settings.BetUnit}.");
            }

            if (betCoins > Coins) return false;
            Coins -= betCoins;
            _pendingBet = betCoins;
            return true;
        }

        public void CompleteSpin(long payoutCoins, int freeSpinsAwarded = 0)
        {
            if (_pendingBet == 0) throw new InvalidOperationException("There is no pending paid spin.");
            if (payoutCoins < 0) throw new ArgumentOutOfRangeException(nameof(payoutCoins));
            if (freeSpinsAwarded < 0) throw new ArgumentOutOfRangeException(nameof(freeSpinsAwarded));

            long bet = _pendingBet;
            decimal experienceGained = (decimal)bet / _settings.BetUnit * _settings.ExperiencePerBetUnit;
            int payoutSkillPoints = _settings.GetPayoutSkillPointReward(payoutCoins, bet);
            Coins = checked(Coins + payoutCoins);
            FreeSpins = checked(FreeSpins + freeSpinsAwarded);
            AddSkillPoints(payoutSkillPoints);
            AddExperience(experienceGained);
            _pendingBet = 0;
            UpdateState();
        }

        public void CompleteFreeSpin(long payoutCoins, int starCount)
        {
            EnsureCanProgress();
            if (_pendingBet != 0) throw new InvalidOperationException("A paid spin is awaiting its result.");
            if (FreeSpins <= 0) throw new InvalidOperationException("There are no free spins remaining.");
            if (payoutCoins < 0) throw new ArgumentOutOfRangeException(nameof(payoutCoins));
            if (starCount < 0) throw new ArgumentOutOfRangeException(nameof(starCount));

            int starSkillPoints = _settings.GetFreeSpinStarSkillPoints(starCount);
            long updatedCoins = checked(Coins + payoutCoins);
            FreeSpins--;
            Coins = updatedCoins;
            AddSkillPoints(starSkillPoints);
            UpdateState();
        }

        public bool SpendSkillPoints(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            EnsureCanProgress();
            if (amount > SkillPoints) return false;
            SkillPoints -= amount;
            return true;
        }

        public void ContinueStage()
        {
            if (State != GameProgressState.StageCleared)
                throw new InvalidOperationException("The current stage has not been cleared.");

            State = GameProgressState.InProgress;
        }

        public void MoveToNextStage()
        {
            if (State != GameProgressState.StageCleared)
                throw new InvalidOperationException("The current stage has not been cleared.");

            decimal carry = decimal.Floor(_skillPointsEarnedThisStage * _settings.StageSkillPointCarryRate);
            int carriedSkillPoints = (int)Math.Min(SkillPoints, carry);
            StageNumber = checked(StageNumber + 1);
            Coins = _settings.StartingCoins;
            SkillPoints = carriedSkillPoints;
            FreeSpins = 0;
            _skillPointsEarnedThisStage = 0;
            State = GameProgressState.InProgress;
        }

        private void AddExperience(decimal amount)
        {
            Experience += amount;
            while (Experience >= _settings.GetExperienceRequirement(Level))
            {
                Experience -= _settings.GetExperienceRequirement(Level);
                Level = checked(Level + 1);
                AddSkillPoints(_settings.SkillPointsPerLevel);
            }
        }

        private void AddSkillPoints(int amount)
        {
            SkillPoints = checked(SkillPoints + amount);
            _skillPointsEarnedThisStage = checked(_skillPointsEarnedThisStage + amount);
        }

        private void UpdateState()
        {
            if (FreeSpins > 0)
            {
                State = GameProgressState.InProgress;
            }
            else if (Coins < _settings.DefeatCoinThreshold)
            {
                State = GameProgressState.GameOver;
            }
            else if (Coins >= StageCoinGoal)
            {
                State = GameProgressState.StageCleared;
            }
            else
            {
                State = GameProgressState.InProgress;
            }
        }

        private void EnsureCanProgress()
        {
            if (State != GameProgressState.InProgress)
                throw new InvalidOperationException($"Game cannot progress while in state {State}.");
        }
    }
}
