using _Project.Code.Shared.Net.Replication;
using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Shared.Net.Bridges
{
    /// <summary>Метка сетевого объекта существа: по ней сервер находит префаб, а клиент — что собирать тело.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityReplicator))]
    public sealed class MobNetworkBridge : NetworkBehaviour
    {
        /// <summary>На хосте серверный <c>NetworkTransform</c> не интерполирует: сгладить существо может только отображение.</summary>
        public bool NeedsOwnSmoothing => IsServerStarted;
    }
}
