using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Удавшееся парирование: искры и разрешённый отклик атакующего на экране.</summary>
    /// <remarks>
    /// Урон уже погашен общей симуляцией: ближняя атака получает ответ, снаряд отражён. Сообщение ничего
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

        /// <summary>Источник пойманной атаки; стрелок не получает прерывание от отражения.</summary>
        public readonly uint SourceNetworkId;

        /// <summary>Точка контакта пойманной атаки.</summary>
        public readonly Vector3 Position;

        /// <summary>Тик удара, который погасили.</summary>
        /// <remarks>
        /// По нему подтверждение узнаёт уже показанную владельцем вспышку. Без тика
        /// атакующий-клиент либо ждёт ответа сервера круг сети, либо получает вторую
        /// вспышку поверх своей.
        /// </remarks>
        public readonly uint OriginalTick;

        /// <summary>Ближняя атака получает косметическую отдачу; отражение снаряда не толкает стрелка.</summary>
        public readonly bool ReactsOnSource;

        public CombatParryMessage(uint targetNetworkId, uint sourceNetworkId, Vector3 position, uint originalTick, bool reactsOnSource = true)
        {
            TargetNetworkId = targetNetworkId;
            SourceNetworkId = sourceNetworkId;
            Position = position;
            OriginalTick = originalTick;
            ReactsOnSource = reactsOnSource;
        }
    }
}
