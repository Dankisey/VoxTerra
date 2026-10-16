using _Project.Code.Server.Net;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Managing;
using FishNet.Object;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>Ищет префаб один раз, при первом спавне: к этому моменту коллекция FishNet уже загружена.</remarks>
    public sealed class PlayerPrefabProvider
    {
        private readonly NetworkManager _network;

        private NetworkObject _prefab;

        public PlayerPrefabProvider(NetworkManager network)
        {
            _network = network;
        }

        public NetworkObject Prefab => _prefab ??= SpawnablePrefabFinder.Find<PlayerNetworkBridge>(_network);
    }
}
