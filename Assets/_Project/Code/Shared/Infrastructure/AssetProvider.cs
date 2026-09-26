using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Один адрес Addressables — одна операция загрузки; все освобождаются вместе с контейнером.</summary>
    public sealed class AssetProvider : IAssetProvider, IDisposable
    {
        private readonly Dictionary<string, AsyncOperationHandle> _handles = new();

        public async UniTask<TAsset> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : UnityEngine.Object
        {
            if (_handles.TryGetValue(address, out AsyncOperationHandle cached))
                return await cached.Convert<TAsset>().ToUniTask(cancellationToken: cancellationToken);

            AsyncOperationHandle<TAsset> handle = Addressables.LoadAssetAsync<TAsset>(address);
            _handles.Add(address, handle);

            return await handle.ToUniTask(cancellationToken: cancellationToken);
        }

        public void Release(string address)
        {
            if (_handles.TryGetValue(address, out AsyncOperationHandle handle) == false)
                return;

            _handles.Remove(address);
            Addressables.Release(handle);
        }

        public void Dispose()
        {
            foreach (AsyncOperationHandle handle in _handles.Values)
                Addressables.Release(handle);

            _handles.Clear();
        }
    }
}
