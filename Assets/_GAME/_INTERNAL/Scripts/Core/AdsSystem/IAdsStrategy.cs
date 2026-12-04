using Cysharp.Threading.Tasks;
using System;

namespace Core.AdsSystem
{
    public interface IAdsStrategy
    {
        UniTask SetupLoaders();
        void ShowInterstitialAd(AdType type, Action onComplete = null, bool useRandomFactor = false);
        void ShowRewardedAd(AdType type, Action onRewardCallback, Action onDismissedCallback = null);
    }
}