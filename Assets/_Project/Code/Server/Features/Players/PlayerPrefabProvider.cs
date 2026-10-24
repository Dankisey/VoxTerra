using _Project.Code.Server.Net;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Managing;
using FishNet.Object;

namespace _Project.Code.Server.Features.Players
{
    public sealed class PlayerPrefabProvider
    {
        private readonly NetworkManager _network;

        private NetworkObject _prefab;
        private readonly SpawnablePrefabFinder _spawnablePrefabFinder;

        public PlayerPrefabProvider(NetworkManager network, SpawnablePrefabFinder spawnablePrefabFinderDependency)
        {
            _spawnablePrefabFinder = spawnablePrefabFinderDependency;
            _network = network;
        }

        public NetworkObject Prefab => _prefab ??= _spawnablePrefabFinder.Find<PlayerNetworkBridge>(_network);
    }
}
