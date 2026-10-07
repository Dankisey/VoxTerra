using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Tests.Infrastructure
{
    internal sealed class AssetsLoaderTestBackend : IAssetsBackend
    {
        private readonly Dictionary<string, UnityEngine.Object> _automaticAssets = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Exception> _automaticFailures = new(StringComparer.Ordinal);
        private readonly List<AssetsLoaderTestOperation> _operations = new();
        private UniTaskCompletionSource _initialization;
        private UniTaskCompletionSource<IReadOnlyList<string>> _addresses;

        public IReadOnlyList<AssetsLoaderTestOperation> Operations => _operations;

        public IReadOnlyList<string> Addresses { get; set; } = Array.Empty<string>();

        public UniTask InitializeAsync(CancellationToken cancellationToken = default)
        {
            return _initialization?.Task ?? UniTask.CompletedTask;
        }

        public IAssetLoadOperation StartLoad(string address)
        {
            AssetsLoaderTestOperation operation = new(address);
            _operations.Add(operation);

            if (_automaticAssets.TryGetValue(address, out UnityEngine.Object asset))
                operation.Complete(asset);

            if (_automaticFailures.TryGetValue(address, out Exception failure))
                operation.Fail(failure);

            return operation;
        }

        public UniTask<IReadOnlyList<string>> GetAddressesAsync(string label, CancellationToken cancellationToken = default)
        {
            return _addresses?.Task ?? UniTask.FromResult(Addresses);
        }

        public void CompleteAutomatically(string address, UnityEngine.Object asset)
        {
            _automaticAssets.Add(address, asset);
        }

        public void FailAutomatically(string address)
        {
            _automaticFailures.Add(address, new InvalidOperationException("Asset failed."));
        }

        public void DelayInitialization()
        {
            _initialization = new UniTaskCompletionSource();
        }

        public void CompleteInitialization()
        {
            _initialization.TrySetResult();
        }

        public void DelayAddresses()
        {
            _addresses = new UniTaskCompletionSource<IReadOnlyList<string>>();
        }

        public void CompleteAddresses()
        {
            _addresses.TrySetResult(Addresses);
        }
    }

    internal sealed class AssetsLoaderTestOperation : IAssetLoadOperation
    {
        private readonly UniTaskCompletionSource<UnityEngine.Object> _completion = new();

        public AssetsLoaderTestOperation(string address)
        {
            Address = address;
        }

        public string Address { get; }

        public UniTask<UnityEngine.Object> Completion => _completion.Task;

        public int ReleaseCount { get; private set; }

        public void Complete(UnityEngine.Object asset)
        {
            _completion.TrySetResult(asset);
        }

        public void Fail(Exception exception)
        {
            _completion.TrySetException(exception);
        }

        public void Release()
        {
            ReleaseCount++;
        }
    }
}
