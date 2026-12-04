using System;
using Random = UnityEngine.Random;

namespace Core.AdsSystem
{
    public class AdsSystemContext
    {
        private readonly IAdsStrategy _currentStrategy;
        private readonly float _interstitialAdShowChance;

        public AdsSystemContext(IAdsStrategy adsStrategy, float interstitialAdShowChance)
        {
            _currentStrategy = adsStrategy;
            _interstitialAdShowChance = interstitialAdShowChance;
        }

        public void ShowRewarded(AdType type, Action onRewardCallback = null, Action onDismissedCallback = null) => _currentStrategy.ShowRewardedAd(type, onRewardCallback, onDismissedCallback);

        public void ShowInterstitial(AdType type)
        {
            float randRoll = Random.Range(0f, 1f);

            if(randRoll < _interstitialAdShowChance)
                _currentStrategy.ShowInterstitialAd(type);
        }
    }
}
