using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Один атомарный эффект не содержит поведения: его исполняет общая система.</summary>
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

        public float Amount => _amount;
        public DamageTypeDefinition DamageType => _damageType;

        public DamageCombatEffectData()
        {
        }

        public DamageCombatEffectData(float amount, DamageTypeDefinition damageType)
        {
            _amount = amount;
            _damageType = damageType;
        }
    }

    [Serializable]
    public sealed class HealCombatEffectData : CombatEffectData
    {
        [Tooltip("Health restored.")]
        [Min(0f)] [SerializeField] private float _amount;

        public float Amount => _amount;

        public HealCombatEffectData()
        {
        }

        public HealCombatEffectData(float amount)
        {
            _amount = amount;
        }
    }

    [Serializable]
    public sealed class ApplyStatusCombatEffectData : CombatEffectData
    {
        [Tooltip("Status to put on the target.")]
        [SerializeField] private StatusDefinition _status;

        [Tooltip("Strength multiplier passed to everything the status does.")]
        [Min(0f)] [SerializeField] private float _potency = 1f;

        public StatusDefinition Status => _status;
        public float Potency => _potency;

        public ApplyStatusCombatEffectData()
        {
        }

        public ApplyStatusCombatEffectData(StatusDefinition status, float potency = 1f)
        {
            _status = status;
            _potency = potency;
        }
    }

    [Serializable]
    public sealed class ModifyStatCombatEffectData : CombatEffectData
    {
        [Tooltip("Stat this modifier changes.")]
        [SerializeField] private StatDefinition _stat;

        [Tooltip("Added to the stat before the multipliers are applied.")]
        [SerializeField] private float _add;

        [Tooltip("Multiplies the stat after every addition. One leaves it alone.")]
        [SerializeField] private float _multiply = 1f;

        [Tooltip("How long the modifier lasts, in ticks. Zero lasts until something removes it.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        [Tooltip("Whether the modifier is dropped when the target dies.")]
        [SerializeField] private bool _removeOnDeath = true;

        public StatDefinition Stat => _stat;
        public float Add => _add;
        public float Multiply => _multiply;
        public int DurationTicks => _durationTicks;
        public bool RemoveOnDeath => _removeOnDeath;

        public ModifyStatCombatEffectData()
        {
        }

        public ModifyStatCombatEffectData(
            StatDefinition stat,
            float add,
            float multiply,
            int durationTicks,
            bool removeOnDeath = true)
        {
            _stat = stat;
            _add = add;
            _multiply = multiply;
            _durationTicks = durationTicks;
            _removeOnDeath = removeOnDeath;
        }
    }

    [Serializable]
    public sealed class SpawnProjectileCombatEffectData : CombatEffectData
    {
        [Tooltip("Projectile to launch.")]
        [SerializeField] private ProjectileDefinition _projectile;

        public ProjectileDefinition Projectile => _projectile;

        public SpawnProjectileCombatEffectData()
        {
        }

        public SpawnProjectileCombatEffectData(ProjectileDefinition projectile)
        {
            _projectile = projectile;
        }
    }

    /// <summary>Откуда берётся направление толчка.</summary>
    /// <remarks>
    /// <see cref="AwayFromSource"/> — обычное отбрасывание: от того, кто ударил, к тому, кого
    /// ударили. Для цели-себя такое направление вырождается в ноль, поэтому у прыжка,
    /// рывка и всего, что двигает самого исполнителя, есть <see cref="AlongAim"/> — толчок
    /// идёт туда, куда игрок целится.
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

        public float Force => _force;
        public KnockbackDirectionSource Direction => _direction;

        /// <summary>Доля вертикали в толчке. Ноль оставляет цель на земле.</summary>
        /// <remarks>
        /// Отдельным числом, а не наклоном взгляда: иначе высота прыжка зависела бы от того,
        /// куда игрок смотрит, и скачок в упор под ноги превращался бы в подскок на месте.
        /// </remarks>
        public float LiftShare => _liftShare;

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
    }

    /// <summary>Неуязвимость на срок: тем же числом, каким её дают рывок и защита появления.</summary>
    /// <remarks>
    /// Отдельный атом, а не статус: срок неуязвимости читают сразу двое — фильтр урона
    /// на сервере и клиент, решающий, рисовать ли предсказанную косметику попадания, — и
    /// оба берут его из одного места (<c>CombatInvulnerability.UntilTick</c>). Статус пришлось
    /// бы разбирать обоим отдельно.
    /// </remarks>
    [Serializable]
    public sealed class GrantInvulnerabilityCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the target cannot be hurt, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        public int DurationTicks => _durationTicks;

        public GrantInvulnerabilityCombatEffectData()
        {
        }

        public GrantInvulnerabilityCombatEffectData(int durationTicks)
        {
            _durationTicks = durationTicks;
        }
    }

    [Serializable]
    public sealed class StaggerCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the target is stunned out of its action, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        public int DurationTicks => _durationTicks;

        public StaggerCombatEffectData()
        {
        }

        public StaggerCombatEffectData(int durationTicks)
        {
            _durationTicks = durationTicks;
        }
    }

    /// <summary>Вампиризм — не мгновенный эффект, а окно: он ловит урон, нанесённый позже.</summary>
    /// <remarks>
    /// Иначе залп из десяти стрел не лечил бы вообще: снаряды попадают через несколько тиков
    /// после применения способности, и эффект, живущий один тик, к этому моменту исчез бы.
    /// </remarks>
    [Serializable]
    public sealed class LifestealCombatEffectData : CombatEffectData
    {
        private const int DEFAULT_DURATION_TICKS = 90;

        [Tooltip("Share of the damage dealt that comes back as health.")]
        [Range(0f, 1f)] [SerializeField] private float _fraction;

        [Tooltip("How long the window catches damage, in ticks.")]
        [Min(1)] [SerializeField] private int _durationTicks = DEFAULT_DURATION_TICKS;

        public float Fraction => _fraction;
        public int DurationTicks => _durationTicks;

        public LifestealCombatEffectData()
        {
        }

        public LifestealCombatEffectData(float fraction, int durationTicks = DEFAULT_DURATION_TICKS)
        {
            _fraction = fraction;
            _durationTicks = durationTicks;
        }
    }

    [Serializable]
    public sealed class DispelStatusCombatEffectData : CombatEffectData
    {
        [Tooltip("Status to take off the target.")]
        [SerializeField] private StatusDefinition _status;

        public StatusDefinition Status => _status;

        public DispelStatusCombatEffectData()
        {
        }

        public DispelStatusCombatEffectData(StatusDefinition status)
        {
            _status = status;
        }
    }
}
