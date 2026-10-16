using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    /// <summary>Насколько нарисованный снаряд отстоит от серверной дуги и как быстро это расстояние уходит.</summary>
    /// <remarks>
    /// Остаток убывает как (1 − доля)²: быстрее всего в первые кадры, а на дугу снаряд входит без рывка скорости.
    /// </remarks>
    public readonly struct ProjectileLaunchOffset
    {
        private readonly Vector3 _offset;
        private readonly float _catchUpSeconds;

        public ProjectileLaunchOffset(Vector3 offset, float catchUpSeconds)
        {
            _offset = offset;
            _catchUpSeconds = catchUpSeconds;
        }

        public static ProjectileLaunchOffset None => new ProjectileLaunchOffset(Vector3.zero, 0f);

        public Vector3 At(float elapsedSeconds)
        {
            float remainingShare = RemainingShareAt(elapsedSeconds);

            return _offset * (remainingShare * remainingShare);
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
