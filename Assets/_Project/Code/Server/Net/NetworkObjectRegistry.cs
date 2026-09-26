using System.Collections.Generic;
using _Project.Code.Shared.Net;
using UnityEngine;

namespace _Project.Code.Server.Net
{
    /// <summary>Связь «сущность — сетевой объект сцены» по <c>NetworkId</c>.</summary>
    /// <remarks>
    /// Ссылка на объект Unity не кладётся в компонент — она не переживёт снапшот. Мост хранится
    /// рядом с трансформом, чтобы не искать компонент на каждом тике.
    /// </remarks>
    public sealed class NetworkObjectRegistry
    {
        private readonly Dictionary<uint, Transform> _transformsByNetworkId = new();
        private readonly Dictionary<uint, PlayerNetworkBridge> _bridgesByNetworkId = new();

        public void Register(uint networkId, Transform objectTransform, PlayerNetworkBridge bridge)
        {
            _transformsByNetworkId[networkId] = objectTransform;
            _bridgesByNetworkId[networkId] = bridge;
        }

        public void Unregister(uint networkId)
        {
            _transformsByNetworkId.Remove(networkId);
            _bridgesByNetworkId.Remove(networkId);
        }

        public bool TryGet(uint networkId, out Transform objectTransform)
        {
            return _transformsByNetworkId.TryGetValue(networkId, out objectTransform);
        }

        public bool TryGetBridge(uint networkId, out PlayerNetworkBridge bridge)
        {
            return _bridgesByNetworkId.TryGetValue(networkId, out bridge);
        }
    }
}
