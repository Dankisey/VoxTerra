using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Server.Net
{
    /// <summary>Связь «сущность — сетевой объект сцены» по <c>NetworkId</c>.</summary>
    /// <remarks>
    /// Ссылка на объект Unity не кладётся в компонент — она не переживёт снапшот. Мост хранится
    /// рядом с трансформом, чтобы не искать компонент на каждом тике. Мосты у игрока и существа
    /// разные, а номер у них из одного пространства, поэтому реестр один: спрашивающий называет
    /// тип моста, и чужой тип отвечает «нет».
    /// </remarks>
    public sealed class NetworkObjectRegistry
    {
        private readonly Dictionary<uint, Transform> _transformsByNetworkId = new();
        private readonly Dictionary<uint, NetworkBehaviour> _bridgesByNetworkId = new();

        public void Register(uint networkId, Transform objectTransform, NetworkBehaviour bridge)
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

        public bool TryGetBridge<TBridge>(uint networkId, out TBridge bridge) where TBridge : NetworkBehaviour
        {
            bool isRegistered = _bridgesByNetworkId.TryGetValue(networkId, out NetworkBehaviour registered);
            bridge = isRegistered ? registered as TBridge : null;

            return bridge != null;
        }
    }
}
