using Common.MVVM;
using UI.WheelOfLuckMenu.Models;

namespace UI.WheelOfLuckMenu.ViewModels
{
    public class WheelOfLuckContainerViewModel : IViewModel
    {
        private WheelOfLuckContainerModel _model;

        public void BindModel(IModel model) => _model = model as WheelOfLuckContainerModel;
    }
}