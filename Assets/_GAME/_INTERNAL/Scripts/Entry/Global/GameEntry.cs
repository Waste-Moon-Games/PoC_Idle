using Core.AdsSystem;
using Core.GlobalGameState;
using Core.MonoContainers;
using Core.SaveSystemBase;
using Core.AudioSystemCommon;
using Core.Services.Analytics;

using Cysharp.Threading.Tasks;

using SO.AdsConfigs;
using SO.AudioSystemConfigs;
using SO.GameConfigs;

using System;

using UI.Common;

using UnityEngine;
using Object = UnityEngine.Object;

using Utils.DI;
using Utils.SceneLoader;
using Utils.CustomResourceLoader;

using RuStore.Review;

using Io.AppMetrica;
using Io.AppMetrica.Push;

#if UNITY_WEBGL
using YG;
#endif

namespace Entry.Global
{
    public class GameEntry
    {
        private static GameEntry _instance;

        private readonly DIContainer _rootContainer = new();

        private readonly SceneNavigatorService _sceneNavigatorService;
        private readonly UILoadingView _loadingView;
        private readonly AnalyticsService _analyticsService;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoStart()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _instance = new GameEntry();

            RunAsync().Forget();
#if UNITY_ANDROID
            Application.quitting += HandleApplicationQuit;
#endif
        }

        private static async UniTaskVoid RunAsync()
        {
            try
            {
                await _instance.Run();
                await _instance.InitializeAnalyticsSDK();

                _instance._analyticsService.ReportGameStart();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"GameEntry failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private GameEntry()
        {
            var loadingScreenPrefab = ResourceLoader.LoadOrThrow<UILoadingView>("UI/Common/UILoadingView");
            var analyticsServicePrefab = ResourceLoader.LoadOrThrow<AnalyticsService>("Prefabs/Services/[ANALYTICS_SERVICE]");

            _loadingView = Object.Instantiate(loadingScreenPrefab);
            _analyticsService = Object.Instantiate(analyticsServicePrefab);

            RegisterGlobalServices();

            var scl = _rootContainer.Resolve<SceneLoaderService>();
            _sceneNavigatorService = new(scl, _rootContainer);
#if UNITY_ANDROID
            RuStoreReviewManager.Instance.Init();
#endif
        }

        private async UniTask InitializeAnalyticsSDK()
        {
            try
            {
                AppMetrica.Activate(new AppMetricaConfig("a78d406e-7b77-49b4-8c89-0e9c308c4982")
                {
                    FirstActivationAsUpdate = !IsFirstLaunch()
                });
                AppMetricaPush.Activate();
                Debug.Log($"[GlobalAction Bootstrap] AppMetrica initialized successfully");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GlobalAction Bootstrap] Failed to initialize AppMetrica: {ex.Message}");
            }
        }

        private bool IsFirstLaunch()
        {
            var playerService = _rootContainer.Resolve<GameWorldState>().PlayerState;

            if(playerService.IsFirstLaunch)
                return true;
            
            return false;
        }

        private void RegisterGlobalServices()
        {
            var adRatesConfig = ResourceLoader.LoadOrThrow<AdRatesConfig>("Configs/Ads/AdRatesConfig");
            var soundsLibrary = ResourceLoader.LoadOrThrow<SoundsCollectionConfig>("Configs/AudioSystem/SoundsCollectionConfig");
            var loadingConfig = ResourceLoader.LoadOrThrow<LoadingConfig>("Configs/Game/Loading/LoadingConfig");
            var rewardedAdsConfig = ResourceLoader.LoadOrThrow<RewardAdsConfig>("Configs/Ads/RewardAdsConfig");

            _rootContainer.RegisterInstance(_loadingView);

            var loadingScreen = _rootContainer.Resolve<UILoadingView>();
            _rootContainer.RegisterFactory(slc => new SceneLoaderService(loadingScreen, loadingConfig)).AsSingle();

            _rootContainer.RegisterFactory(ssc => new SaveSystemContext(SaveSystemStrategyFactory.CreateStrategy())).AsSingle();
            _rootContainer.RegisterFactory(ads => new AdsSystemContext(AdsStrategyFactory.CreateStrategy(rewardedAdsConfig), adRatesConfig.InterstitialAdShowChance)).AsSingle();
            _rootContainer.RegisterFactory(ass => new AudioSystemService(soundsLibrary.Sounds, soundsLibrary.MainTheme)).AsSingle();

            var saveSystemContext = _rootContainer.Resolve<SaveSystemContext>();
            var adsSystemContext = _rootContainer.Resolve<AdsSystemContext>();
            var audioSystemService = _rootContainer.Resolve<AudioSystemService>();
            AudioEventBus.InitSoundCollection(audioSystemService.Sounds);

            _rootContainer.RegisterFactory(gws => new GameWorldState(saveSystemContext, adsSystemContext, audioSystemService)).AsSingle();

            rewardedAdsConfig = null;
        }

        private async UniTask Run()
        {
            var gameWorldState = _rootContainer.Resolve<GameWorldState>();
            await gameWorldState.InitPlayerState();
            gameWorldState.StartAsyncOperations();

            _sceneNavigatorService.Start();
            
            var uiSfxSystemsPrefab = ResourceLoader.LoadOrThrow<UISFXMonoContainer>("Other/Utils/UISFXSystems");

            var uiSfxSystem = Object.Instantiate(uiSfxSystemsPrefab);

#if UNITY_WEBGL
            var monoDisposeContainerPrefab = ResourceLoader.LoadOrThrow<DisposeContainer>("Other/Utils/[DISPOSE_CONTAINER]");
            var monoDisposeContainer = Object.Instantiate(monoDisposeContainerPrefab);

            var infoYG = YG2.infoYG;
            if (infoYG != null && infoYG.QuitGameEvent != null)
            {
                infoYG.QuitGameEvent.objectName = monoDisposeContainer.name;
                infoYG.QuitGameEvent.methodName = nameof(monoDisposeContainer.Dispose);
            }
            else
            {
                Debug.LogWarning("YG2.infoYG or QuitGameEvent settings are null. Skip runtime quit binding.");
            }
            monoDisposeContainer.BindDisposableComponents(_rootContainer, _sceneNavigatorService, gameWorldState);
#endif

            var audioPlayer = uiSfxSystem.AudioPlayer;
            gameWorldState.AudioSystemService.Initialization();
            audioPlayer.BindAudioSystemService(gameWorldState.AudioSystemService);
        }

#if UNITY_ANDROID
        private static void HandleApplicationQuit()
        {
            _instance._rootContainer.Resolve<GameWorldState>().Dispose();
            _instance._sceneNavigatorService.Dispose();
            _instance._rootContainer.Dispose();
        }
#endif
    }
}