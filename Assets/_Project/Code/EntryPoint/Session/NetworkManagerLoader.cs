using System;
using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;
using FishNet.Managing;

namespace _Project.Code.EntryPoint.Session
{
    // One manager lives for the whole app; FishNet moves it to DontDestroyOnLoad in Awake.
    public sealed class NetworkManagerLoader : IDisposable
    {
        public const string ADDRESS = "prefabs/network-manager";

        private readonly GameObjectFactory _factory;

        private GameObjectLease _lease;

        public NetworkManagerLoader(GameObjectFactory factory)
        {
            _factory = factory;
        }

        public NetworkManager Network { get; private set; }

        public async UniTask LoadAsync(CancellationToken cancellationToken)
        {
            if (_lease != null)
                return;

            _lease = await _factory.CreateAsync(ADDRESS, cancellationToken: cancellationToken);
            Network = _lease.Instance.GetComponent<NetworkManager>();

            if (Network == null)
                throw new InvalidOperationException($"Prefab '{ADDRESS}' has no NetworkManager.");
        }

        public void Dispose()
        {
            _lease?.Dispose();
            _lease = null;
            Network = null;
        }
    }
}
