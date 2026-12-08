using Core.AdsSystem;
using Core.Enums;
using Core.GlobalGameState.Services;
using Core.SaveSystemBase;
using Core.SaveSystemBase.Data;

using Cysharp.Threading.Tasks;
using R3;
using SO.AdsConfigs;
using SO.PlayerConfigs;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using UnityEngine;
using Utils.CustomResourceLoader;

#if UNITY_WEBGL
using YG;
#endif

namespace Core.GlobalGameState
{
    public class PlayerState
    {
        private readonly string _playerSaveDataKey = "Player_Data";
        private readonly CompositeDisposable _disposables = new();
        private SystemLanguage _currentLanguage;
        private Func<SystemLanguage> _resolveCurrentLanguage;

        private CancellationTokenSource _lifetimeCts = new();

        private PlayerData _playerData;
        private readonly AutoSaveService _autoSaveService;
        private readonly PlayerRewardedBonusesService _rewardedBonusesService;
        private readonly AdsSystemContext _adsSystemContext;
        private readonly AudioSystemService _audioSystemService;
        private readonly SaveMigrationService _saveMigrationService;

        private PlayerEconomyService _playerEconomyService;
        private PlayerUpgradeService _playerUpgradeService;
        private PlayerBonusesService _playerBonusesService;
        private PlayerRewardsByLevelService _playerRewardsByLevelService;
        private PlayerOfflineIncomeCalculatorService _playerOfflineCalculator;
        private OfflineIncomeReceiveService _offlineIncomeReceiveService;
        private ShopState _shopState;

        private bool _isInitialized = false;

        private readonly SaveSystemContext _saveSystemContext;

        private readonly MainEconomyConfig _economyConfig;
        private readonly RewardsByLevelConfig _rewardsByLevelConfig;
        private readonly CyclicRewardsConfig _cyclicRewardsConfig;
        private readonly PlayerConfig _playerConfig;
        private readonly PlayerOfflineConfig _playerOfflineConfig;
        private readonly RewardAdsConfig _rewardedsAdsConfig;

        public PlayerEconomyService EconomyService => _playerEconomyService;
        public PlayerUpgradeService UpgradeService => _playerUpgradeService;
        public PlayerBonusesService BonusesService => _playerBonusesService;
        public PlayerRewardsByLevelService RewardsService => _playerRewardsByLevelService;
        public PlayerRewardedBonusesService PlayerRewardedBonusesService => _rewardedBonusesService;
        public PlayerOfflineIncomeCalculatorService PlayerOfflineCalculator => _playerOfflineCalculator;
        public OfflineIncomeReceiveService OfflineIncomeReceiveService => _offlineIncomeReceiveService;
        public ShopState ShopState => _shopState;
        public bool IsFirstLaunch => _playerData.IsFirstLaunch;
        public bool IsDebug => _playerConfig.IsDebug;

        public PlayerState(
            SaveSystemContext saveSystemContext,
            AdsSystemContext adsSystemContext,
            Func<SystemLanguage> resolveCurrentLanguage,
            AudioSystemService audioSystemService)
        {
#if UNITY_WEBGL
            YG2.onGetSDKData += HandleSDKData;
#endif
            _saveMigrationService = new();
            _saveSystemContext = saveSystemContext;
            _resolveCurrentLanguage = resolveCurrentLanguage ?? throw new ArgumentNullException(nameof(_resolveCurrentLanguage));
            _currentLanguage = _resolveCurrentLanguage();
            _audioSystemService = audioSystemService;

            _economyConfig = ResourceLoader.LoadOrThrow<MainEconomyConfig>("Configs/Economy/MainEconomyConfig");
            _playerConfig = ResourceLoader.LoadOrThrow<PlayerConfig>("Configs/Player/PlayerConfig");
            _rewardsByLevelConfig = ResourceLoader.LoadOrThrow<RewardsByLevelConfig>("Configs/Player/RewardsByLevelConfig");
            _cyclicRewardsConfig = ResourceLoader.LoadOrThrow<CyclicRewardsConfig>("Configs/Player/CyclicRewardsConfig");
            _playerOfflineConfig = ResourceLoader.LoadOrThrow<PlayerOfflineConfig>("Configs/Player/PlayerOfflineConfig");
            _rewardedsAdsConfig = ResourceLoader.LoadOrThrow<RewardAdsConfig>("Configs/Ads/RewardAdsConfig");

#if !UNITY_EDITOR
            _playerConfig.SetDebugState(false);
#endif

            var autoSaveToken = new CancellationTokenSource();
            _autoSaveService = new(_playerConfig.AutoSaveDelay, autoSaveToken);
            _autoSaveService.AutoSaveSignal.Subscribe(def => SavePlayerState()).AddTo(_disposables);

            _rewardedBonusesService = new(_rewardedsAdsConfig.InitTemporaryBonusDurationInMinutes);
            _adsSystemContext = adsSystemContext;
        }

        public async UniTask InitializeAsync()
        {
            if (_isInitialized)
                return;

            try
            {
#if UNITY_WEBGL
                var sdkReadyTask = UniTask.WaitUntil(() => YG2.isSDKEnabled)
                    .AttachExternalCancellation(_lifetimeCts.Token);
                var sdkTimeoutTask = UniTask.Delay(TimeSpan.FromSeconds(15))
                    .AttachExternalCancellation(_lifetimeCts.Token);
                var completedTaskIndex = await UniTask.WhenAny(sdkReadyTask, sdkTimeoutTask);

                if (completedTaskIndex == 1)
                    Debug.LogWarning("YG2 SDK initialization timeout (15s). Continue startup with current available data.");
#endif
#if UNITY_ANDROID
                await UniTask.Delay(TimeSpan.FromSeconds(1f));
#endif
                RefreshCurrentLanguage();
                bool hasSavedData = HasSavedData();
#if UNITY_EDITOR
                if (_playerConfig.IsDebug)
                {
                    _saveSystemContext.Delete(_playerSaveDataKey);
                    hasSavedData = false;
                }
#endif

                if (hasSavedData)
                    LoadPlayerState();
                else
                    CreateNewPlayerState();

                _isInitialized = true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        private void CreateNewPlayerState()
        {
            _playerData = new();

            _playerBonusesService = new(_playerConfig);
            _playerEconomyService = new(
                _economyConfig,
                _playerBonusesService.BonusStateChanged,
                _rewardedBonusesService,
                _playerConfig.BonusClickMultiplier,
                _rewardedsAdsConfig.Items.FirstOrDefault(item => item.Type == BonusItemType.TemporaryBonus).Amount);
            _playerUpgradeService = new(_playerEconomyService, _playerBonusesService);
            _playerRewardsByLevelService = new(
                _rewardsByLevelConfig,
                _cyclicRewardsConfig,
                _playerBonusesService.LevelChanged,
                _playerEconomyService);
            _playerOfflineCalculator = new(maxOfflineHours: _playerOfflineConfig.MaxOfflineHours);
            _offlineIncomeReceiveService = new(_playerEconomyService, _playerOfflineCalculator, _adsSystemContext, true);

            _shopState = new(_playerUpgradeService, _currentLanguage);

            _playerData.IsFirstLaunch = false;
        }

        public void StartAsyncOperations()
        {
            _playerEconomyService.StartAsyncTasks();
            _playerBonusesService.StartAsyncDecreaseTask();
            _autoSaveService.AsyncAutoSave().Forget();
        }

        private void LoadPlayerState()
        {
            _playerData = _saveSystemContext.Load(_playerSaveDataKey);

            if (_playerData == null)
            {
                CreateNewPlayerState();
                return;
            }

            _saveMigrationService.MigrateLoadedPlayerData(_playerData);

            _playerBonusesService = new(_playerConfig, _playerData);
            _playerEconomyService = new(
                _economyConfig,
                _playerBonusesService.BonusStateChanged,
                _rewardedBonusesService,
                _playerConfig.BonusClickMultiplier,
                _rewardedsAdsConfig.Items.FirstOrDefault(item => item.Type == BonusItemType.TemporaryBonus).Amount,
                _playerData);
            _playerUpgradeService = new(_playerEconomyService, _playerBonusesService);
            _playerRewardsByLevelService = new(_rewardsByLevelConfig,
                _cyclicRewardsConfig,
                _playerBonusesService.LevelChanged,
                _playerEconomyService,
                _playerData);
            _shopState = new(_playerUpgradeService, _currentLanguage);
            _playerOfflineCalculator = new(_playerOfflineConfig.MaxOfflineHours, _playerData.LastOnlineTime);
            _offlineIncomeReceiveService = new(_playerEconomyService, _playerOfflineCalculator, _adsSystemContext);

            _shopState.Restore(_playerData.ShopsData);
            _offlineIncomeReceiveService.PrepareOfflineIncome();
        }

        private void SavePlayerState()
        {
            PlayerData playerData = new()
            {
                SaveVersion = PlayerData.CurrentSaveVersion,

                Coins = _playerEconomyService.CoinsWallet.Amount,
                Gems = _playerEconomyService.GemsWallet.Amount,

                PlayerClickAmount = _playerEconomyService.PlayerClickAmount,
                PassiveIncomeAmount = _playerEconomyService.PassiveIncomeAmount,

                TrippleClickChance = _playerEconomyService.TripleClickChance,

                Level = _playerBonusesService.Level,
                CurrentExp = _playerBonusesService.CurrentExp,

                GainedExpPerClick = _playerBonusesService.GainedExpPerClick,
                ExpToLevelUp = _playerBonusesService.ExpToLevelUp,

#if UNITY_WEBGL
                LastOnlineTime = YG2.ServerTime(),
#elif UNITY_ANDROID
                LastOnlineTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
#endif

                ShopsData = CreateShopsData(),
                ReceivedRewards = CreateRewardsData(),
                CyclicRewards = CreateCyclicRewardsData()
            };

            _saveSystemContext.Save(playerData, _playerSaveDataKey);
        }

        private void RefreshCurrentLanguage() => _currentLanguage = _resolveCurrentLanguage();

        private bool HasSavedData()
        {
#if UNITY_WEBGL
            string jsonData = YG2.saves?.JsonData;
            return !string.IsNullOrEmpty(jsonData);
#else
            return PlayerPrefs.HasKey(_playerSaveDataKey);
#endif
        }

        private List<RewardData> CreateRewardsData()
        {
            List<RewardData> receivedRewardsData = new();

            foreach (var reward in _playerRewardsByLevelService.RewardsDict.Values)
            {
                RewardData rewardData = new()
                {
                    ID = reward.RewardID,
                    RequiredLevel = reward.RewardRequiredLevel,
                    State = reward.RewardState,
                    Type = reward.RewardType,
                    Received = reward.IsReceived
                };
                receivedRewardsData.Add(rewardData);
            }

            return receivedRewardsData;
        }

        private List<RewardData> CreateCyclicRewardsData()
        {
            List<RewardData> cyclicRewardsData = new();

            foreach (var reward in _playerRewardsByLevelService.CyclicRewardsDict.Values)
            {
                RewardData rewardData = new()
                {
                    ID = reward.RewardID,
                    RequiredLevel= reward.RewardRequiredLevel,
                    Received = reward.IsReceived
                };
                cyclicRewardsData.Add(rewardData);
            }

            return cyclicRewardsData;
        }

        private List<ShopStateData> CreateShopsData() => _shopState.Capture();

#if UNITY_WEBGL
        private void HandleSDKData()
        {
        }
#endif

        public void StopAsyncTasks()
        {
            _playerEconomyService.StopAsyncTasks();
            _playerBonusesService.StopAsyncDecreaseTask();
        }

        public void Dispose()
        {
            SavePlayerState();
#if UNITY_WEBGL
            YG2.onGetSDKData -= HandleSDKData;
#endif
            _lifetimeCts.Cancel();
            _lifetimeCts.Dispose();
            _lifetimeCts = null;

            _disposables.Dispose();

            _playerEconomyService?.Dispose();
            _playerRewardsByLevelService?.Dispose();
            _shopState?.Dispose();
            _autoSaveService?.Dispose();
        }
    }
}