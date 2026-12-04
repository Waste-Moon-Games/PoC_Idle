using Common.MVVM;
using Core.AddressablesLoadSystem;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Core.Entry.Local.WheelOfLuck
{
    public class WheelOfLuckResourceLoader : IUniversalResourceLoader
    {
        public async UniTask<T> AsyncLoadViewEntity<T>(string path) where T : Object, IView
        {
            var entityPrefab = await Resources.LoadAsync<T>(path);
            if(entityPrefab == null)
                throw new System.ArgumentNullException(nameof(entityPrefab), $"Entity not found by path: {path}");

            Object entity = Object.Instantiate(entityPrefab);
            return (T)entity;
        }

        public T LoadViewEntity<T>(string path) where T : Object, IView
        {
            var entityPrefab = Resources.Load<T>(path);
            if(entityPrefab  == null)
                throw new System.ArgumentNullException(nameof(entityPrefab), $"Entity not found by path: {path}");

            Object entity = Object.Instantiate(entityPrefab);
            return (T)entity;
        }

        public async UniTask<T> AsyncLoadMonoEntity<T>(string path) where T : MonoBehaviour
        {
            var entityPrefab = await Resources.LoadAsync<T>(path);
            if(entityPrefab == null)
                throw new System.ArgumentNullException(nameof(entityPrefab), $"Entity not found by path: {path}");

            MonoBehaviour entity = Object.Instantiate(entityPrefab) as MonoBehaviour;
            return (T)entity;
        }

        public T LoadMonoEntity<T>(string path) where T : MonoBehaviour
        {
            var entityPrefab = Resources.Load<T>(path);
            if(entityPrefab == null)
                throw new System.ArgumentNullException(nameof(entityPrefab), $"Entity not found by path: {path}");

            MonoBehaviour entity = Object.Instantiate(entityPrefab);
            return (T)entity;
        }
    }
}