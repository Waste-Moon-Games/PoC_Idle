using DG.Tweening;
using SO.AnimationConfigs.WheelOfLuckMenu;
using UnityEngine;

namespace UI.WheelOfLuckMenu.Animations
{
    public class WheelOfLuckRaysAnimations
    {
        private RectTransform _target;
        private float _rotateDuration;
        private float _speed;

        private Tween _rotateTween;

        public WheelOfLuckRaysAnimations(RectTransform target, RaysAnimationConfig config)
        {
            _target = target;


            _rotateDuration = config.Duration;
            _speed = config.Speed;
        }

        public void StartAnimation()
        {
            _rotateTween?.Kill();

            _rotateTween = _target
                .DORotate(Vector3.back * _speed, _rotateDuration)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Incremental);
        }

        public void StopAnimation() => _rotateTween?.Kill();
    }
}