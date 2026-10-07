using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.Shared.Infrastructure
{
    internal sealed class AssetGameObject : IDisposable
    {
        private readonly AssetLease<GameObject> _prefabLease;
        private bool _isDisposed;

        public AssetGameObject(GameObject prefab, Transform parent, AssetLease<GameObject> prefabLease = null)
        {
            _prefabLease = prefabLease;
            Instance = UnityEngine.Object.Instantiate(prefab, parent);
        }

        public GameObject Instance { get; }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            if (Instance == null)
            {
                _prefabLease?.Dispose();
                return;
            }

            if (Application.isPlaying == false)
            {
                UnityEngine.Object.DestroyImmediate(Instance);
                _prefabLease?.Dispose();
                return;
            }

            UnityEngine.Object.Destroy(Instance);

            if (_prefabLease != null)
                ReleasePrefabAsync().Forget();
        }

        private async UniTask ReleasePrefabAsync(CancellationToken cancellationToken = default)
        {
            // Destroy отложен до конца кадра. Зависимости префаба остаются живы до фактического удаления.
            await UniTask.WaitUntil(() => Instance == null, cancellationToken: cancellationToken);
            _prefabLease.Dispose();
        }
    }
}
