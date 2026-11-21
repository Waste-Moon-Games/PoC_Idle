using Core.Consts;
using Core.Consts.Enums;
using Core.Entry.Local.WheelOfLuck;
using Cysharp.Threading.Tasks;
using Entry.Local.Gameplay;
using Entry.Local.Shop;

using R3;

using System;
using System.Threading.Tasks;
using UI.GameplayMenu.Models;
using UnityEngine;
using Utils.DI;
using Utils.SceneLoader;

#if UNITY_WEBGL
using YG;
#endif

using Object = UnityEngine.Object;

namespace Entry.Global
{
    public class SceneNavigatorService : IDisposable
    {
        private readonly CompositeDisposable _disposables = new();

        private readonly SceneLoaderService _loaderService;
        private readonly DIContainer _rootContainer;

        private DIContainer _cachedContainer;

        public SceneNavigatorService(SceneLoaderService sceneLoaderService, DIContainer rootContainer)
        {
            _loaderService = sceneLoaderService;
            _rootContainer = rootContainer;
        }

        public void Start()
        {
            LoadScene(SceneNames.GAME);
#if UNITY_WEBGL
            YG2.GameReadyAPI();
#endif
        }

        public void Dispose() => _disposables.Clear();

        private void LoadScene(string sceneName)
        {
            _cachedContainer?.Dispose();
            _cachedContainer = null;

            _loaderService.OnSceneLoaded
                .Take(1)
                .Subscribe(_ => OnSceneLoaded(sceneName))
                .AddTo(_disposables);

            _loaderService.LoadScene(sceneName);
        }

        private void OnSceneLoaded(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.GAME:
                    CreateGameScene().Forget();
                    break;
                case SceneNames.WHEEL_OF_LUCK:
                    CreateWheelOfLuckScene().Forget();
                    break;
                case SceneNames.SHOP:
                    CreateShopScene();
                    break;
            }
        }

        private async UniTask CreateGameScene()
        {
            var container = _cachedContainer = new(_rootContainer);
            var entryPoint = Object.FindAnyObjectByType<GameplayEntryPoint>();

            var actions = await entryPoint.Run(container);

            actions
                .Subscribe(action =>
                {
                    switch (action)
                    {
                        case MainMenuEvents.ShopClicked:
                            LoadScene(SceneNames.SHOP);
                            break;
                        case MainMenuEvents.WheelOfLuckClicked:
                            LoadScene(SceneNames.WHEEL_OF_LUCK);
                            break;
                    }
                })
                .AddTo(_disposables);
        }

        private async UniTask CreateWheelOfLuckScene()
        {
            var container = _cachedContainer = new(_rootContainer);
            var entryPoint = Object.FindAnyObjectByType<WheelOfLuckEntryPoint>();

            var actions = entryPoint.Run(container);

            actions
                .Subscribe(action =>
                {
                    switch (action)
                    {
                        case WheelOfLuckEvents.Exit:
                            LoadScene(SceneNames.GAME);
                            break;
                    }
                })
                .AddTo(_disposables);
        }

        private void CreateShopScene()
        {
            var container = _cachedContainer = new(_rootContainer);
            var entryPoint = Object.FindAnyObjectByType<ShopEntryPoint>();

            entryPoint.Run(container)
                .Where(action => action == ShopEvents.Exit)
                .Subscribe(_ => LoadScene(SceneNames.GAME))
                .AddTo(_disposables);
        }
    }
}