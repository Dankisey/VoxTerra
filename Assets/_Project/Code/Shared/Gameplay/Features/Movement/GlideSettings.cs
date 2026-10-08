using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Числа планера игрока. Сервер и клиент читают один ассет.</summary>
    /// <remarks>
    /// Модель энергии: скорость вдоль пути меняется на высоту и обратно, поверх пути тело снижается всегда.
    /// Углы — в градусах для инспектора; шаг переводит их в радианы.
    /// </remarks>
    [CreateAssetMenu(fileName = "GlideSettings", menuName = "CubePG/Glide Settings")]
    public sealed class GlideSettings : ScriptableObject
    {
        [Header("Opening")]
        [Tooltip("Ticks a new press of jump in the air must be held before the glider opens. Once open it stays open without holding; the next new press folds it.")]
        [SerializeField, Range(1, 60)] private int _openHoldTicks = 8;

        [Header("Crash")]
        [Tooltip("Horizontal speed a wall must take away at once for a crash, in m/s. A crash staggers the player and folds the glider; a softer touch only folds it.")]
        [SerializeField, Min(0f)] private float _crashSpeed = 10f;

        [Tooltip("Ticks of stagger after crashing into a wall. The body falls meanwhile.")]
        [SerializeField, Range(1, 300)] private int _crashStaggerTicks = 90;

        [Header("Hit")]
        [Tooltip("Effects a pilot receives a tick after direct damage lands while the glider is open. Its stagger folds the glider. Empty turns this off.")]
        [SerializeField] private EffectSetDefinition _hitEffects;

        [Header("Speed")]
        [Tooltip("Speed along the path that a glider settles at with the nose level, in m/s.")]
        [SerializeField, Min(0.1f)] private float _levelSpeed = 14f;

        [Tooltip("Speed down that is always added on top of the path, in m/s. With the nose level the glider covers level speed / sink speed meters forward per meter of height.")]
        [SerializeField, Min(0f)] private float _sinkSpeed = 2f;

        [Tooltip("Share of the gap to the level speed that the air takes away per second. Lower keeps the speed of a dive longer.")]
        [SerializeField, Min(0f)] private float _drag = 0.3f;

        [Tooltip("Pull of gravity along a sloped path, in m/s². A dive speeds the glider up and a climb slows it down by this times the slope.")]
        [SerializeField, Min(0f)] private float _pathGravity = 9.8f;

        [Tooltip("Fastest speed along the path, in m/s.")]
        [SerializeField, Min(0.1f)] private float _maxSpeed = 35f;

        [Tooltip("Slowest speed right after opening, in m/s. Opening from a standing jump would otherwise stall at once.")]
        [SerializeField, Min(0f)] private float _openingSpeed = 10f;

        [Header("Nose up and down")]
        [Tooltip("Nose angle with no forward or back key, in degrees. Positive is nose up.")]
        [SerializeField, Range(-45f, 30f)] private float _neutralPitchDegrees = 0f;

        [Tooltip("Nose angle while forward is held, in degrees. Negative: forward dives.")]
        [SerializeField, Range(-80f, 0f)] private float _divePitchDegrees = -45f;

        [Tooltip("Nose angle while back is held, in degrees. Positive: back trades speed for height.")]
        [SerializeField, Range(0f, 60f)] private float _climbPitchDegrees = 30f;

        [Tooltip("How fast the nose moves toward the wanted angle, in degrees per second.")]
        [SerializeField, Min(1f)] private float _pitchRateDegrees = 90f;

        [Header("Stall")]
        [Tooltip("Below this speed the glider stalls and the nose drops by itself, in m/s.")]
        [SerializeField, Min(0f)] private float _stallSpeed = 5f;

        [Tooltip("How much faster than the stall speed the glider must get before the player has the nose back, in m/s. Without a margin the nose would flutter at the edge.")]
        [SerializeField, Min(0f)] private float _stallRecoveryMargin = 1.5f;

        [Tooltip("Nose angle of a stalled glider, in degrees.")]
        [SerializeField, Range(-80f, 0f)] private float _stallPitchDegrees = -35f;

        [Header("Turning")]
        [Tooltip("Largest bank while left or right is held, in degrees.")]
        [SerializeField, Range(1f, 80f)] private float _maxBankDegrees = 30f;

        [Tooltip("How fast the glider banks and levels again, in degrees per second.")]
        [SerializeField, Min(1f)] private float _bankRateDegrees = 90f;

        [Tooltip("Fastest turn, in degrees per second. A bank turns faster the slower the glider flies, and a stalling glider would otherwise spin.")]
        [SerializeField, Min(1f)] private float _maxTurnRateDegrees = 90f;

        [Tooltip("Share of the speed lost per second in a full bank: the nose is pulled up to turn.")]
        [SerializeField, Min(0f)] private float _turnDrag = 0.1f;

        [Header("Wind")]
        [Tooltip("Speed up an updraft adds to an open glider, in m/s. The glider still sinks by the sink speed on top.")]
        [SerializeField, Min(0f)] private float _updraftRiseSpeed = 12f;

        [Tooltip("How fast the updraft lift builds up inside the wind and fades outside it, in m/s².")]
        [SerializeField, Min(0.1f)] private float _updraftAcceleration = 30f;

        [Header("Hitbox")]
        [Tooltip("A glider hangs face down under the wing, so the torso and head hit boxes tip forward around this height above the feet, in meters.")]
        [SerializeField, Min(0f)] private float _lyingHitboxCenterHeight = 1.1f;

        public int OpenHoldTicks => _openHoldTicks;
        public float CrashSpeed => _crashSpeed;
        public int CrashStaggerTicks => _crashStaggerTicks;
        public EffectSetDefinition HitEffects => _hitEffects;
        public float LevelSpeed => _levelSpeed;
        public float SinkSpeed => _sinkSpeed;
        public float Drag => _drag;
        public float PathGravity => _pathGravity;
        public float MaxSpeed => _maxSpeed;
        public float OpeningSpeed => _openingSpeed;
        public float NeutralPitch => Mathf.Deg2Rad * _neutralPitchDegrees;
        public float DivePitch => Mathf.Deg2Rad * _divePitchDegrees;
        public float ClimbPitch => Mathf.Deg2Rad * _climbPitchDegrees;
        public float PitchRate => Mathf.Deg2Rad * _pitchRateDegrees;
        public float StallSpeed => _stallSpeed;
        public float StallRecoveryMargin => _stallRecoveryMargin;
        public float StallPitch => Mathf.Deg2Rad * _stallPitchDegrees;
        public float MaxBank => Mathf.Deg2Rad * _maxBankDegrees;
        public float BankRate => Mathf.Deg2Rad * _bankRateDegrees;
        public float MaxTurnRate => Mathf.Deg2Rad * _maxTurnRateDegrees;
        public float TurnDrag => _turnDrag;
        public float UpdraftRiseSpeed => _updraftRiseSpeed;
        public float UpdraftAcceleration => _updraftAcceleration;
        public float LyingHitboxCenterHeight => _lyingHitboxCenterHeight;
    }
}
