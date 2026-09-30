using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Один атомарный эффект. Поведения в нём нет: его исполняет общая система.</summary>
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

        /// <summary>Непрямой ли это урон — тот, который никто не наносил рукой.</summary>
        /// <remarks>
        /// Ловушка, горение, шипы под ногами: источник есть, а удара не было ни с одной стороны.
        /// Поэтому <b>непрямой урон не выводит из невидимости</b> ни цель, ни того, кто его
        /// поставил. Флаг живёт в данных, а не выводится из вида источника: зона умеет и прямой
        /// урон — волна, накрывшая площадь в момент применения, это удар.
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
    /// из заряда, а целится выстрел сам — в точку под перекрестием на ту дальность, которую
    /// снаряд с этой скоростью долетает. Выбор целей инструкции ему не нужен. Живёт только
    /// в инструкции действия с зарядом, и выпускает его <c>LaunchChargedShotsSystem</c>
    /// на месте, где стрела выпускалась всегда.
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

    /// <summary>Откуда берётся направление толчка.</summary>
    /// <remarks>
    /// <see cref="AwayFromSource"/> — обычное отбрасывание, от ударившего к ударенному.
    /// Для цели-себя оно вырождается в ноль, поэтому всё, что двигает самого исполнителя,
    /// толкает <see cref="AlongAim"/> — туда, куда игрок целится.
    /// </remarks>
    public enum KnockbackDirectionSource : byte
    {
        AwayFromSource,
        AlongAim
    }

    [Serializable]
    public sealed class KnockbackCombatEffectData : CombatEffectData
    {
        [Tooltip("Push strength in meters per second.")]
        [Min(0f)] [SerializeField] private float _force;

        [Tooltip("Where the push points: away from whoever dealt it, or along the aim of the caster.")]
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

    /// <summary>Ставит зону в точку, которую выбрал targeting.</summary>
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
        [Min(0)] [SerializeField] private int _durationTicks;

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
    /// чего при авторинге ещё не было. <b>Отрицательное определяется источником, а не флагом
    /// в определении</b> — флаг пришлось бы ставить руками, и первая опечатка сняла бы свой
    /// бафф. Модификаторы статов лежат в статусах и уходят вместе с ними.
    /// </remarks>
    [Serializable]
    public sealed class CleanseCombatEffectData : CombatEffectData
    {
    }
}
