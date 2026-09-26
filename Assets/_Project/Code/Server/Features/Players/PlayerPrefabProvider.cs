using System;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Object;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>
    /// Префаб берётся из коллекции FishNet, а не через Addressables: в билде это разные копии
    /// одного ассета, и объект из копии Addressables для FishNet чужой. В редакторе ошибка не видна.
    /// </remarks>
    public sealed class PlayerPrefabProvider
    {
        private readonly NetworkManager _network;

        private NetworkObject _prefab;

        public PlayerPrefabProvider(NetworkManager network)
        {
            _network = network;
        }

        public NetworkObject Prefab => _prefab ??= FindPrefab();

        private NetworkObject FindPrefab()
        {
            PrefabObjects prefabs = _network.SpawnablePrefabs;

            for (int i = 0; i < prefabs.GetObjectCount(); i++)
            {
                NetworkObject candidate = prefabs.GetObject(true, i);
                bool isPlayer = candidate != null && candidate.GetComponent<PlayerNetworkBridge>() != null;

                if (isPlayer)
                    return candidate;
            }

            throw new InvalidOperationException($"В коллекции сетевых префабов FishNet нет префаба с компонентом {nameof(PlayerNetworkBridge)}.");
        }
    }
}
