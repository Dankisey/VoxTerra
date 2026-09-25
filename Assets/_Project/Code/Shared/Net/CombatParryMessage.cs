using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Удавшееся парирование — только для искр на экране.</summary>
    /// <remarks>
    /// Урон уже погашен общей симуляцией, прерывание уже выдано атакующему. Сообщение ничего
    /// не решает: без него парирование выглядит точно так же, как промах атакующего, и выучить
    /// механику нечем.
    ///
    /// Отдельным сообщением, а не полем в подтверждении урона: урона в этот момент нет вовсе,
    /// и класть «ноль урона» в канал попаданий значило бы учить его читателей особому случаю.
    /// </remarks>
    public readonly struct CombatParryMessage : IBroadcast
    {
        /// <summary>Кто парировал.</summary>
        public readonly uint TargetNetworkId;

        /// <summary>Кто получил сдачу. Ноль означает «источник уже исчез».</summary>
        public readonly uint SourceNetworkId;

        /// <summary>Где вспыхнуло: точка встречи клинков.</summary>
        public readonly Vector3 Position;

        /// <summary>Тик удара, который погасили.</summary>
        /// <remarks>
        /// По нему подтверждение узнаёт уже показанную владельцем вспышку. Без тика
        /// атакующий-клиент либо ждёт ответа сервера круг сети, либо получает вторую
        /// вспышку поверх своей.
        /// </remarks>
        public readonly uint OriginalTick;

        public CombatParryMessage(uint targetNetworkId, uint sourceNetworkId, Vector3 position, uint originalTick)
        {
            TargetNetworkId = targetNetworkId;
            SourceNetworkId = sourceNetworkId;
            Position = position;
            OriginalTick = originalTick;
        }
    }
}
