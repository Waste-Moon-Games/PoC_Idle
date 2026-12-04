using Core.AddressablesLoadSystem;
using Core.AddressablesLoadSystem.WheelOfLuck;
using Core.AdsSystem;
using Core.Consts.Enums;
using Core.GlobalGameState;
using Core.GlobalGameState.Services;

using R3;

using SO;

using UI.GameplayMenu.Models;

using UI.WheelOfLuckMenu.Models;
using UI.WheelOfLuckMenu.ViewModels;
using UI.WheelOfLuckMenu.Views;
using NavigationButtonsModel = UI.WheelOfLuckMenu.Models.NavigationButtonsModel;
using NavigationButtonsViewModel = UI.WheelOfLuckMenu.ViewModels.NavigationButtonsViewModel;
using NavigationButtonsView = UI.WheelOfLuckMenu.Views.NavigationButtonsView;

using UnityEngine;

using Utils.DI;
using UI.GameplayMenu.ViewModels;
using UI.GameplayMenu.Views;
using Core.WheelOfLuck;

namespace Core.Entry.Local.WheelOfLuck
{
    public class WheelOfLuckEntryPoint : MonoBehaviour
    {
        [SerializeField] private GameResourcePathsConfig _resourceConfig;

        private UIWheelOfLuckRoot _uiRoot;
        private WheelSceneController _sceneController;
        private WheelOfLuckContainerView _containerView;

        private readonly IUniversalResourceLoader _loader = new WheelOfLuckResourceLoader();

        public Observable<WheelOfLuckEvents> Run(DIContainer container)
        {
            string path = _resourceConfig.GetPathByKeyWord(WheelOfLuckResourcePathKeys.UIWheelOfLuckRoot);
            _uiRoot = _loader.LoadViewEntity<UIWheelOfLuckRoot>(path);

            container.Resolve<AdsSystemContext>().ShowInterstitial(AdType.Transition_Interstitial);

            CreateScene(container, out NavigationButtonsModel navigationButtonsModel);

            return navigationButtonsModel.Actions.Where(action => action == WheelOfLuckEvents.Exit);
        }

        private void OnDestroy()
        {
            _sceneController.Exit();
        }

        private void CreateScene(in DIContainer container, out NavigationButtonsModel navigationButtonsModel)
        {
            var playerState = container.Resolve<GameWorldState>().PlayerState;
            var adsSystemContext = container.Resolve<AdsSystemContext>();

            navigationButtonsModel = new();

            CreateWheelOfLuckBlock();
            CreateNavigationBlock(navigationButtonsModel);
            CreateEconomyPlayerBlock(playerState.EconomyService);

            _sceneController.Enter(playerState.EconomyService, adsSystemContext);
        }

        private void CreateEconomyPlayerBlock(PlayerEconomyService economyService)
        {
            EconomyPlayerInfoModel model = new();

            model.BindModel(economyService);

            var viewModel = new EconomyPlayerInfoViewModel();
            viewModel.BindModel(model);

            string path = _resourceConfig.GetPathByKeyWord(WheelOfLuckResourcePathKeys.EconomyPlayerInfoView);
            EconomyPlayerInfoView view = _loader.LoadViewEntity<EconomyPlayerInfoView>(path);
            view.BindFormatter(new());
            view.BindViewModel(viewModel);

            _uiRoot.AttachView(view.gameObject);
        }

        private void CreateNavigationBlock(in NavigationButtonsModel model)
        {
            NavigationButtonsViewModel viewModel = new();
            viewModel.BindModel(model);

            string path = _resourceConfig.GetPathByKeyWord(WheelOfLuckResourcePathKeys.NavigationButtonsView);
            NavigationButtonsView view = _loader.LoadViewEntity<NavigationButtonsView>(path);
            view.BindViewModel(viewModel);

            _uiRoot.AttachView(view.gameObject);

            _containerView.AttachButtons(view.SpinButton, view.WatchAdButton);
        }

        private void CreateWheelOfLuckBlock()
        {
            WheelOfLuckContainerModel model = new();

            WheelOfLuckContainerViewModel viewModel = new();
            viewModel.BindModel(model);

            string sceneControllerPath = _resourceConfig.GetPathByKeyWord(WheelOfLuckResourcePathKeys.WheelOfLuckSceneControllerKey);
            _sceneController = _loader.LoadMonoEntity<WheelSceneController>(sceneControllerPath);

            string viewPath = _resourceConfig.GetPathByKeyWord(WheelOfLuckResourcePathKeys.WheelOfLuckViewContainerKey);
            WheelOfLuckContainerView view = _loader.LoadViewEntity<WheelOfLuckContainerView>(viewPath);

            _uiRoot.AttachView(view.gameObject);
            view.Enter();
        }
    }
}