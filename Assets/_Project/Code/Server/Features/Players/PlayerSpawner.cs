using System;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Заводит игрока на каждое подключение и убирает его на отключение.
    /// </summary>
    /// <remarks>
    /// Спавн повешен на загрузку клиентом стартовых сцен, а не на факт подключения:
    /// объект, заспавненный раньше, приедет клиенту, у которого ещё нет сцены, и потеряется.
    /// Уборка — по состоянию соединения, потому что до неё загрузка сцен уже не дойдёт.
    ///
    /// Хост попадает сюда наравне с остальными: его локальный клиент для сервера —
    /// такое же соединение со своим <c>ClientId</c>.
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
            if (asServer == false)
                return;

            _players.Create(connection);
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped)
                return;

            _players.Destroy(connection.ClientId);
        }
    }
}
