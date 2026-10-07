using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Пул отображения: каждая выдача имеет новую ссылку, повторный возврат не меняет очередь.</summary>
    public sealed class GameObjectPool : IDisposable
    {
        private readonly Dictionary<string, Stack<AssetGameObject>> _inactiveByAddress = new(StringComparer.Ordinal);
        private readonly Dictionary<int, Stack<AssetGameObject>> _inactiveByPrefab = new();
        private readonly Dictionary<GameObjectLease, PoolItem> _active = new();
        private readonly IAssetsLoader _assets;
        private readonly MainThreadAccess _thread = new();
        private bool _isDisposed;

        public GameObjectPool(IAssetsLoader assets)
        {
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
        }

        public async UniTask<GameObjectLease> RentAsync(string address, Transform parent = null, CancellationToken cancellationToken = default)
        {
            await UniTask.SwitchToMainThread(cancellationToken);
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Stack<AssetGameObject> inactive = GetInactive(address);

            if (TryTakeInstance(inactive, out AssetGameObject instance))
                return Activate(instance, inactive, parent);

            AssetLease<GameObject> prefabLease = await _assets.LoadAsync<GameObject>(address, cancellationToken);
            instance = null;

            try
            {
                ThrowIfDisposed();
                cancellationToken.ThrowIfCancellationRequested();
                instance = new AssetGameObject(prefabLease.Asset, parent, prefabLease);
                return Activate(instance, inactive, parent);
            }
            catch
            {
                if (instance == null)
                    prefabLease.Dispose();

                throw;
            }
        }

        /// <summary>Получает зависимость конфига; его внешний владелец удерживает префаб, пока пул существует.</summary>
        public GameObjectLease Rent(GameObject loadedPrefab, Transform parent = null)
        {
            _thread.Check();
            ThrowIfDisposed();

            if (loadedPrefab == null)
                throw new ArgumentNullException(nameof(loadedPrefab));

            int prefabId = loadedPrefab.GetInstanceID();

            if (_inactiveByPrefab.TryGetValue(prefabId, out Stack<AssetGameObject> inactive) == false)
            {
                inactive = new Stack<AssetGameObject>();
                _inactiveByPrefab.Add(prefabId, inactive);
            }

            if (TryTakeInstance(inactive, out AssetGameObject instance) == false)
                instance = new AssetGameObject(loadedPrefab, parent);

            return Activate(instance, inactive, parent);
        }

        public bool Return(GameObjectLease lease)
        {
            _thread.Check();

            if (lease == null)
                return false;

            if (_active.TryGetValue(lease, out PoolItem item) == false)
                return false;

            if (lease.TryClose(this) == false)
                return false;

            _active.Remove(lease);

            if (item.Instance.Instance == null)
            {
                item.Instance.Dispose();
                return true;
            }

            GameObject instance = item.Instance.Instance;
            instance.SetActive(false);
            bool canCache = _isDisposed == false && instance != null;

            if (canCache == false)
            {
                item.Instance.Dispose();
                return true;
            }

            instance.transform.SetParent(null, false);
            canCache = _isDisposed == false && instance != null;

            if (canCache == false)
            {
                item.Instance.Dispose();
                return true;
            }

            item.Inactive.Push(item.Instance);
            return true;
        }

        public void Dispose()
        {
            _thread.Check();

            if (_isDisposed)
                return;

            _isDisposed = true;

            KeyValuePair<GameObjectLease, PoolItem>[] activeItems = new KeyValuePair<GameObjectLease, PoolItem>[_active.Count];
            ((ICollection<KeyValuePair<GameObjectLease, PoolItem>>)_active).CopyTo(activeItems, 0);
            _active.Clear();

            foreach (KeyValuePair<GameObjectLease, PoolItem> active in activeItems)
            {
                active.Key.TryClose(this);
                active.Value.Instance.Dispose();
            }

            foreach (Stack<AssetGameObject> inactive in _inactiveByAddress.Values)
                DestroyInactive(inactive);

            foreach (Stack<AssetGameObject> inactive in _inactiveByPrefab.Values)
                DestroyInactive(inactive);

            _inactiveByAddress.Clear();
            _inactiveByPrefab.Clear();
        }

        private Stack<AssetGameObject> GetInactive(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("An Addressables address is required.", nameof(address));

            if (_inactiveByAddress.TryGetValue(address, out Stack<AssetGameObject> inactive))
                return inactive;

            inactive = new Stack<AssetGameObject>();
            _inactiveByAddress.Add(address, inactive);
            return inactive;
        }

        private GameObjectLease Activate(AssetGameObject instance, Stack<AssetGameObject> inactive, Transform parent)
        {
            GameObjectLease lease = null;

            try
            {
                ThrowIfDisposed();
                instance.Instance.transform.SetParent(parent, false);
                ThrowIfDisposed();
                lease = new GameObjectLease(instance.Instance, this, ReturnInstance);
                _active.Add(lease, new PoolItem(instance, inactive));
                instance.Instance.SetActive(true);
                ThrowIfDisposed();

                if (lease.IsValid == false)
                    throw new InvalidOperationException("The pooled instance was destroyed while being activated.");

                return lease;
            }
            catch
            {
                if (lease != null)
                {
                    lease.TryClose(this);
                    _active.Remove(lease);
                }

                instance.Dispose();
                throw;
            }
        }

        private void ReturnInstance(GameObjectLease lease)
        {
            Return(lease);
        }

        private bool TryTakeInstance(Stack<AssetGameObject> inactive, out AssetGameObject instance)
        {
            while (inactive.Count > 0)
            {
                instance = inactive.Pop();

                if (instance.Instance != null)
                    return true;

                instance.Dispose();
            }

            instance = null;
            return false;
        }

        private void DestroyInactive(Stack<AssetGameObject> inactive)
        {
            while (inactive.Count > 0)
                inactive.Pop().Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(GameObjectPool));
        }

        private sealed class PoolItem
        {
            public readonly AssetGameObject Instance;
            public readonly Stack<AssetGameObject> Inactive;

            public PoolItem(AssetGameObject instance, Stack<AssetGameObject> inactive)
            {
                Instance = instance;
                Inactive = inactive;
            }
        }
    }
}
