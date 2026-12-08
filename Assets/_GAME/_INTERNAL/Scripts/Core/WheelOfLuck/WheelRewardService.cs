using Core.Common.Data;
using Core.GlobalGameState;
using Core.Services.Analytics;
using UnityEngine;
using static Core.WheelOfLuck.WheelReward;

namespace Core.WheelOfLuck
{
    public sealed class WheelRewardService
    {
        private readonly WheelState _state;
        private readonly WheelConfig _config;
        private readonly WheelPersistence _persistence;
        private readonly PlayerState _playerState;

        public WheelRewardService(
            WheelState state,
            WheelConfig config,
            WheelPersistence persistence,
            PlayerState playerState)
        {
            _state = state;
            _config = config;
            _persistence = persistence;
            _playerState = playerState;
        }

        public GameResult Apply(WheelReward reward)
        {
            if (reward == null)
                return default;

            switch (reward.Type)
            {
                case WheelReward.RewardType.Coins:
                    return HandleGameResult(reward, reward.Amount);

                case WheelReward.RewardType.Gems:
                    return HandleGameResult(reward);
                
                case WheelReward.RewardType.Boost:
                    return HandleGameResult(reward);

                case WheelReward.RewardType.XP:
                    return HandleGameResult(reward);

                case WheelReward.RewardType.Nothing:
                    return HandleGameResult(reward);

                default:
                    Debug.LogError($"[Wheel] Unsupported reward type: {reward.Type}");
                    return default;
            }
        }

        private void ApplyRewardToPlayerByType(RewardType type, float amount, float baseXP)
        {
            switch (type)
            {
                case RewardType.Coins:
                    _playerState.EconomyService.AddCoinsByOtherIcnome(amount);
                    _playerState.BonusesService.AddExperienceByOtherAction(baseXP);
                    break;
                
                case RewardType.Gems:
                    _playerState.EconomyService.AddGemsByOtherIncome(amount);
                    _playerState.BonusesService.AddExperienceByOtherAction(baseXP);
                    break;
                
                case RewardType.Boost:
                    _playerState.PlayerRewardedBonusesService.ActiveTemporaryBonus();
                    _playerState.BonusesService.AddExperienceByOtherAction(baseXP);
                    break;

                case RewardType.XP:
                    _playerState.BonusesService.AddExperienceByOtherAction(amount + baseXP);
                    break;
            }
        }

        private float RecalculateRewardAmountAfterApplied(float baseAmount, float increaseRate) => baseAmount + (baseAmount * increaseRate);

        private GameResult HandleGameResult(
            WheelReward reward,
            float rewardCoins = 0f,
            bool? overrideIsWin = null)
        {
            if (string.IsNullOrWhiteSpace(_config.GameId))
            {
                Debug.LogWarning(
                    "[Wheel] GameId is empty. GameResult will use an empty game ID.");
            }

            bool isWin = overrideIsWin ?? reward.IsWin;

            GameResult result = new(
                isWin: isWin,
                rewardCoins: rewardCoins);

            ApplyRewardToPlayerByType(reward.Type, reward.Amount, reward.BaseXP);
            reward.Amount = RecalculateRewardAmountAfterApplied(reward.Amount, Random.Range(reward.MinIncreaseRate, reward.MaxIncreaseRate));

            if (reward.ReportAnalytics)
            {
                if (isWin)
                    AnalyticsService.Instance.ReportGameWin(_config.GameId);
                else
                    AnalyticsService.Instance.ReportGameLoss(_config.GameId);
            }

            return result;
        }
    }
}
