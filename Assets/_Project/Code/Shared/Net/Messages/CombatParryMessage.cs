using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    /// <summary>Удавшееся парирование: искры и разрешённый отклик атакующего на экране.</summary>
    /// <remarks>
    /// Отдельным сообщением, а не полем в подтверждении урона: урона в этот момент нет вовсе,
    /// и «ноль урона» в канале попаданий учил бы его читателей особому случаю.
    /// </remarks>
    public readonly struct CombatParryMessage : IBroadcast
    {
        /// <summary>Кто парировал.</summary>
        public readonly uint ParrierNetworkId;

        public readonly uint SourceNetworkId;

        /// <summary>Точка контакта.</summary>
        public readonly Vector3 Position;

        /// <remarks>
        /// По нему подтверждение узнаёт уже показанную владельцем вспышку: без тика атакующий-клиент
        /// либо ждёт круг сети, либо получает вторую вспышку поверх своей.
        /// </remarks>
        public readonly uint OriginalTick;

        public readonly bool ReactsOnSource;

        public CombatParryMessage(uint parrierNetworkId, uint sourceNetworkId, Vector3 position, uint originalTick, bool reactsOnSource = true)
        {
            ParrierNetworkId = parrierNetworkId;
            SourceNetworkId = sourceNetworkId;
            Position = position;
            OriginalTick = originalTick;
            ReactsOnSource = reactsOnSource;
        }
    }
}
