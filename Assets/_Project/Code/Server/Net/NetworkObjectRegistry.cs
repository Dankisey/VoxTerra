using System.Collections.Generic;
using _Project.Code.Shared.Net;
using UnityEngine;

namespace _Project.Code.Server.Net
{
    /// <summary>
    /// Соответствие «сущность симуляции — сетевой объект сцены» на сервере.
    /// </summary>
    /// <remarks>
    /// Ссылка на объект Unity никогда не лежит в компоненте Entitas: состояние симуляции
    /// обязано целиком сниматься снапшотом, а ссылка на сцену этого не переживёт. Поэтому
    /// связь держит сервис, и ключ в нём — <c>NetworkId</c>, одинаковый у сервера и клиента.
    ///
    /// Хранится и <c>Transform</c>, и мост. Первый нужен, чтобы <c>NetworkTransform</c> было
    /// что реплицировать; второй — чтобы разложить по синхронизируемым полям то, что
    /// <c>NetworkTransform</c> не возит: скорость и флаг земли. Оба кладутся при спавне,
    /// чтобы не искать компонент заново на каждом тике.
    /// </remarks>
    public sealed class NetworkObjectRegistry
    {
        private readonly Dictionary<uint, Transform> _transformsByNetworkId = new Dictionary<uint, Transform>();
        private readonly Dictionary<uint, PlayerNetworkBridge> _bridgesByNetworkId = new Dictionary<uint, PlayerNetworkBridge>();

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
