using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Фабрика отображения. Адресуемый префаб удерживается до фактического удаления экземпляра.</summary>
    public sealed class GameObjectFactory : IDisposable
    {
        private readonly Dictionary<GameObjectLease, AssetGameObject> _instances = new();
        private readonly IAssetsLoader _assets;
        private readonly MainThreadAccess _thread = new();
        private bool _isDisposed;

        public GameObjectFactory(IAssetsLoader assets)
        {
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
        }

        public async UniTask<GameObjectLease> CreateAsync(string address, Transform parent = null, CancellationToken cancellationToken = default)
        {
            await UniTask.SwitchToMainThread(cancellationToken);
            ThrowIfDisposed();
            AssetLease<GameObject> prefabLease = await _assets.LoadAsync<GameObject>(address, cancellationToken);
            GameObject prefab;

            try
            {
                ThrowIfDisposed();
                cancellationToken.ThrowIfCancellationRequested();
                prefab = prefabLease.Asset;
            }
            catch
            {
                prefabLease.Dispose();
                throw;
            }

            return CreateInstance(prefab, parent, prefabLease);
        }

        /// <summary>Создаёт зависимость загруженного конфига; владелец конфига удерживает его до удаления всех экземпляров.</summary>
        public GameObjectLease Create(GameObject loadedPrefab, Transform parent = null)
        {
            _thread.Check();
            ThrowIfDisposed();

            if (loadedPrefab == null)
                throw new ArgumentNullException(nameof(loadedPrefab));

            return CreateInstance(loadedPrefab, parent);
        }

        public void Dispose()
        {
            _thread.Check();

            if (_isDisposed)
                return;

            _isDisposed = true;
            GameObjectLease[] leases = new GameObjectLease[_instances.Count];
            _instances.Keys.CopyTo(leases, 0);

            foreach (GameObjectLease lease in leases)
                lease.Dispose();
        }

        private GameObjectLease CreateInstance(GameObject prefab, Transform parent, AssetLease<GameObject> prefabLease = null)
        {
            AssetGameObject instance = null;

            try
            {
                instance = new AssetGameObject(prefab, parent, prefabLease);
                ThrowIfDisposed();

                if (instance.Instance == null)
                    throw new InvalidOperationException("The factory instance was destroyed while being created.");

                GameObjectLease lease = new(instance.Instance, this, ReleaseInstance);
                _instances.Add(lease, instance);
                return lease;
            }
            catch
            {
                if (instance == null)
                    prefabLease?.Dispose();
                else
                    instance.Dispose();

                throw;
            }
        }

        private void ReleaseInstance(GameObjectLease lease)
        {
            _thread.Check();

            if (lease.TryClose(this) == false)
                return;

            AssetGameObject instance = _instances[lease];
            _instances.Remove(lease);
            instance.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(GameObjectFactory));
        }
    }
}
