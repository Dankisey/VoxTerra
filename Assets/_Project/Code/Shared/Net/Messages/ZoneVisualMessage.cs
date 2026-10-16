using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    /// <summary>Появление зоны для отображения.</summary>
    /// <remarks>
    /// Размеры едут числами, хотя клиент мог бы взять их из каталога: отображению не нужно знать
    /// правил боя. По номеру определения клиентский каталог выбирает только вид области.
    /// </remarks>
    public readonly struct ZoneVisualMessage : IBroadcast
    {
        public readonly uint Key;

        public readonly ushort DefinitionId;

        /// <summary>Низ зоны, как ступни у позиции персонажа.</summary>
        public readonly Vector3 Position;

        public readonly float Radius;
        public readonly float Height;
        public readonly float LifetimeSeconds;

        public ZoneVisualMessage(
            uint key,
            ushort definitionId,
            Vector3 position,
            float radius,
            float height,
            float lifetimeSeconds
        )
        {
            Key = key;
            DefinitionId = definitionId;
            Position = position;
            Radius = radius;
            Height = height;
            LifetimeSeconds = lifetimeSeconds;
        }
    }
}
