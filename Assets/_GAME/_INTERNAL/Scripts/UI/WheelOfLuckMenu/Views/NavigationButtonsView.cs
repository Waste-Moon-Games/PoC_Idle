using Common.MVVM;

using UI.Common.Components;
using UI.WheelOfLuckMenu.ViewModels;

using UnityEngine;

namespace UI.WheelOfLuckMenu.Views
{
    public class NavigationButtonsView : MonoBehaviour, IView
    {
        [Header("Buttons")]
        [SerializeField] private ActionButton _spinButton;
        [SerializeField] private ActionButton _watchAndClaimButton;
        [SerializeField] private ActionButton _exitButton;

        private NavigationButtonsViewModel _viewModel;

        public ActionButton SpinButton => _spinButton;
        public ActionButton WatchAdButton => _watchAndClaimButton;

        private void Start()
        {
            if(_spinButton == null || _watchAndClaimButton == null || _exitButton == null)
            {
                Debug.LogWarning($"Some button is not assigned!");
                return;
            }

            _exitButton.OnButtonClick += HandleExitButtonClick;
            _spinButton.OnButtonClick += HandleSpinButtonClick;
            _watchAndClaimButton.OnButtonClick += HandleWatchAndClaimButtonClick;
        }

        private void OnDestroy()
        {
            if(_spinButton == null || _watchAndClaimButton == null || _exitButton == null)
            {
                Debug.LogWarning($"Some button is not assigned!");
                return;
            }

            _exitButton.OnButtonClick -= HandleExitButtonClick;
            _spinButton.OnButtonClick -= HandleSpinButtonClick;
            _watchAndClaimButton.OnButtonClick -= HandleWatchAndClaimButtonClick;
        }

        public void BindViewModel(IViewModel viewModel)
        {
            _viewModel = viewModel as NavigationButtonsViewModel;
        }

        private void HandleExitButtonClick() => _viewModel.ClickExitButton();
        private void HandleSpinButtonClick() => _viewModel.ClickSpinButton();
        private void HandleWatchAndClaimButtonClick() => _viewModel.ClickWatchAndClaimButton();
    }
}