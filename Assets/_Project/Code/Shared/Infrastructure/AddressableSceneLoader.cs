using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Владеет адресуемыми сценами и освобождает их при выгрузке, отмене и завершении приложения.</summary>
    /// <remarks>Отмена начатого перехода ждёт native-загрузку и затем выгружает полученную сцену.</remarks>
    public sealed class AddressableSceneLoader : ISceneLoader, IDisposable
    {
        private const string EMPTY_SCENE_NAME = "AddressablesEmptyScene";
        private const int MINIMUM_LOADED_SCENES = 1;

        private readonly AddressablesUpdateService _updates;
        private readonly Dictionary<string, SceneEntry> _scenes = new Dictionary<string, SceneEntry>();
        private bool _isOperationRunning;
        private bool _isDisposed;

        public AddressableSceneLoader(AddressablesUpdateService updates)
        {
            _updates = updates ?? throw new ArgumentNullException(nameof(updates));
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        public async UniTask<Scene> LoadAsync(
            string address,
            LoadSceneMode loadMode = LoadSceneMode.Single,
            CancellationToken cancellationToken = default
        )
        {
            ValidateAddress(address);
            await EnterOperationAsync(allowDisposed: false, cancellationToken);
            AsyncOperationHandle<SceneInstance> handle = default;

            try
            {
                if (_scenes.ContainsKey(address))
                    throw new InvalidOperationException($"Scene '{address}' is already loaded.");

                await _updates.BeginContentLoadAsync(cancellationToken);
                ThrowIfDisposed();
                cancellationToken.ThrowIfCancellationRequested();
                handle = Addressables.LoadSceneAsync(
                    address,
                    loadMode,
                    SceneReleaseMode.ReleaseSceneWhenSceneUnloaded
                );

                SceneInstance instance = await handle.ToUniTask(cancellationToken: CancellationToken.None);
                cancellationToken.ThrowIfCancellationRequested();
                ThrowIfDisposed();
                Scene scene = instance.Scene;
                bool isLoaded = scene.IsValid() && scene.isLoaded;

                if (isLoaded == false)
                    throw new InvalidOperationException($"Addressables returned an unloaded scene for '{address}'.");

                _scenes.Add(address, new SceneEntry(scene, handle));

                return scene;
            }
            catch
            {
                await ReleaseFailedLoadAsync(handle, CancellationToken.None);
                throw;
            }
            finally
            {
                _isOperationRunning = false;
            }
        }

        public async UniTask UnloadAsync(Scene scene, CancellationToken cancellationToken = default)
        {
            await EnterOperationAsync(allowDisposed: false, cancellationToken);

            try
            {
                string address = FindSceneAddress(scene);

                if (address == null)
                    throw new InvalidOperationException("The scene is not owned by this loader.");

                await UnloadEntryAsync(address, cancellationToken);
            }
            finally
            {
                _isOperationRunning = false;
            }
        }

        public async UniTask UnloadAsync(string address, CancellationToken cancellationToken = default)
        {
            ValidateAddress(address);
            await EnterOperationAsync(allowDisposed: false, cancellationToken);

            try
            {
                if (_scenes.ContainsKey(address) == false)
                    throw new InvalidOperationException($"Scene '{address}' is not owned by this loader.");

                await UnloadEntryAsync(address, cancellationToken);
            }
            finally
            {
                _isOperationRunning = false;
            }
        }

        public async UniTask UnloadAllAsync(CancellationToken cancellationToken = default)
        {
            await EnterOperationAsync(allowDisposed: false, cancellationToken);

            try
            {
                await UnloadEntriesAsync(cancellationToken);
            }
            finally
            {
                _isOperationRunning = false;
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            DisposeCoreAsync(CancellationToken.None).Forget(Debug.LogException);
        }

        private async UniTask DisposeCoreAsync(CancellationToken cancellationToken)
        {
            await EnterOperationAsync(allowDisposed: true, cancellationToken);

            try
            {
                await UnloadEntriesAsync(cancellationToken);
            }
            finally
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                List<SceneEntry> remainingScenes = new List<SceneEntry>(_scenes.Values);
                _scenes.Clear();

                foreach (SceneEntry entry in remainingScenes)
                {
                    if (entry.Handle.IsValid())
                        Addressables.Release(entry.Handle);
                }

                _isOperationRunning = false;
            }
        }

        private async UniTask UnloadEntriesAsync(CancellationToken cancellationToken)
        {
            List<string> addresses = new List<string>(_scenes.Keys);

            foreach (string address in addresses)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await UnloadEntryAsync(address, cancellationToken);
            }
        }

        private async UniTask UnloadEntryAsync(string address, CancellationToken cancellationToken)
        {
            if (_scenes.TryGetValue(address, out SceneEntry entry) == false)
                return;

            await ReleaseSceneAsync(entry.Handle, cancellationToken);
            _scenes.Remove(address);
        }

        private async UniTask ReleaseFailedLoadAsync(
            AsyncOperationHandle<SceneInstance> handle,
            CancellationToken cancellationToken
        )
        {
            if (handle.IsValid() == false)
                return;

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Addressables.Release(handle);

                return;
            }

            try
            {
                await ReleaseSceneAsync(handle, cancellationToken);
            }
            finally
            {
                // При ошибке выгрузки отменённая загрузка всё равно не должна оставить невидимого владельца.
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }

        private async UniTask ReleaseSceneAsync(
            AsyncOperationHandle<SceneInstance> handle,
            CancellationToken cancellationToken
        )
        {
            if (handle.IsValid() == false)
                return;

            Scene scene = handle.Result.Scene;
            bool isLoaded = scene.IsValid() && scene.isLoaded;
            bool canUnload = isLoaded && Application.isPlaying;

            if (canUnload == false)
            {
                Addressables.Release(handle);

                return;
            }

            // Unity не выгружает последнюю сцену. Это также даёт безопасное место после отменённого Single-перехода.
            if (SceneManager.sceneCount <= MINIMUM_LOADED_SCENES)
                SceneManager.CreateScene(EMPTY_SCENE_NAME);

            AsyncOperationHandle<SceneInstance> unloadHandle = Addressables.UnloadSceneAsync(handle, autoReleaseHandle: false);

            try
            {
                // UnloadSceneAsync сам освобождает load-handle; повторный Release здесь был бы двойным освобождением.
                await unloadHandle.ToUniTask(cancellationToken: CancellationToken.None);
                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                if (unloadHandle.IsValid())
                    Addressables.Release(unloadHandle);
            }
        }

        private async UniTask EnterOperationAsync(bool allowDisposed, CancellationToken cancellationToken)
        {
            await UniTask.SwitchToMainThread(cancellationToken);

            while (_isOperationRunning)
            {
                if (allowDisposed == false)
                    ThrowIfDisposed();

                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }

            if (allowDisposed == false)
                ThrowIfDisposed();

            cancellationToken.ThrowIfCancellationRequested();
            _isOperationRunning = true;
        }

        private string FindSceneAddress(Scene scene)
        {
            foreach (KeyValuePair<string, SceneEntry> pair in _scenes)
            {
                if (pair.Value.Scene == scene)
                    return pair.Key;
            }

            return null;
        }

        private void OnSceneUnloaded(Scene scene)
        {
            string address = FindSceneAddress(scene);

            if (address != null)
                _scenes.Remove(address);
        }

        private void ValidateAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("An Addressables scene address is required.", nameof(address));
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(AddressableSceneLoader));
        }

        private sealed class SceneEntry
        {
            public SceneEntry(Scene scene, AsyncOperationHandle<SceneInstance> handle)
            {
                Scene = scene;
                Handle = handle;
            }

            public Scene Scene { get; }
            public AsyncOperationHandle<SceneInstance> Handle { get; }
        }
    }
}
