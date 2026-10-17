using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    /// <summary>Начало пути кубика разлёта: скорость в стороны от середины и вверх, и срок жизни.</summary>
    /// <remarks>
    /// Статика — общая чистая формула для разлёта тела и разлёта земли; состояние ей не нужно.
    /// Каналы бросков <see cref="OUTWARD_SPEED_CHANNEL"/>, <see cref="UP_SPEED_CHANNEL"/>, <see cref="LIFETIME_CHANNEL"/>
    /// и <see cref="ANGLE_CHANNEL"/> заняты здесь: тот, кто ставит кубики, берёт для точки другие.
    /// </remarks>
    public static class ScatterLaunch
    {
        public const int OUTWARD_SPEED_CHANNEL = 4;
        public const int UP_SPEED_CHANNEL = 5;
        public const int LIFETIME_CHANNEL = 6;
        public const int ANGLE_CHANNEL = 7;

        private const float FULL_TURN = Mathf.PI * 2f;
        private const float MIN_SIDEWAYS_SQR_LENGTH = 0.0001f;

        /// <remarks>В стороны от середины и вверх, а не шаром: половина шара сразу ушла бы в землю.</remarks>
        public static Vector3 VelocityOf(Vector3 position, Vector3 center, uint seed, int index, VoxelScatterMotion motion)
        {
            Vector3 sideways = position - center;
            sideways.y = 0f;

            if (sideways.sqrMagnitude < MIN_SIDEWAYS_SQR_LENGTH)
            {
                float angle = SeededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
                sideways = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            float outwardSpeed = Mathf.Lerp(motion.MinOutwardSpeed, motion.MaxOutwardSpeed, SeededFraction.Of(seed, index, OUTWARD_SPEED_CHANNEL));
            float upSpeed = Mathf.Lerp(motion.MinUpSpeed, motion.MaxUpSpeed, SeededFraction.Of(seed, index, UP_SPEED_CHANNEL));

            return sideways.normalized * outwardSpeed + Vector3.up * upSpeed;
        }

        public static float LifetimeOf(uint seed, int index, VoxelScatterMotion motion)
        {
            float lifetimeShare = SeededFraction.Of(seed, index, LIFETIME_CHANNEL);

            return motion.LifetimeSeconds - motion.LifetimeSpreadSeconds * lifetimeShare;
        }
    }
}
