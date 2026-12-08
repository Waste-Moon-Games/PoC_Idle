using Core.AudioSystemCommon;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.Localization;

namespace UI.Common.Components
{
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(Button))]
    public class ActionButton : MonoBehaviour
    {
        [Header("Rect Transforms")]
        [SerializeField] private RectTransform _glowRectTransform;
        [SerializeField] private RectTransform _objectRectTransform;

        [Space(5), Header("Text Label")]
        [SerializeField] private TextMeshProUGUI _buttonLabel;
        [SerializeField] private LocalizedText _localizedText;

        [Space(5), Header("Animations")]
        [SerializeField] private ButtonAnimations _animations;

        private readonly SoundType _soundType = SoundType.UI_Click;

        private Button _button;

        public bool Interactable
        {
            get => _button.interactable;
            set
            {
                _button.interactable = value;
            }
        }
        public ButtonAnimations Animations => _animations;

        public event Action OnButtonClick;

        private void Awake()
        {
            _objectRectTransform = GetComponent<RectTransform>();

            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleButtonClick);

            if(_glowRectTransform == null)
            {
                _animations.Initialization(_objectRectTransform);
                return;
            }

            _animations.Initialization(_objectRectTransform, _glowRectTransform);

            if(_buttonLabel != null)
                _buttonLabel.text = _localizedText.Get(Application.systemLanguage);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(HandleButtonClick);
            OnButtonClick = null;

            _animations.KillAnimations();
        }

        public void ForceInit()
        {
            if (_animations.Initialized)
                return;

            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleButtonClick);

            if (_glowRectTransform == null)
            {
                _animations.Initialization(_objectRectTransform);
                return;
            }

            _animations.Initialization(_objectRectTransform, _glowRectTransform);
        }

        public void ToggleGlow(bool value)
        {
            if (value)
            {
                _glowRectTransform.gameObject.SetActive(true);
                _animations.StartGlowPulsing();
            }
            else
            {
                _glowRectTransform.gameObject.SetActive(false);
                _animations.StopGlowPulsing();
            }
        }

        public void StartPulsing() => _animations.StartObjectPulsing();
        public void StopPulsing() => _animations.StopObjectPulsing();

        private void HandleButtonClick()
        {
            AudioEventBus.InvokeSoundSignalByType(_soundType);

            Interactable = false;

            _animations.ClickAnimation(() =>
            {
                OnButtonClick?.Invoke();
                Interactable = true;
            });
            _animations.StartGlowPulsing();
        }
    }
}