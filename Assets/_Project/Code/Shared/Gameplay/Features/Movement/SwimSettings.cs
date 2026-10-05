using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Числа плавания. Сервер и клиент читают один ассет.</summary>
    /// <remarks>
    /// Глубины — доли высоты тела: у мобов рост разный, а вода должна держать каждого одинаково.
    /// Скорость в воде здесь не живёт: это стат <c>SwimSpeedShare</c>, его меняют маунты и эффекты.
    /// </remarks>
    [CreateAssetMenu(fileName = "SwimSettings", menuName = "CubePG/Swim Settings")]
    public sealed class SwimSettings : ScriptableObject
    {
        [Header("Depth")]
        [Tooltip("Share of the body height under water above which the body swims instead of wading.")]
        [SerializeField, Range(0.1f, 1f)] private float _swimDepthShare = 0.6f;

        [Tooltip("Share of the body height under water at which a swimmer rests at the surface, head above water. Must be deeper than the swim depth, or the resting body would stop swimming and fall.")]
        [SerializeField, Range(0.1f, 1f)] private float _floatDepthShare = 0.7f;

        [Header("Moving up and down")]
        [Tooltip("Speed up while jump is held under water, in m/s.")]
        [SerializeField, Min(0.1f)] private float _riseSpeed = 2.5f;

        [Tooltip("Speed down while dive is held, in m/s.")]
        [SerializeField, Min(0.1f)] private float _diveSpeed = 2.5f;

        [Tooltip("Largest change of vertical speed per second while the water carries the body back to the surface, in m/s². The body stops at the surface without bobbing above it.")]
        [SerializeField, Min(0.1f)] private float _buoyancyAcceleration = 10f;

        [Header("Breath")]
        [Tooltip("Breath restored per tick above water, in ticks of breath. The full supply is a stat, Max Breath.")]
        [SerializeField, Min(1)] private int _breathRecoveryPerTick = 4;

        [Tooltip("Damage of one drowning hit once breath runs out.")]
        [SerializeField, Min(0f)] private float _drowningDamage = 10f;

        [Tooltip("Ticks between drowning hits. The first one comes this long after breath runs out.")]
        [SerializeField, Min(1)] private int _drowningPeriodTicks = 30;

        [Header("Hitbox")]
        [Tooltip("A swimmer lies along the water, so hits land on a capsule lying along the body. Height of its axis above the feet, in meters: the body lies near the surface.")]
        [SerializeField, Min(0f)] private float _lyingHitboxCenterHeight = 1.1f;

        public float SwimDepthShare => _swimDepthShare;
        public float LyingHitboxCenterHeight => _lyingHitboxCenterHeight;
        public float FloatDepthShare => _floatDepthShare;
        public float RiseSpeed => _riseSpeed;
        public float DiveSpeed => _diveSpeed;
        public float BuoyancyAcceleration => _buoyancyAcceleration;
        public int BreathRecoveryPerTick => _breathRecoveryPerTick;
        public float DrowningDamage => _drowningDamage;
        public int DrowningPeriodTicks => _drowningPeriodTicks;
    }
}
