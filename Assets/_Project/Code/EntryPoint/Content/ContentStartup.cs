using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace _Project.Code.EntryPoint.Content
{
    /// <summary>Подготавливает контент до загрузки игровой сцены и запуска сети.</summary>
    public sealed class ContentStartup : IInitializable, IDisposable
    {
        private readonly AddressablesUpdateService _updates;
        private readonly ConfigLoader _configs;
        private readonly ISceneLoader _scenes;
        private readonly CancellationTokenSource _lifetime = new();

        public ContentStartup(AddressablesUpdateService updates, ConfigLoader configs, ISceneLoader scenes)
        {
            _updates = updates;
            _configs = configs;
            _scenes = scenes;
        }

        public void Initialize()
        {
            if (SceneManager.GetActiveScene().name == GameplayAssets.BOOTSTRAP_SCENE)
                StartAsync(_lifetime.Token).Forget();
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private async UniTask StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _updates.InitializeAsync(cancellationToken);
                IReadOnlyList<string> catalogs = await _updates.CheckForUpdatesAsync(cancellationToken);

                if (catalogs.Count > 0)
                    await _updates.UpdateCatalogsAsync(catalogs, cancellationToken: cancellationToken);

                await _updates.DownloadDependenciesAsync(GameplayAssets.CONFIG_LABEL, cancellationToken: cancellationToken);
                await _updates.DownloadDependenciesAsync(GameplayAssets.SCENE_ADDRESS, cancellationToken: cancellationToken);
                await _configs.LoadAsync<GameplayAssets>(GameplayAssets.ADDRESS, cancellationToken);
                // Bootstrap остаётся опорной сценой: Gameplay можно выгрузить даже при Stop Play.
                Scene gameplay = await _scenes.LoadAsync(GameplayAssets.SCENE_ADDRESS, LoadSceneMode.Additive, cancellationToken);
                StartGameplay(gameplay);
                Debug.Log("[ContentStartup] Gameplay content and scene loaded.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void StartGameplay(Scene scene)
        {
            bool isActive = SceneManager.SetActiveScene(scene);

            if (isActive == false)
                throw new InvalidOperationException("Gameplay scene could not be activated.");

            // Auto Run отключён: конструкторы игровых сервисов создают объекты уже в Gameplay.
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
