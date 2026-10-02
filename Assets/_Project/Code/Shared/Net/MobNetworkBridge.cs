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
    }
}
