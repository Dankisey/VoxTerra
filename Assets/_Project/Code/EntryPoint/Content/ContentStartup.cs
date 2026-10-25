using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.EntryPoint.Session;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net.Launch;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace _Project.Code.EntryPoint.Content
{
    public sealed class ContentStartup : IInitializable, IDisposable
    {
        private readonly AddressablesUpdateService _updates;
        private readonly ConfigLoader _configs;
        private readonly NetworkManagerLoader _network;
        private readonly SessionCoordinator _session;
        private readonly NetworkLaunchArguments _arguments;
        private readonly CancellationTokenSource _lifetime = new();

        public ContentStartup(
            AddressablesUpdateService updates,
            ConfigLoader configs,
            NetworkManagerLoader network,
            SessionCoordinator session,
            NetworkLaunchArguments arguments
        )
        {
            _updates = updates;
            _configs = configs;
            _network = network;
            _session = session;
            _arguments = arguments;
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
                await _updates.DownloadDependenciesAsync(MenuSceneLoader.ADDRESS, cancellationToken: cancellationToken);
                await _updates.DownloadDependenciesAsync(NetworkManagerLoader.ADDRESS, cancellationToken: cancellationToken);
                await _configs.LoadAsync<GameplayAssets>(GameplayAssets.ADDRESS, cancellationToken);
                await _network.LoadAsync(cancellationToken);
                Debug.Log("[ContentStartup] Content and network ready.");
                await _session.StartAsync(ReadLaunchRequest(), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private NetworkLaunchRequest ReadLaunchRequest()
        {
#if UNITY_SERVER && !UNITY_EDITOR
            const bool IS_SERVER_BUILD = true;
#else
            const bool IS_SERVER_BUILD = false;
#endif
            return _arguments.Read(Environment.GetCommandLineArgs(), IS_SERVER_BUILD);
        }
    }
}
