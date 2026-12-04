using Common.MVVM;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Core.AddressablesLoadSystem
{
    public interface IUniversalResourceLoader
    {
        UniTask<T> AsyncLoadViewEntity<T>(string resourceKey) where T: Object, IView;
        T LoadViewEntity<T>(string resourceKey) where T: Object, IView;
        UniTask<T> AsyncLoadMonoEntity<T>(string resourceKey) where T: MonoBehaviour;
        T LoadMonoEntity<T>(string resourceKey) where T: MonoBehaviour;
    }
}