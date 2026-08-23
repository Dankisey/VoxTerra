using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Client.Infrastructure
{
    /// <summary>
    /// Загрузка контента по адресу Addressables.
    /// </summary>
    /// <remarks>
    /// Живёт в ProjectContext и переживает смену сцены: мир открытый и стримящийся,
    /// поэтому загрузка по определению асинхронна и не привязана к жизни одной сцены.
    /// </remarks>
    public interface IAssetProvider
    {
        UniTask<TAsset> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
            where TAsset : UnityEngine.Object;

        void Release(string address);
    }
}
