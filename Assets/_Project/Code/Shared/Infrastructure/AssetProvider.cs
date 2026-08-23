using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>
    /// Кэширующая обёртка над Addressables: один адрес — одна операция загрузки.
    /// </summary>
    /// <remarks>
    /// Без кэша повторный запрос того же адреса заводит вторую операцию и второй счётчик
    /// ссылок, а забытый Release оставляет бандл в памяти навсегда. Все выданные операции
    /// освобождаются при разрушении контейнера.
    /// </remarks>
    public sealed class AssetProvider : IAssetProvider, IDisposable
    {
        private readonly Dictionary<string, AsyncOperationHandle> _handles = new Dictionary<string, AsyncOperationHandle>();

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
