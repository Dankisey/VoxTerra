using System;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Object;

namespace _Project.Code.Server.Net
{
    /// <summary>Находит в коллекции сетевых префабов FishNet тот, на котором висит мост нужного типа.</summary>
    /// <remarks>
    /// Префаб берётся из коллекции FishNet, а не через Addressables: в билде это разные копии
    /// одного ассета, и объект из копии Addressables для FishNet чужой. В редакторе ошибка не видна.
    /// </remarks>
    public static class SpawnablePrefabFinder
    {
        public static NetworkObject Find<TBridge>(NetworkManager network) where TBridge : NetworkBehaviour
        {
            PrefabObjects prefabs = network.SpawnablePrefabs;

            for (int i = 0; i < prefabs.GetObjectCount(); i++)
            {
                NetworkObject candidate = prefabs.GetObject(true, i);
                bool hasBridge = candidate != null && candidate.GetComponent<TBridge>() != null;

                if (hasBridge)
                    return candidate;
            }

            throw new InvalidOperationException($"В коллекции сетевых префабов FishNet нет префаба с компонентом {typeof(TBridge).Name}.");
        }
    }
}
