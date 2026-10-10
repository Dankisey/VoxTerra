using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Загрузка на главном потоке; один адрес имеет одну операцию и независимые ссылки владельцев.</summary>
    public sealed class AssetsLoader : IAssetsLoader
    {
        private readonly Dictionary<string, AssetEntry> _entries = new(StringComparer.Ordinal);
        private readonly IAssetsBackend _backend;
        private readonly MainThreadAccess _thread = new();
        private int _version;
        private bool _isDisposed;

        public AssetsLoader(AddressablesUpdateService updates) : this(new AddressablesAssetsBackend(updates))
        {
        }

        internal AssetsLoader(IAssetsBackend backend)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        public async UniTask<AssetLease<TAsset>> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : UnityEngine.Object
        {
            await UniTask.SwitchToMainThread(cancellationToken);
            ThrowIfDisposed();
            ValidateKey(address, nameof(address));
            cancellationToken.ThrowIfCancellationRequested();
            AssetEntry entry = AcquireEntry(address);

            try
            {
                // Только ожидание владельца отменяемо. Общая операция не получает его token и не выпускает handle.
                UnityEngine.Object asset = await entry.Completion.Task.AttachExternalCancellation(cancellationToken);
                await UniTask.SwitchToMainThread();
                cancellationToken.ThrowIfCancellationRequested();

                if (entry.IsValid == false)
                    throw new ObjectDisposedException(nameof(IAssetsLoader), "Assets were released during loading.");

                if ((asset is TAsset typedAsset) == false)
                {
                    string actualType = asset == null ? "null" : asset.GetType().Name;
                    throw new InvalidOperationException($"Asset '{address}' is {actualType}, expected {typeof(TAsset).Name}.");
                }

                return new AssetLease<TAsset>(typedAsset, new AssetReference(this, entry));
            }
            catch
            {
                await UniTask.SwitchToMainThread();
                ReleaseReference(entry);
                throw;
            }
        }

        public async UniTask<AssetGroupLease> PreloadLabelAsync(string label, CancellationToken cancellationToken = default)
        {
            await UniTask.SwitchToMainThread(cancellationToken);
            ThrowIfDisposed();
            ValidateKey(label, nameof(label));
            cancellationToken.ThrowIfCancellationRequested();
            int version = _version;
            List<AssetLease<UnityEngine.Object>> leases = new();

            try
            {
                IReadOnlyList<string> addresses = await _backend.GetAddressesAsync(label, cancellationToken);
                await UniTask.SwitchToMainThread();
                ThrowIfOutdated(version);
                HashSet<string> uniqueAddresses = new(StringComparer.Ordinal);

                foreach (string address in addresses)
                {
                    if (uniqueAddresses.Add(address) == false)
                        continue;

                    AssetLease<UnityEngine.Object> lease = await LoadAsync<UnityEngine.Object>(address, cancellationToken);
                    leases.Add(lease);
                    ThrowIfOutdated(version);
                }

                cancellationToken.ThrowIfCancellationRequested();
                return new AssetGroupLease(leases.ToArray(), () => _isDisposed == false && version == _version);
            }
            catch
            {
                await UniTask.SwitchToMainThread();

                foreach (AssetLease<UnityEngine.Object> lease in leases)
                    lease.Dispose();

                throw;
            }
        }

        public void ReleaseAll()
        {
            _thread.Check();
            _version++;
            AssetEntry[] entries = new AssetEntry[_entries.Count];
            _entries.Values.CopyTo(entries, 0);
            _entries.Clear();

            foreach (AssetEntry entry in entries)
            {
                entry.IsInvalidated = true;
                entry.ReferenceCount = 0;
                entry.Completion.TrySetException(new ObjectDisposedException(nameof(IAssetsLoader), "All assets were released."));
                ReleaseOperationIfLoaded(entry);
            }
        }

        public void Dispose()
        {
            _thread.Check();

            if (_isDisposed)
                return;

            _isDisposed = true;
            ReleaseAll();
        }

        private AssetEntry AcquireEntry(string address)
        {
            if (_entries.TryGetValue(address, out AssetEntry entry))
            {
                entry.ReferenceCount++;
                return entry;
            }

            entry = new AssetEntry(address);
            entry.ReferenceCount = 1;
            _entries.Add(address, entry);
            ObserveLoadAsync(entry).Forget();
            return entry;
        }

        private async UniTask ObserveLoadAsync(AssetEntry entry, CancellationToken cancellationToken = default)
        {
            try
            {
                await _backend.InitializeAsync(cancellationToken);

                bool hasNoOwners = entry.IsInvalidated || entry.ReferenceCount == 0;

                if (hasNoOwners)
                {
                    entry.IsComplete = true;
                    entry.Completion.TrySetCanceled();
                    return;
                }

                entry.Operation = _backend.StartLoad(entry.Address);
                UnityEngine.Object asset = await entry.Operation.Completion;
                entry.IsComplete = true;
                entry.Asset = asset;
                entry.Completion.TrySetResult(asset);
            }
            catch (Exception exception)
            {
                entry.IsComplete = true;
                entry.Completion.TrySetException(exception);
            }
            finally
            {
                CloseUnreferencedEntry(entry);
            }
        }

        private void ReleaseReference(AssetEntry entry)
        {
            _thread.Check();

            if (entry.IsInvalidated)
                return;

            entry.ReferenceCount--;

            bool canClose = entry.ReferenceCount == 0 && entry.IsComplete;

            if (canClose == false)
                return;

            CloseEntry(entry);
        }

        private void CloseUnreferencedEntry(AssetEntry entry)
        {
            if (entry.ReferenceCount == 0)
                CloseEntry(entry);
        }

        private void CloseEntry(AssetEntry entry)
        {
            entry.IsInvalidated = true;
            bool isCurrentEntry = _entries.TryGetValue(entry.Address, out AssetEntry current) && current == entry;

            if (isCurrentEntry)
                _entries.Remove(entry.Address);

            ReleaseOperationIfLoaded(entry);
        }

        private void ReleaseOperationIfLoaded(AssetEntry entry)
        {
            bool canRelease = entry.IsInvalidated && entry.IsComplete && entry.Operation != null && entry.IsOperationReleased == false;

            if (canRelease == false)
                return;

            entry.IsOperationReleased = true;
            entry.Operation.Release();
        }

        private void ThrowIfOutdated(int version)
        {
            bool isOutdated = _isDisposed || version != _version;

            if (isOutdated)
                throw new ObjectDisposedException(nameof(IAssetsLoader), "Assets were released during preloading.");
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(AssetsLoader));
        }

        private void ValidateKey(string key, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("An Addressables key is required.", parameterName);
        }

        private sealed class AssetEntry
        {
            public readonly string Address;
            public readonly UniTaskCompletionSource<UnityEngine.Object> Completion = new();
            public IAssetLoadOperation Operation;
            public UnityEngine.Object Asset;
            public int ReferenceCount;
            public bool IsComplete;
            public bool IsInvalidated;
            public bool IsOperationReleased;

            public AssetEntry(string address)
            {
                Address = address;
            }

            public bool IsValid => IsInvalidated == false && IsComplete && Asset != null;
        }

        private sealed class AssetReference : IAssetReference
        {
            private readonly AssetsLoader _loader;
            private readonly AssetEntry _entry;
            private bool _isReleased;

            public AssetReference(AssetsLoader loader, AssetEntry entry)
            {
                _loader = loader;
                _entry = entry;
            }

            public bool IsValid => _isReleased == false && _entry.IsValid;

            public void Release()
            {
                _loader._thread.Check();

                if (_isReleased)
                    return;

                _isReleased = true;
                _loader.ReleaseReference(_entry);
            }
        }

        private sealed class AddressablesAssetsBackend : IAssetsBackend
        {
            private readonly AddressablesUpdateService _updates;

            public AddressablesAssetsBackend(AddressablesUpdateService updates)
            {
                _updates = updates ?? throw new ArgumentNullException(nameof(updates));
            }

            public UniTask InitializeAsync(CancellationToken cancellationToken = default)
            {
                return _updates.BeginContentLoadAsync(cancellationToken);
            }

            public IAssetLoadOperation StartLoad(string address)
            {
                AsyncOperationHandle<UnityEngine.Object> handle = Addressables.LoadAssetAsync<UnityEngine.Object>(address);
                return new AddressablesAssetOperation(handle);
            }

            public async UniTask<IReadOnlyList<string>> GetAddressesAsync(string label, CancellationToken cancellationToken = default)
            {
                await InitializeAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                AsyncOperationHandle<IList<IResourceLocation>> handle = Addressables.LoadResourceLocationsAsync(label, typeof(UnityEngine.Object));

                try
                {
                    IList<IResourceLocation> locations = await handle.ToUniTask(cancellationToken: CancellationToken.None, autoReleaseWhenCanceled: false);
                    cancellationToken.ThrowIfCancellationRequested();
                    string[] addresses = new string[locations.Count];

                    for (int index = 0; index < locations.Count; index++)
                        addresses[index] = locations[index].PrimaryKey;

                    return addresses;
                }
                finally
                {
                    if (handle.IsValid())
                        Addressables.Release(handle);
                }
            }
        }

        private sealed class AddressablesAssetOperation : IAssetLoadOperation
        {
            private readonly AsyncOperationHandle<UnityEngine.Object> _handle;

            public AddressablesAssetOperation(AsyncOperationHandle<UnityEngine.Object> handle)
            {
                _handle = handle;
            }

            public UniTask<UnityEngine.Object> Completion => _handle.ToUniTask(autoReleaseWhenCanceled: false);

            public void Release()
            {
                if (_handle.IsValid())
                    Addressables.Release(_handle);
            }
        }
    }
}
