using Common.MVVM;
using Core.Consts.Enums;
using R3;

namespace UI.WheelOfLuckMenu.Models
{
    public class NavigationButtonsModel : IModel
    {
        private readonly Subject<WheelOfLuckEvents> _actionSignal = new();

        public Observable<WheelOfLuckEvents> Actions => _actionSignal.AsObservable();

        /// <summary>
        /// Spin button clicked Signal invoke
        /// </summary>
        public void ClickSpinButton() => _actionSignal.OnNext(WheelOfLuckEvents.Spin);

        /// <summary>
        /// Watch and claim button clicked Signal invoke
        /// </summary>
        public void ClickWatchAndClaimButton() => _actionSignal.OnNext(WheelOfLuckEvents.Watch_And_Claim);

        /// <summary>
        /// Exit button clicked Signal invoke
        /// </summary>
        public void ClickExitButton() => _actionSignal.OnNext(WheelOfLuckEvents.Exit);
    }
}