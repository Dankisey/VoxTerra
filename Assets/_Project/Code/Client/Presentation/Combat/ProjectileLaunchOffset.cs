using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Насколько нарисованный снаряд отстоит от серверной дуги и как быстро это расстояние уходит.</summary>
    /// <remarks>
    /// Чужой снаряд сервер присылает уже догнанным на пинг стрелка, а самого стрелка зритель видит
    /// с задержкой: точка из сообщения лежит в метрах впереди руки. Снаряд стартует из руки и за
    /// короткое время садится на дугу. Остаток убывает как (1 − доля)²: быстрее всего в первые кадры,
    /// а на дугу снаряд входит без рывка скорости.
    /// </remarks>
    public readonly struct ProjectileLaunchOffset
    {
        private const float CATCH_UP_SPEED_FACTOR = 2f;

        private readonly Vector3 _offset;
        private readonly float _catchUpSeconds;

        public ProjectileLaunchOffset(Vector3 offset, float catchUpSeconds)
        {
            _offset = offset;
            _catchUpSeconds = catchUpSeconds;
        }

        /// <summary>Снаряд, нарисованный прямо на дуге.</summary>
        public static ProjectileLaunchOffset None => new ProjectileLaunchOffset(Vector3.zero, 0f);

        /// <summary>Смещение от дуги через <paramref name="elapsedSeconds"/> после старта.</summary>
        public Vector3 At(float elapsedSeconds)
        {
            float remainingShare = RemainingShareAt(elapsedSeconds);

            return _offset * (remainingShare * remainingShare);
        }

        /// <summary>Скорость, с которой смещение убывает: её добавляют к скорости дуги, чтобы снаряд смотрел туда, куда летит на экране.</summary>
        public Vector3 VelocityAt(float elapsedSeconds)
        {
            float remainingShare = RemainingShareAt(elapsedSeconds);

            if (remainingShare <= 0f)
                return Vector3.zero;

            return -_offset * (CATCH_UP_SPEED_FACTOR * remainingShare / _catchUpSeconds);
        }

        private float RemainingShareAt(float elapsedSeconds)
        {
            if (_catchUpSeconds <= 0f)
                return 0f;

            float passedShare = Mathf.Clamp01(elapsedSeconds / _catchUpSeconds);

            return 1f - passedShare;
        }
    }
}
