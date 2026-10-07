using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Shared.Infrastructure
{
    internal interface IAssetsBackend
    {
        UniTask InitializeAsync(CancellationToken cancellationToken = default);

        IAssetLoadOperation StartLoad(string address);

        UniTask<IReadOnlyList<string>> GetAddressesAsync(string label, CancellationToken cancellationToken = default);
    }

    internal interface IAssetLoadOperation
    {
        UniTask<UnityEngine.Object> Completion { get; }

        void Release();
    }
}
