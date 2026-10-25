using System;
using _Project.Code.Shared.Characters;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Features.Players
{
    // Spawning before the client's scenes load loses the network object.
    public sealed class PlayerSpawner : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly PlayerFactory _players;
        private readonly AppearanceAuthority _appearance;

        public PlayerSpawner(NetworkManager network, PlayerFactory players, AppearanceAuthority appearance)
        {
            _network = network;
            _players = players;
            _appearance = appearance;
        }

        public void Initialize()
        {
            _network.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
            _network.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            _appearance.FirstAppearanceChosen += _players.Create;
        }

        public void Dispose()
        {
            _network.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
            _network.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            _appearance.FirstAppearanceChosen -= _players.Create;
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer == false)
                return;

            if (_appearance.TryLoadSaved(connection, out AppearanceSet appearance))
                _players.Create(connection, appearance);
            else
                _appearance.AskForFirstAppearance(connection);
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            bool isDisconnected = args.ConnectionState == RemoteConnectionState.Stopped;

            if (isDisconnected)
                _players.Destroy(connection.ClientId);
        }
    }
}
