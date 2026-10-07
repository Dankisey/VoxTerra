using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Shared.Infrastructure
{
    public interface IAssetsLoader : IDisposable
    {
        UniTask<AssetLease<TAsset>> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : UnityEngine.Object;

        UniTask<AssetGroupLease> PreloadLabelAsync(string label, CancellationToken cancellationToken = default);

        void ReleaseAll();
    }
}
