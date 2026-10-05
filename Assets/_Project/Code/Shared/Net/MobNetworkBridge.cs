using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Метка сетевого объекта существа: по ней сервер находит префаб, а клиент — что собирать тело.</summary>
    /// <remarks>
    /// Полей и логики нет. Вид, тело, здоровье, сторона, действие для телеграфа и статусы — компоненты
    /// сущности, и их доставляет <see cref="EntityReplicator"/>: у сервера и хоста это серверная
    /// сущность, у клиента — зеркало. Отображение читает их оттуда, а не отсюда.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityReplicator))]
    public sealed class MobNetworkBridge : NetworkBehaviour
    {
        /// <summary>Некому сгладить существо между тиками, кроме самого отображения.</summary>
        /// <remarks>
        /// Так на хосте: серверный <c>NetworkTransform</c> не интерполирует, и тело прыгало бы раз в тик.
        /// У отдельного клиента его сглаживает <c>NetworkTransform</c>. То же правило, что у чужого игрока
        /// (<c>PlayerNetworkBridge.NeedsOwnSmoothing</c>); владельца у существа нет.
        /// </remarks>
        public bool NeedsOwnSmoothing => IsServerStarted;
    }
}
