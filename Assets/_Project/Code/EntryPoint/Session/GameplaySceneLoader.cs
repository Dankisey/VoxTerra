using System;
using System.Threading;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace _Project.Code.EntryPoint.Session
{
    // Unloading the scene destroys its SceneContext, which disposes the world, mirrors, caches, and ECS of the session.
    public sealed class GameplaySceneLoader
    {
        private readonly ISceneLoader _scenes;

        public GameplaySceneLoader(ISceneLoader scenes)
        {
            _scenes = scenes;
        }

        public bool IsLoaded { get; private set; }

        public async UniTask LoadAsync(CancellationToken cancellationToken)
        {
            Scene scene = await _scenes.LoadAsync(GameplayAssets.SCENE_ADDRESS, LoadSceneMode.Additive, cancellationToken);
            IsLoaded = true;
            Start(scene);
            Debug.Log("[Session] Gameplay scene loaded.");
        }

        public async UniTask UnloadIfLoadedAsync(CancellationToken cancellationToken)
        {
            if (IsLoaded == false)
                return;

            IsLoaded = false;
            await _scenes.UnloadAsync(GameplayAssets.SCENE_ADDRESS, cancellationToken);
            Debug.Log("[Session] Gameplay scene unloaded.");
        }

        private void Start(Scene scene)
        {
            bool isActive = SceneManager.SetActiveScene(scene);

            if (isActive == false)
                throw new InvalidOperationException("Gameplay scene could not be activated.");

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                SceneContext context = root.GetComponentInChildren<SceneContext>(true);

                if (context == null)
                    continue;

                context.Run();
                context.Container.Resolve<SceneKernel>().Initialize();

                return;
            }

            throw new InvalidOperationException("Gameplay SceneContext is missing.");
        }
    }
}
