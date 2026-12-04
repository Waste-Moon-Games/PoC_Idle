using TMPro;
using UnityEngine;
using Utils.Formatter;

namespace Core.WheelOfLuck
{
    [RequireComponent(typeof(RectTransform))]
    public class RewardView : MonoBehaviour
    {
        [Header("Reward Info")]
        [SerializeField] private WheelReward _reward;

        [Space(5), Header("UI Setup")]
        [SerializeField] private TextMeshProUGUI _rewardAmountLabel;

        private NumberFormatter _formatter;

        public WheelReward Reward => _reward;

        public void Initialize()
        {
            _formatter = new();
            if(_rewardAmountLabel == null)
            {
                Debug.LogWarning($"[Reward View {gameObject.name}] Label is null!");
                return;
            }

            if(_reward.Type == WheelReward.RewardType.Nothing)
                return;

            _rewardAmountLabel.text = _formatter.FormatNumber(_reward.Amount);
        }
    }
}
