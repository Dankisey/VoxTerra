using System;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>
    /// Спавн ждёт загрузки клиентом стартовых сцен, а не подключения: объект, заспавненный
    /// раньше, приедет туда, где ещё нет сцены, и потеряется. Хост идёт тем же путём.
    /// </remarks>
    public sealed class PlayerSpawner : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly PlayerFactory _players;

        public PlayerSpawner(NetworkManager network, PlayerFactory players)
        {
            _network = network;
            _players = players;
        }

        public void Initialize()
        {
            _network.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
            _network.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
        }

        public void Dispose()
        {
            _network.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
            _network.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer)
                _players.Create(connection);
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            bool isDisconnected = args.ConnectionState == RemoteConnectionState.Stopped;

            if (isDisconnected)
                _players.Destroy(connection.ClientId);
        }
    }
}
