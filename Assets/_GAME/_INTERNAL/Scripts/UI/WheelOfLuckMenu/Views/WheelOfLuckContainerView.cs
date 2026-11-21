using Common.MVVM;
using UI.WheelOfLuckMenu.Animations;
using UI.WheelOfLuckMenu.ViewModels;
using UnityEngine;

namespace UI.WheelOfLuckMenu.Views
{
    public class WheelOfLuckContainerView : MonoBehaviour, IView
    {
        [Header("View Components")]
        [SerializeField] private FogMovingAnimation _fogAnimation;

        private WheelOfLuckContainerViewModel _viewModel;

        public void BindViewModel(IViewModel viewModel) => _viewModel = viewModel as WheelOfLuckContainerViewModel;

        private void OnDestroy()
        {
            Exit();
        }

        public void Enter()
        {
            _fogAnimation.StartAnimation();
        }

        public void Exit()
        {
            _fogAnimation.StopAnimation();
        }
    }
}