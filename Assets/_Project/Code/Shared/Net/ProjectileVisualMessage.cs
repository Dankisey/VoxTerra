using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Авторитетный снимок стрелы только для клиентского отображения.</summary>
    /// <remarks>
    /// Это не состояние симуляции: сервер уже создал и ведёт сущность в Entitas. Пакет
    /// нужен лишь затем, чтобы владелец связал немедленный предсказанный след со стрелой
    /// сервера, а зрители увидели её после подтверждённого выпуска.
    /// </remarks>
    public readonly struct ProjectileVisualMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint PredictionKey;

        /// <summary>Номер снаряда из боевого каталога: по нему отображение находит модель.</summary>
        /// <remarks>
        /// Едет номер, а не ссылка на меш: состав сообщения — это сеть, а модели живут
        /// в клиентском каталоге и в хэш боевого контента не входят. Без номера все снаряды
        /// рисовались одним мешем, и брошенный нож летел стрелой.
        /// </remarks>
        public readonly ushort DefinitionId;
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly float Gravity;
        public readonly float LifetimeSeconds;

        /// <summary>Отражение начинается в точке контакта, без косметического вылета из руки.</summary>
        public readonly bool StartsAtContact;

        /// <summary>Сколько ещё тиков от этого снимка снаряд летит без тяжести (<c>ProjectileFall</c>).</summary>
        public readonly int StraightTicks;

        public ProjectileVisualMessage(
            uint sourceNetworkId,
            uint predictionKey,
            ushort definitionId,
            Vector3 position,
            Vector3 velocity,
            float gravity,
            float lifetimeSeconds,
            bool startsAtContact = false,
            int straightTicks = 0
        )
        {
            SourceNetworkId = sourceNetworkId;
            PredictionKey = predictionKey;
            DefinitionId = definitionId;
            Position = position;
            Velocity = velocity;
            Gravity = gravity;
            LifetimeSeconds = lifetimeSeconds;
            StartsAtContact = startsAtContact;
            StraightTicks = straightTicks;
        }
    }
}
