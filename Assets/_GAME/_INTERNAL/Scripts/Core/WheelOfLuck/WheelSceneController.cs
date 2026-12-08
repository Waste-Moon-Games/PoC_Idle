using System;
using System.Collections;
using Core.AdsSystem;
using Core.GlobalGameState;
using Core.GlobalGameState.Services;
using UnityEngine;

namespace Core.WheelOfLuck
{
    public class WheelSceneController : MonoBehaviour
    {
        [SerializeField] private WheelConfig _config;
        [SerializeField] private WheelView _view;

        [Header("Debug")]
        [SerializeField] private bool _isDebug;

        private WheelState _state;
        private WheelPersistence _persistence;
        private WheelRewardSelector _rewardSelector;
        private WheelRewardService _rewardService;

        private AdsSystemContext _adsSystemContext;

        private Coroutine _cooldownCoroutine;

        public event Action<WheelReward> OnSpinStarted;
        public event Action<WheelReward> OnSpinFinished;
        public event Action OnStateChanged;

        public WheelConfig Config => _config;
        public int GetFreeSpins() => _state?.FreeSpins ?? 0;

        public void Enter(PlayerState playerState, AdsSystemContext adsSystemContext)
        {
            if (_config == null)
            {
                Debug.LogError("[Wheel] WheelConfig is not assigned.", this);
                enabled = false;
                return;
            }

            if (_view == null)
            {
                Debug.LogError("[Wheel] WheelView is not assigned.", this);
                enabled = false;
                return;
            }

            _state = new WheelState();
            _persistence = new WheelPersistence(_config.StateId);
            _rewardSelector = new WheelRewardSelector();
            _rewardService = new WheelRewardService(
                _state,
                _config,
                _persistence,
                playerState);

            _persistence.Load(_state, _config);
            if(playerState.IsDebug)
                _persistence.Reset(_state, _config);

            float coinsRewardAmount = 
                playerState.EconomyService.CoinsWallet.Amount + 
                (playerState.EconomyService.CoinsWallet.Amount * UnityEngine.Random.Range(_config.MinIncreaseRate, _config.MaxIncreaseRate));
            float gemsRewardAmount = 
                playerState.EconomyService.GemsWallet.Amount + 
                (playerState.EconomyService.GemsWallet.Amount * UnityEngine.Random.Range(_config.MinIncreaseRate, _config.MaxIncreaseRate));
            float expRewardAmount = 
                playerState.BonusesService.CurrentExp + 
                (playerState.BonusesService.ExpToLevelUp * UnityEngine.Random.Range(_config.MinIncreaseRate, _config.MaxIncreaseRate));

            if(coinsRewardAmount <= 0)
                coinsRewardAmount = UnityEngine.Random.Range(1500, 10000);

            _view.Enter(coinsRewardAmount, gemsRewardAmount, expRewardAmount);
            _view.ApplyIncreaseRatesToRewards(_config.MinIncreaseRate, _config.MaxIncreaseRate);

            TryAutoGrantFreeSpin();
            RefreshView();

            _view.OnSpinClicked += HandleSpinClicked;
            _view.OnWatchAdClicked += HandleWatchAdClicked;

            _adsSystemContext = adsSystemContext;
        }

        public void Initialize()
        {
            StartCooldownUpdater();
        }

        public void Exit()
        {
            if (_view != null)
            {
                _view.OnSpinClicked -= HandleSpinClicked;
                _view.OnWatchAdClicked -= HandleWatchAdClicked;
            }

            StopCooldownUpdater();
        }

        private void OnDisable()
        {
            _view?.SetPulse(false);
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (_isDebug && Input.GetKeyDown(KeyCode.R))
                ResetStateForDebug();
#endif
        }

        public bool IsAvailable()
        {
            return !_config.HasCooldown ||
                   DateTimeOffset.UtcNow >= _state.NextAvailableUtc;
        }

        public TimeSpan GetRemainingCooldown()
        {
            if (!_config.HasCooldown || IsAvailable())
                return TimeSpan.Zero;

            return _state.NextAvailableUtc - DateTimeOffset.UtcNow;
        }

        public bool CanSpin()
        {
            if (_state == null || _view == null)
                return false;
                
            if (_state.IsSpinning)
                return false;
            
            if(_state.PendingReward != null)
                return false;

            if (_state.FreeSpins <= 0)
                return false;

            if (!IsAvailable())
                return false;

            if (_view.RewardViews == null || _view.RewardViews.Count == 0)
                return false;

            return true;
        }

        public bool CanWatchAd()
        {
            if(_state.PendingReward == null)
                return false;

            return true;
        }

        /// <summary>
        /// Starts a regular free spin.
        /// </summary>
        public void PrepareAndStartSpin()
        {
            if (!CanSpin())
            {
                Debug.LogWarning("[Wheel] Cannot start spin. Check CanSpin().");
                return;
            }

            if (!TrySpendEnergy())
                return;

            int targetIndex = _rewardSelector.SelectIndex(_view.RewardViews);

            if (targetIndex < 0)
            {
                Debug.LogError("[Wheel] Failed to select reward.");
                return;
            }

            WheelReward reward = _view.RewardViews[targetIndex].Reward;

            _state.PendingReward = reward;
            _state.IsSpinning = true;

            OnSpinStarted?.Invoke(reward);

            _view.SetSpinInteractable(false, true);
            _view.SetWatchAdInteractable(false, true);
            _view.SetPulse(false);

            _view.SpinTo(
                targetIndex,
                _config.SpinDuration,
                _config.MinFullRotations,
                () => FinishSpin());
        }

        /// <summary>
        /// Claims the reward selected by the latest completed spin.
        /// </summary>
        public void ClaimWithoutAd()
        {
            if (_state.PendingReward == null)
            {
                Debug.LogWarning("[Wheel] There is no pending reward to claim.");
                return;
            }

            WheelReward reward = _state.PendingReward;

            _rewardService.Apply(reward);
            UpdateButtonStates(canSpin: CanSpin(), canWatchAd: CanWatchAd());

            _state.PendingReward = null;

            RefreshView();
            OnStateChanged?.Invoke();
        }

        /// <summary>
        /// CLaims the reward selected by the latest completed spin.
        /// </summary>
        public void ClaimWithAd()
        {
            if(_state.PendingReward == null)
            {
                Debug.LogWarning("[Wheel] There is no pending reward to claim.");
                return;
            }

            bool wasRewarded = false;
            WheelReward reward = _state.PendingReward;

            _adsSystemContext.ShowRewarded(
                AdType.Claim_Wheel_Of_Luck_Pending_Reward_Rewarded,
                onRewardCallback: () =>
                {
                    wasRewarded = true;

                    _rewardService.Apply(reward);
                    _state.PendingReward = null;
                },
                onDismissedCallback: () =>
                {
                    if (!wasRewarded)
                        Debug.Log("[Wheel] Rewarded ad ended without reward. Keeping pending reward.");

                    UpdateButtonStates(CanSpin(), CanWatchAd());
                    ClaimWithoutAd();

                    OnStateChanged?.Invoke();
                });

            RefreshView();
            OnStateChanged?.Invoke();
            Debug.Log($"[Wheel] Claim With Ad method invoked");
        }

        private void HandleSpinClicked()
        {
            PrepareAndStartSpin();
            _state.FreeSpins = Mathf.Max(0, _state.FreeSpins - 1);
        }

        private void HandleWatchAdClicked()
        {
#if UNITY_EDITOR
            FallbackClaimWithAd();
#elif !UNITY_EDITOR
            if (_adsSystemContext != null && CanWatchAd())
                ClaimWithAd();
            else
                FallbackClaimWithAd();
#endif
        }

        private void FallbackClaimWithAd()
        {
            ClaimWithoutAd();
            UpdateButtonStates(CanSpin(), false);

            Debug.Log("[Wheel] Fallback reward claim");
        }

        private void FinishSpin()
        {
            _state.IsSpinning = false;

            if (_config.HasCooldown && _state.FreeSpins == 0)
                _state.NextAvailableUtc = DateTimeOffset.UtcNow + _config.Cooldown;

            _persistence.Save(_state);

            WheelReward reward = _state.PendingReward;

            Debug.Log($"[Wheel] Spin finished. Reward: {reward}");

            RefreshView();

            OnSpinFinished?.Invoke(reward);
            OnStateChanged?.Invoke();

            if (reward != null && reward.Type == WheelReward.RewardType.Nothing)
            {
                ClaimWithoutAd();
                UpdateButtonStates(CanSpin(), CanWatchAd());
            }
            else if(reward != null)
                UpdateButtonStates(CanSpin(), CanWatchAd());
        }

        private void UpdateButtonStates(bool canSpin, bool canWatchAd)
        {
            if (_view == null || _state == null)
                return;

            _view.SetSpinInteractable(canSpin, true);
            _view.SetWatchAdInteractable(canWatchAd, true);
            _view.SetPulse(canSpin);
        }

        private bool TrySpendEnergy()
        {
            if (!_config.RequiresEnergy)
                return true;

            Debug.LogWarning(
                $"[Wheel] Not enough energy. Required: {_config.EnergyCost}");

            return false;
        }

        private void TryAutoGrantFreeSpin()
        {
            if (!_config.AutoGrantFreeSpinWhenAvailable)
                return;

            if (!_config.HasCooldown)
                return;

            if (!IsAvailable() || _state.FreeSpins > 0)
                return;

            _state.FreeSpins = _config.InitialFreeSpins;
            _state.NextAvailableUtc = DateTimeOffset.MinValue;

            _persistence.Save(_state);
        }

        private void RefreshView()
        {
            if (_view == null || _state == null)
                return;

            _view.SetFreeSpins(_state.FreeSpins);
            _view.SetCooldown(GetRemainingCooldown());

            bool canSpin = CanSpin();

            _view.SetSpinInteractable(canSpin);
            _view.SetPulse(canSpin);
            _view.RefreshRewardsVisual();
        }

        private void StartCooldownUpdater()
        {
            StopCooldownUpdater();
            _cooldownCoroutine = StartCoroutine(CooldownRoutine());
        }

        private void StopCooldownUpdater()
        {
            if (_cooldownCoroutine == null || this == null)
                return;

            StopCoroutine(_cooldownCoroutine);
            _cooldownCoroutine = null;
        }

        private IEnumerator CooldownRoutine()
        {
            while (true)
            {
                if (_state != null)
                {
                    _view.SetCooldown(GetRemainingCooldown());

                    if (!_state.IsSpinning &&
                        _config.HasCooldown &&
                        IsAvailable() &&
                        _state.FreeSpins > 0)
                    {
                        _view.SetSpinInteractable(CanSpin());
                        _view.SetPulse(CanSpin());
                    }
                }

                yield return new WaitForSeconds(1f);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("DEBUG: Reset Wheel State")]
        private void ResetStateForDebug()
        {
            _persistence.Reset(_state, _config);
            RefreshView();
            OnStateChanged?.Invoke();

            Debug.Log("[Wheel] DEBUG: state reset.");
        }
#endif
    }
}