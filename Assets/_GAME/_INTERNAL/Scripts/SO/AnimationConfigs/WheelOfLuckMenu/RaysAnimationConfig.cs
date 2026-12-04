using UnityEngine;

namespace SO.AnimationConfigs.WheelOfLuckMenu
{
    [CreateAssetMenu(menuName = "Configs/Animations/Wheel Of Luck Menu/Rays", fileName = "RaysAnimationConfig")]
    public class RaysAnimationConfig : ScriptableObject
    {
        [field: SerializeField] public float Duration { get; private set; }
        [field: SerializeField] public float Speed { get; private set; }
    }
}