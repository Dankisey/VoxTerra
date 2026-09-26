using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Shared.Infrastructure
{
    public interface IAssetProvider
    {
        UniTask<TAsset> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : UnityEngine.Object;

        void Release(string address);
    }
}
