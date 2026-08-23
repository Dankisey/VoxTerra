using System.Collections.Generic;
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
    /// Объект на сервере нужен ровно ради одного: чтобы <c>NetworkTransform</c> было что
    /// реплицировать. Позицию в него кладёт система синхронизации, а не сама симуляция.
    /// </remarks>
    public sealed class NetworkObjectRegistry
    {
        private readonly Dictionary<uint, Transform> _transformsByNetworkId = new Dictionary<uint, Transform>();

        public void Register(uint networkId, Transform objectTransform)
        {
            _transformsByNetworkId[networkId] = objectTransform;
        }

        public void Unregister(uint networkId)
        {
            _transformsByNetworkId.Remove(networkId);
        }

        public bool TryGet(uint networkId, out Transform objectTransform)
        {
            return _transformsByNetworkId.TryGetValue(networkId, out objectTransform);
        }
    }
}
