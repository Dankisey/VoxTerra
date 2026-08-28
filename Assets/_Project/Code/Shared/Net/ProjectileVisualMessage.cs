using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Авторитетный снимок стрелы только для клиентского отображения.</summary>
    /// <remarks>
    /// Это не состояние симуляции: сервер уже создал и ведёт сущность в Entitas. Пакет
    /// нужен лишь затем, чтобы владелец связал немедленный предсказанный след со стрелой
    /// сервера, а зрители увидели её после подтверждённого выпуска.
    /// </remarks>
    public readonly struct ProjectileVisualMessage
    {
        public readonly uint SourceNetworkId;
        public readonly uint PredictionKey;
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly float Gravity;
        public readonly float LifetimeSeconds;

        public ProjectileVisualMessage(
            uint sourceNetworkId,
            uint predictionKey,
            Vector3 position,
            Vector3 velocity,
            float gravity,
            float lifetimeSeconds)
        {
            SourceNetworkId = sourceNetworkId;
            PredictionKey = predictionKey;
            Position = position;
            Velocity = velocity;
            Gravity = gravity;
            LifetimeSeconds = lifetimeSeconds;
        }
    }
}
