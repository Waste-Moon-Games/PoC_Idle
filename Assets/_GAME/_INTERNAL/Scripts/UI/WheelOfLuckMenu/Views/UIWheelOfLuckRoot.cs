using System.Collections.Generic;
using Common.MVVM;
using UnityEngine;

namespace UI.WheelOfLuckMenu.Views
{
    public class UIWheelOfLuckRoot : MonoBehaviour, IView
    {
        [SerializeField] private Dictionary<string, object> _attachedViewsDict = new();

        /// <summary>
        /// Attach view (ATTENTION! OBJECTS WILL BE ADDED FROM TOP TO BOTTOM)
        /// </summary>
        /// <param name="viewObject"></param>
        public void AttachView(GameObject viewObject)
        {
            if(_attachedViewsDict.TryGetValue(viewObject.name, out var _))
            {
                Debug.LogWarning($"[UI Wheel Of Luck Root] Object '{viewObject.name}' is already attached!");
                return;
            }

            _attachedViewsDict[viewObject.name] = viewObject;
            viewObject.transform.SetParent(transform, false);
            viewObject.transform.SetAsLastSibling();
        }

        public void BindViewModel(IViewModel viewModel) { }
    }
}