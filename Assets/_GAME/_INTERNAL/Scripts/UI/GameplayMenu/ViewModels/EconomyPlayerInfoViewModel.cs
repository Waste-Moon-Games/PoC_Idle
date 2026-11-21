using Common.MVVM;
using R3;
using UI.GameplayMenu.Models;

namespace UI.GameplayMenu.ViewModels
{
    public class EconomyPlayerInfoViewModel : IViewModel
    {
        private readonly CompositeDisposable _disposables = new();

        private EconomyPlayerInfoModel _model;

        #region Wallets Observables
        public Observable<float> CoinsChanged => _model.CoinsChanged.AsObservable();
        public Observable<float> GemsChanged => _model.GemsChanged.AsObservable();
        #endregion

        #region UI Observables
        public Observable<float> CoinsClickAd => _model.CoinsClickAd.AsObservable();
        public Observable<float> CoinsPerClickChanged => _model.CoinsPerClickChanged.AsObservable();
        public Observable<float> PassiveIncomeChanged => _model.PassiveIncomeChanged.AsObservable();
        public Observable<bool> TemporaryBonusStateChanged => _model.TemporaryBonusStateChanged.AsObservable();
        public Observable<float> TemporartyBonusTimerChanged => _model.TemporaryBonusTimerChanged.AsObservable();
        public float InitialTemporaryBonusDurationInSeconds => _model.InitialTemporaryBonusDurationInSeconds;
        #endregion

        public void BindModel(IModel model)
        {
            _model = model as EconomyPlayerInfoModel;
        }

        public float RequestCurrentCoinsCount() => _model.RequestCurrentCoinsCount();
        public float RequestCurrentGemsCount() => _model.RequestCurrentGemsCount();
        public float RequestCurrentCoinsPerClick() => _model.RequestCurrentCoinsPerClick();
        public float RequestCurrentCoinsPerSecond() => _model.RequestCurrentCoinsPerSecond();

        public void Dispose()
        {
            _model.Dispose();
            _disposables.Dispose();
        }
    }
}