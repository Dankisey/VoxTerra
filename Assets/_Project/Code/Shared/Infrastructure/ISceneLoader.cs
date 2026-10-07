using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace _Project.Code.Shared.Infrastructure
{
    public interface ISceneLoader
    {
        UniTask<Scene> LoadAsync(
            string address,
            LoadSceneMode loadMode = LoadSceneMode.Single,
            CancellationToken cancellationToken = default
        );

        UniTask UnloadAsync(Scene scene, CancellationToken cancellationToken = default);
        UniTask UnloadAsync(string address, CancellationToken cancellationToken = default);
        UniTask UnloadAllAsync(CancellationToken cancellationToken = default);
    }
}
