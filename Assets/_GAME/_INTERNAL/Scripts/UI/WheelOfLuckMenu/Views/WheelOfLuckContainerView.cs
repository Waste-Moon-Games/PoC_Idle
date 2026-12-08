using Common.MVVM;
using Core.WheelOfLuck;
using SO.AnimationConfigs.WheelOfLuckMenu;
using UI.Common.Components;
using UI.WheelOfLuckMenu.Animations;
using UI.WheelOfLuckMenu.ViewModels;
using UnityEngine;

namespace UI.WheelOfLuckMenu.Views
{
    public class WheelOfLuckContainerView : MonoBehaviour, IView
    {
        [Header("View Components")]
        [SerializeField] private FogMovingAnimation _fogAnimation;
        [SerializeField] private RectTransform _raysRectTransform;
        [SerializeField] private WheelView _wheelView;
        [SerializeField] private WheelSceneController _wheelSceneController;

        [Space(5), Header("Animation Configs")]
        [SerializeField] private RaysAnimationConfig _raysAnimationConfig;

        private WheelOfLuckRaysAnimations _raysAnimations;

        private WheelOfLuckContainerViewModel _viewModel;

        public WheelSceneController WheelSceneController => _wheelSceneController;

        public void BindViewModel(IViewModel viewModel) => _viewModel = viewModel as WheelOfLuckContainerViewModel;

        private void OnDestroy()
        {
            Exit();
        }

        public void Enter()
        {
            _raysAnimations = new(_raysRectTransform, _raysAnimationConfig);

            _fogAnimation.StartAnimation();
            _raysAnimations.StartAnimation();
        }

        public void AttachButtons(ActionButton startSpinButton, ActionButton watchAdButton) => _wheelView.AttachButtons(startSpinButton, watchAdButton);

        public void Exit()
        {
            _fogAnimation.StopAnimation();
            _raysAnimations.StopAnimation();
        }
    }
}