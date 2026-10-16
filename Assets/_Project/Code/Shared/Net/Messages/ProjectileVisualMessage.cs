using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    /// <summary>Авторитетный снимок стрелы только для клиентского отображения.</summary>
    public readonly struct ProjectileVisualMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint PredictionKey;

        /// <remarks>Едет номер, а не ссылка на меш: модели живут в клиентском каталоге и в хэш боевого контента не входят.</remarks>
        public readonly ushort DefinitionId;
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly float Gravity;
        public readonly float LifetimeSeconds;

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
