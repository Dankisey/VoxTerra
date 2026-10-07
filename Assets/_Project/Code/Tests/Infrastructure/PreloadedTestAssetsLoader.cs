using System;
using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Tests.Infrastructure
{
    /// <summary>Тесты отображения используют готовые ассеты и не должны запускать загрузку по адресу.</summary>
    internal sealed class PreloadedTestAssetsLoader : IAssetsLoader
    {
        public UniTask<AssetLease<TAsset>> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : UnityEngine.Object
        {
            return UniTask.FromException<AssetLease<TAsset>>(new InvalidOperationException("The prefab must already be loaded."));
        }

        public UniTask<AssetGroupLease> PreloadLabelAsync(string label, CancellationToken cancellationToken = default)
        {
            return UniTask.FromException<AssetGroupLease>(new InvalidOperationException("The test must not preload content."));
        }

        public void ReleaseAll()
        {
        }

        public void Dispose()
        {
        }
    }
}
