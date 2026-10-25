using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace _Project.Code.EntryPoint.Session
{
    public sealed class MenuSceneLoader
    {
        public const string ADDRESS = "scenes/menu";

        private readonly ISceneLoader _scenes;

        public MenuSceneLoader(ISceneLoader scenes)
        {
            _scenes = scenes;
        }

        public bool IsLoaded { get; private set; }

        public async UniTask LoadAsync(CancellationToken cancellationToken)
        {
            Scene scene = await _scenes.LoadAsync(ADDRESS, LoadSceneMode.Additive, cancellationToken);
            IsLoaded = true;
            SceneManager.SetActiveScene(scene);
        }

        public async UniTask UnloadIfLoadedAsync(CancellationToken cancellationToken)
        {
            if (IsLoaded == false)
                return;

            IsLoaded = false;
            await _scenes.UnloadAsync(ADDRESS, cancellationToken);
        }
    }
}
