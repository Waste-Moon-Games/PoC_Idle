using DG.Tweening;
using UnityEngine;

namespace UI.WheelOfLuckMenu.Animations
{
    public class FogMovingAnimation : MonoBehaviour
    {
        [SerializeField] private RectTransform _fogMovingContainer;

        [Space(5), Header("Animation Setup")]
        [SerializeField] private float _moveDuration;
        [SerializeField] private Vector2 _moveOffset;

        private Tween _moveTween;

        public void StartAnimation()
        {
            _moveTween?.Kill();

            var startPosition = _fogMovingContainer.anchoredPosition;

            _moveTween = _fogMovingContainer
                .DOAnchorPos(_moveOffset, _moveDuration)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart);
        }

        public void StopAnimation() => _moveTween?.Kill();
    }
}