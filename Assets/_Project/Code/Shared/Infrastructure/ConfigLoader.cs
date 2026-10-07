using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Удерживает загруженные конфиги до завершения приложения; сессия читает один снимок.</summary>
    public sealed class ConfigLoader : IDisposable
    {
        private readonly IAssetsLoader _assets;
        private readonly Dictionary<string, LoadedConfig> _configs = new();
        private readonly MainThreadAccess _mainThread = new();
        private bool _isDisposed;

        public ConfigLoader(IAssetsLoader assets)
        {
            _assets = assets;
        }

        public async UniTask<TConfig> LoadAsync<TConfig>(string address, CancellationToken cancellationToken = default)
            where TConfig : ScriptableObject
        {
            await UniTask.SwitchToMainThread(cancellationToken);
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            if (_configs.TryGetValue(address, out LoadedConfig cached))
                return Read<TConfig>(cached, address);

            AssetLease<TConfig> lease = await _assets.LoadAsync<TConfig>(address, cancellationToken);

            try
            {
                ThrowIfDisposed();
                cancellationToken.ThrowIfCancellationRequested();

                if (_configs.TryGetValue(address, out cached))
                {
                    lease.Dispose();
                    return Read<TConfig>(cached, address);
                }

                TConfig config = lease.Asset;
                _configs.Add(address, new LoadedConfig(config, lease, () => lease.IsValid));
                return config;
            }
            catch
            {
                lease.Dispose();
                throw;
            }
        }

        public TConfig GetLoaded<TConfig>(string address) where TConfig : ScriptableObject
        {
            _mainThread.Check();
            ThrowIfDisposed();

            if (_configs.TryGetValue(address, out LoadedConfig cached) == false)
                throw new InvalidOperationException($"Config '{address}' is not loaded. Start from Bootstrap scene.");

            return Read<TConfig>(cached, address);
        }

        public void Dispose()
        {
            _mainThread.Check();

            if (_isDisposed)
                return;

            _isDisposed = true;

            foreach (LoadedConfig config in _configs.Values)
                config.Lease.Dispose();

            _configs.Clear();
        }

        private TConfig Read<TConfig>(LoadedConfig config, string address) where TConfig : ScriptableObject
        {
            if (config.IsValid() == false)
                throw new ObjectDisposedException(nameof(ConfigLoader), "Config assets have been released.");

            if (config.Asset is TConfig typed)
                return typed;

            throw new InvalidOperationException($"Config '{address}' is not {typeof(TConfig).Name}.");
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(ConfigLoader));
        }

        private sealed class LoadedConfig
        {
            public readonly ScriptableObject Asset;
            public readonly IDisposable Lease;
            public readonly Func<bool> IsValid;

            public LoadedConfig(ScriptableObject asset, IDisposable lease, Func<bool> isValid)
            {
                Asset = asset;
                Lease = lease;
                IsValid = isValid;
            }
        }
    }
}
