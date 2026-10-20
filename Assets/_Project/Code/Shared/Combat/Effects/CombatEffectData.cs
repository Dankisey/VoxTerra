using System;
using _Project.Code.Shared.Combat.Definitions;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Effects
{
    /// <summary>Данные атомарного эффекта. Модуль выпускает запрос, система механики исполняет его.</summary>
    [Serializable]
    public abstract class CombatEffectData
    {
    }

    [Serializable]
    public sealed class DamageCombatEffectData : CombatEffectData
    {
        [Tooltip("Damage dealt before any multiplier.")]
        [Min(0f)] [SerializeField] private float _amount;

        [Tooltip("Kind of damage this deals.")]
        [SerializeField] private DamageTypeDefinition _damageType;

        [Tooltip("Indirect damage nobody struck for: a trap somebody stepped into, a fire still burning. It does not give away anyone hiding.")]
        [SerializeField] private bool _isIndirect;

        public DamageCombatEffectData()
        {
        }

        public DamageCombatEffectData(float amount, DamageTypeDefinition damageType, bool isIndirect = false)
        {
            _amount = amount;
            _damageType = damageType;
            _isIndirect = isIndirect;
        }

        public float Amount => _amount;
        public DamageTypeDefinition DamageType => _damageType;

        /// <summary>Урон, который никто не наносил рукой: ловушка, горение, шипы под ногами.</summary>
        /// <remarks>
        /// Флаг живёт в данных, а не выводится из вида источника: зона умеет и прямой урон —
        /// волна, накрывшая площадь в момент применения, это удар.
        /// </remarks>
        public bool IsIndirect => _isIndirect;
    }

    [Serializable]
    public sealed class HealCombatEffectData : CombatEffectData
    {
        [Tooltip("Health restored.")]
        [Min(0f)] [SerializeField] private float _amount;

        public HealCombatEffectData()
        {
        }

        public HealCombatEffectData(float amount)
        {
            _amount = amount;
        }

        public float Amount => _amount;
    }

    /// <summary>Лечение долей максимального здоровья цели на момент применения.</summary>
    [Serializable]
    public sealed class PercentHealCombatEffectData : CombatEffectData
    {
        [Tooltip("Share of maximum health restored: 0.1 restores ten percent.")]
        [Min(0f)] [SerializeField] private float _maxHealthShare;

        public PercentHealCombatEffectData()
        {
        }

        public PercentHealCombatEffectData(float maxHealthShare)
        {
            _maxHealthShare = maxHealthShare;
        }

        public float MaxHealthShare => _maxHealthShare;
    }

    [Serializable]
    public sealed class ApplyStatusCombatEffectData : CombatEffectData
    {
        private const float DEFAULT_POTENCY = 1f;

        [Tooltip("Status to put on the target.")]
        [SerializeField] private StatusDefinition _status;

        [Tooltip("Strength multiplier passed to everything the status does.")]
        [Min(0f)] [SerializeField] private float _potency = DEFAULT_POTENCY;

        public ApplyStatusCombatEffectData()
        {
        }

        public ApplyStatusCombatEffectData(StatusDefinition status, float potency = DEFAULT_POTENCY)
        {
            _status = status;
            _potency = potency;
        }

        public StatusDefinition Status => _status;
        public float Potency => _potency;
    }

    [Serializable]
    public sealed class SpawnProjectileCombatEffectData : CombatEffectData
    {
        [Tooltip("Projectile to launch.")]
        [SerializeField] private ProjectileDefinition _projectile;

        public SpawnProjectileCombatEffectData()
        {
        }

        public SpawnProjectileCombatEffectData(ProjectileDefinition projectile)
        {
            _projectile = projectile;
        }

        public ProjectileDefinition Projectile => _projectile;
    }

    /// <summary>Выстрел, чья скорость и сила растут с зарядом действия: так стреляет лук.</summary>
    /// <remarks>
    /// Отдельный вид, а не <see cref="SpawnProjectileCombatEffectData"/>: скорость и сила берутся
    /// из заряда, а целится выстрел сам — в точку под перекрестием в пределах полёта снаряда,
    /// поэтому выбор целей инструкции ему не нужен.
    /// </remarks>
    [Serializable]
    public sealed class ChargedShotCombatEffectData : CombatEffectData
    {
        private const float DEFAULT_MIN_DAMAGE_MULTIPLIER = 0.5f;
        private const float DEFAULT_MAX_DAMAGE_MULTIPLIER = 1f;

        [Tooltip("Projectile to shoot. Its own speed is not used: the charge decides it.")]
        [SerializeField] private ProjectileDefinition _projectile;

        [Tooltip("Projectile speed at the weakest charge, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minSpeed;

        [Tooltip("Projectile speed at a full charge, in meters per second.")]
        [Min(0f)] [SerializeField] private float _maxSpeed;

        [Tooltip("Damage multiplier at the weakest charge.")]
        [Min(0f)] [SerializeField] private float _minDamageMultiplier = DEFAULT_MIN_DAMAGE_MULTIPLIER;

        [Tooltip("Damage multiplier at a full charge.")]
        [Min(0f)] [SerializeField] private float _maxDamageMultiplier = DEFAULT_MAX_DAMAGE_MULTIPLIER;

        public ChargedShotCombatEffectData()
        {
        }

        public ChargedShotCombatEffectData(
            ProjectileDefinition projectile,
            float minSpeed,
            float maxSpeed,
            float minDamageMultiplier,
            float maxDamageMultiplier
        )
        {
            _projectile = projectile;
            _minSpeed = minSpeed;
            _maxSpeed = maxSpeed;
            _minDamageMultiplier = minDamageMultiplier;
            _maxDamageMultiplier = maxDamageMultiplier;
        }

        public ProjectileDefinition Projectile => _projectile;
        public float MinSpeed => _minSpeed;
        public float MaxSpeed => _maxSpeed;
        public float MinDamageMultiplier => _minDamageMultiplier;
        public float MaxDamageMultiplier => _maxDamageMultiplier;
    }

    /// <remarks>
    /// <see cref="AwayFromSource"/> — обычное отбрасывание, от ударившего к ударенному.
    /// Для цели-себя оно вырождается в ноль, поэтому всё, что двигает самого исполнителя,
    /// толкает <see cref="AlongAim"/> — туда, куда игрок целится.
    /// </remarks>
    public enum KnockbackDirectionSource : byte
    {
        AwayFromSource,
        AlongAim,

        /// <summary>Назад от прицела: отдача себе, когда удар упёрся во врага.</summary>
        AgainstAim
    }

    [Serializable]
    public sealed class KnockbackCombatEffectData : CombatEffectData
    {
        [Tooltip("Push strength in meters per second.")]
        [Min(0f)] [SerializeField] private float _force;

        [Tooltip("Where the push points: away from whoever dealt it, along the aim of the caster, or back against that aim, like recoil.")]
        [SerializeField] private KnockbackDirectionSource _direction;

        [Tooltip("How much of the push goes upward, relative to its horizontal part. Zero keeps the target on the ground; a leap needs about half.")]
        [Min(0f)] [SerializeField] private float _liftShare;

        public KnockbackCombatEffectData()
        {
        }

        public KnockbackCombatEffectData(float force)
        {
            _force = force;
        }

        public KnockbackCombatEffectData(float force, KnockbackDirectionSource direction, float liftShare)
        {
            _force = force;
            _direction = direction;
            _liftShare = liftShare;
        }

        public float Force => _force;
        public KnockbackDirectionSource Direction => _direction;

        /// <summary>Доля вертикали в толчке. Ноль оставляет цель на земле.</summary>
        /// <remarks>
        /// Отдельным числом, а не наклоном взгляда: иначе высота прыжка зависела бы от того,
        /// куда игрок смотрит, и скачок в упор под ноги превращался бы в подскок на месте.
        /// </remarks>
        public float LiftShare => _liftShare;
    }

    /// <remarks>
    /// Цель эффекту не нужна: кого зона накроет, решается в её собственных тиках, и в момент
    /// постановки там может не быть никого.
    /// </remarks>
    [Serializable]
    public sealed class SpawnZoneCombatEffectData : CombatEffectData
    {
        [Tooltip("Zone to place.")]
        [SerializeField] private ZoneDefinition _zone;

        public SpawnZoneCombatEffectData()
        {
        }

        public SpawnZoneCombatEffectData(ZoneDefinition zone)
        {
            _zone = zone;
        }

        public ZoneDefinition Zone => _zone;
    }

    [Serializable]
    public sealed class StaggerCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the target is stunned out of its action, in ticks.")]
        [Min(1)] [SerializeField] private int _durationTicks;

        public StaggerCombatEffectData()
        {
        }

        public StaggerCombatEffectData(int durationTicks)
        {
            _durationTicks = durationTicks;
        }

        public int DurationTicks => _durationTicks;
    }

    [Serializable]
    public sealed class DispelStatusCombatEffectData : CombatEffectData
    {
        [Tooltip("Status to take off the target.")]
        [SerializeField] private StatusDefinition _status;

        public DispelStatusCombatEffectData()
        {
        }

        public DispelStatusCombatEffectData(StatusDefinition status)
        {
            _status = status;
        }

        public StatusDefinition Status => _status;
    }

    /// <summary>Снимает с цели всё, что на неё навесил не союзник.</summary>
    /// <remarks>
    /// Отдельный эффект, а не список статусов: «снять отрицательное» обязано работать и с тем,
    /// чего при авторинге ещё не было. Отрицательное определяется источником, а не флагом:
    /// флаг ставили бы руками, и первая опечатка сняла бы свой бафф.
    /// </remarks>
    [Serializable]
    public sealed class CleanseCombatEffectData : CombatEffectData
    {
    }

    /// <summary>Рука существа выбирает ближайшего своего из стаи, которого можно бросить, тянется к нему и поднимает.</summary>
    /// <remarks>
    /// Цель — сам исполнитель: кого хватать, решает досягаемость руки. Сервер поз не знает, поэтому
    /// рука и точка держания — числа в осях исполнителя, а поза кисти подгоняется под них.
    /// </remarks>
    [Serializable]
    public sealed class GrabPackMemberCombatEffectData : CombatEffectData
    {
        [Tooltip("How far from the hand point the body may stand to be grabbed, in meters.")]
        [Min(0f)] [SerializeField] private float _reach;

        [Tooltip("Where the reaching hand is, from the feet in body axes: X right, Y up, Z forward.")]
        [SerializeField] private float3 _handPoint;

        [Tooltip("Where the feet of the held body hang, from the feet in body axes. The hand pose of the action holds the body here.")]
        [SerializeField] private float3 _holdPoint;

        [Tooltip("Ticks the hand takes to reach the chosen body. The body waits frozen in place meanwhile, so it cannot walk off.")]
        [Min(0)] [SerializeField] private int _reachTicks;

        [Tooltip("Ticks the hand takes to lift the body from where it stood to the hold point.")]
        [Min(1)] [SerializeField] private int _liftTicks = 1;

        [Tooltip("Action the creature switches to when the chosen body dies before the throw.")]
        [SerializeField] private CombatActionDefinition _emptyHandAction;

        public GrabPackMemberCombatEffectData()
        {
        }

        public GrabPackMemberCombatEffectData(float reach, float3 handPoint, float3 holdPoint, int reachTicks, int liftTicks, CombatActionDefinition emptyHandAction)
        {
            _reach = reach;
            _handPoint = handPoint;
            _holdPoint = holdPoint;
            _reachTicks = reachTicks;
            _liftTicks = liftTicks;
            _emptyHandAction = emptyHandAction;
        }

        public float Reach => _reach;
        public float3 HandPoint => _handPoint;
        public float3 HoldPoint => _holdPoint;
        public int ReachTicks => _reachTicks;
        public int LiftTicks => _liftTicks;
        public CombatActionDefinition EmptyHandAction => _emptyHandAction;
    }

    /// <summary>Бросает то, что держит рука, дугой в цель действия.</summary>
    /// <remarks>
    /// Брошенный остаётся существом и летит своим телом от толчка. Задетого врага бьёт набор попадания,
    /// само тело на приземлении получает набор приземления.
    /// </remarks>
    [Serializable]
    public sealed class ThrowHeldBodyCombatEffectData : CombatEffectData
    {
        [Tooltip("Angle of the throw above the ground, in degrees. The speed is picked so the arc comes down on the target.")]
        [Range(1f, 89f)] [SerializeField] private float _launchAngleDegrees = 45f;

        [Tooltip("Fastest the body leaves the hand, in m/s. A target farther or higher than this reaches is thrown short.")]
        [Min(0f)] [SerializeField] private float _maxLaunchSpeed;

        [Tooltip("Share of the way the target walks during the flight that the throw leads it by. Zero: at the target itself.")]
        [Range(0f, 1f)] [SerializeField] private float _leadShare;

        [Tooltip("The lead looks no further ahead than this many ticks of flight.")]
        [Min(0)] [SerializeField] private int _maxLeadTicks;

        [Tooltip("Effects on the first enemy the flying body touches, as if the thrower dealt them. They cannot be parried.")]
        [SerializeField] private EffectSetDefinition _hitEffects;

        [Tooltip("Effects the thrown body gets itself when it lands. Its own, so it does not turn on the thrower.")]
        [SerializeField] private EffectSetDefinition _landingEffects;

        public ThrowHeldBodyCombatEffectData()
        {
        }

        public ThrowHeldBodyCombatEffectData(float launchAngleDegrees, float maxLaunchSpeed, EffectSetDefinition hitEffects, EffectSetDefinition landingEffects)
        {
            _launchAngleDegrees = launchAngleDegrees;
            _maxLaunchSpeed = maxLaunchSpeed;
            _hitEffects = hitEffects;
            _landingEffects = landingEffects;
        }

        public float LaunchAngleDegrees => _launchAngleDegrees;
        public float MaxLaunchSpeed => _maxLaunchSpeed;
        public float LeadShare => _leadShare;
        public int MaxLeadTicks => _maxLeadTicks;
        public EffectSetDefinition HitEffects => _hitEffects;
        public EffectSetDefinition LandingEffects => _landingEffects;

        public ThrowHeldBodyCombatEffectData WithLead(float share, int maxTicks)
        {
            _leadShare = share;
            _maxLeadTicks = maxTicks;

            return this;
        }
    }
}
