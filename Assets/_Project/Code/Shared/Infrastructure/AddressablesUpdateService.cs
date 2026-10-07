using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Инициализация и обслуживание контента до начала загрузки игровых ресурсов.</summary>
    /// <remarks>Начатую операцию Addressables нельзя отменить: отмена возвращается после её завершения и освобождения handle.</remarks>
    public sealed class AddressablesUpdateService : IDisposable
    {
        private UniTaskCompletionSource _initialization;
        private bool _isInitialized;
        private bool _isOperationRunning;
        private bool _hasStartedContentLoading;
        private bool _isDisposed;

        public bool IsInitialized => _isInitialized;
        public bool HasStartedContentLoading => _hasStartedContentLoading;

        public async UniTask InitializeAsync(CancellationToken cancellationToken = default)
        {
            await UniTask.SwitchToMainThread(cancellationToken);
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            if (_initialization == null)
            {
                _initialization = new UniTaskCompletionSource();
                InitializeCoreAsync(CancellationToken.None).Forget();
            }

            // Отмена одного ожидателя не отменяет общую инициализацию остальных сервисов.
            await _initialization.Task.AttachExternalCancellation(cancellationToken);
            ThrowIfDisposed();
        }

        public async UniTask<IReadOnlyList<string>> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
        {
            List<string> catalogs = await RunOperationAsync(
                () => Addressables.CheckForCatalogUpdates(autoReleaseHandle: false),
                requiresStartup: true,
                cancellationToken
            );

            return catalogs.ToArray();
        }

        public async UniTask UpdateCatalogsAsync(
            IEnumerable<string> catalogs = null,
            bool cleanBundleCache = false,
            CancellationToken cancellationToken = default
        )
        {
            await RunOperationAsync(
                () => Addressables.UpdateCatalogs(cleanBundleCache, catalogs, autoReleaseHandle: false),
                requiresStartup: true,
                cancellationToken
            );
        }

        public UniTask<long> GetDownloadSizeAsync(string key, CancellationToken cancellationToken = default)
        {
            ValidateKey(key);

            return RunOperationAsync(
                () => Addressables.GetDownloadSizeAsync(key),
                requiresStartup: false,
                cancellationToken
            );
        }

        public async UniTask DownloadDependenciesAsync(
            string key,
            IProgress<float> progress = null,
            CancellationToken cancellationToken = default
        )
        {
            ValidateKey(key);
            await EnterOperationAsync(requiresStartup: false, cancellationToken);
            AsyncOperationHandle handle = default;

            try
            {
                handle = Addressables.DownloadDependenciesAsync(key, autoReleaseHandle: false);
                Exception progressError = null;

                while (handle.IsDone == false)
                {
                    progressError = ReportProgress(handle, progress, progressError);
                    await UniTask.Yield(PlayerLoopTiming.Update, CancellationToken.None);
                }

                await handle.ToUniTask(cancellationToken: CancellationToken.None);
                progressError = ReportProgress(handle, progress, progressError);

                if (progressError != null)
                    throw progressError;

                cancellationToken.ThrowIfCancellationRequested();
                ThrowIfDisposed();
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);

                _isOperationRunning = false;
            }
        }

        public UniTask<bool> CleanBundleCacheAsync(CancellationToken cancellationToken = default)
        {
            return RunOperationAsync(
                () => Addressables.CleanBundleCache(),
                requiresStartup: true,
                cancellationToken
            );
        }

        public UniTask<bool> ClearDependencyCacheAsync(string key, CancellationToken cancellationToken = default)
        {
            ValidateKey(key);

            return RunOperationAsync(
                () => Addressables.ClearDependencyCacheAsync(key, autoReleaseHandle: false),
                requiresStartup: true,
                cancellationToken
            );
        }

        /// <summary>Закрывает окно обновления каталогов перед первой загрузкой ассета или сцены.</summary>
        public async UniTask BeginContentLoadAsync(CancellationToken cancellationToken = default)
        {
            await EnterOperationAsync(requiresStartup: false, cancellationToken);
            _hasStartedContentLoading = true;
            _isOperationRunning = false;
        }

        public void Dispose()
        {
            // Владельцы начатых операций завершат ожидание и освободят свои handles в finally.
            _isDisposed = true;
        }

        private async UniTask InitializeCoreAsync(CancellationToken cancellationToken)
        {
            AsyncOperationHandle<IResourceLocator> handle = default;

            try
            {
                handle = Addressables.InitializeAsync(autoReleaseHandle: false);
                await handle.ToUniTask(cancellationToken: cancellationToken);
                ThrowIfDisposed();
                _isInitialized = true;
                _initialization.TrySetResult();
            }
            catch (Exception exception)
            {
                _initialization.TrySetException(exception);
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }

        private async UniTask<T> RunOperationAsync<T>(
            Func<AsyncOperationHandle<T>> startOperation,
            bool requiresStartup,
            CancellationToken cancellationToken
        )
        {
            await EnterOperationAsync(requiresStartup, cancellationToken);
            AsyncOperationHandle<T> handle = default;

            try
            {
                handle = startOperation();
                T result = await handle.ToUniTask(cancellationToken: CancellationToken.None);
                cancellationToken.ThrowIfCancellationRequested();
                ThrowIfDisposed();

                return result;
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);

                _isOperationRunning = false;
            }
        }

        private async UniTask EnterOperationAsync(bool requiresStartup, CancellationToken cancellationToken)
        {
            await InitializeAsync(cancellationToken);

            while (_isOperationRunning)
            {
                ThrowIfDisposed();
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }

            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            bool isStartupClosed = requiresStartup && _hasStartedContentLoading;

            if (isStartupClosed)
                throw new InvalidOperationException("Catalog updates and cache cleanup are allowed only before loading content.");

            _isOperationRunning = true;
        }

        private Exception ReportProgress(AsyncOperationHandle handle, IProgress<float> progress, Exception previousError)
        {
            bool canReport = progress != null && previousError == null;

            if (canReport == false)
                return previousError;

            try
            {
                float percent = handle.GetDownloadStatus().Percent;
                progress.Report(percent);

                return null;
            }
            catch (Exception exception)
            {
                // Ошибка UI не должна прервать владение незавершённой загрузкой и открыть gate раньше времени.
                return exception;
            }
        }

        private void ValidateKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("An Addressables address or label is required.", nameof(key));
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(AddressablesUpdateService));
        }
    }
}
