using Common.MVVM;
using UI.WheelOfLuckMenu.Models;

namespace UI.WheelOfLuckMenu.ViewModels
{
    public class NavigationButtonsViewModel : IViewModel
    {
        private NavigationButtonsModel _model;

        public void BindModel(IModel model) => _model= model as NavigationButtonsModel;

        public void ClickSpinButton() => _model.ClickSpinButton();
        public void ClickWatchAndClaimButton() => _model.ClickWatchAndClaimButton();
        public void ClickExitButton() => _model.ClickExitButton();
    }
}