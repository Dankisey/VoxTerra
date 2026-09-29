using System;
using System.Collections.Generic;
using SaintsField;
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
    public sealed class ModifyStatCombatEffectData : CombatEffectData
    {
        private const float NEUTRAL_MULTIPLIER = 1f;

        [Tooltip("Stat this modifier changes.")]
        [SerializeField] private StatDefinition _stat;

        [Tooltip("Added to the stat before the multipliers are applied.")]
        [SerializeField] private float _add;

        [Tooltip("Multiplies the stat after every addition. One leaves it alone.")]
        [SerializeField] private float _multiply = NEUTRAL_MULTIPLIER;

        [Tooltip("How long the modifier lasts, in ticks. Zero lasts until something removes it.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        [Tooltip("Whether the modifier is dropped when the target dies.")]
        [SerializeField] private bool _removeOnDeath = true;

        public ModifyStatCombatEffectData()
        {
        }

        public ModifyStatCombatEffectData(
            StatDefinition stat,
            float add,
            float multiply,
            int durationTicks,
            bool removeOnDeath = true
        )
        {
            _stat = stat;
            _add = add;
            _multiply = multiply;
            _durationTicks = durationTicks;
            _removeOnDeath = removeOnDeath;
        }

        public StatDefinition Stat => _stat;
        public float Add => _add;
        public float Multiply => _multiply;
        public int DurationTicks => _durationTicks;
        public bool RemoveOnDeath => _removeOnDeath;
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

    /// <summary>Открывает окно парирования: урон в нём гаснет, а атакующий получает ответ.</summary>
    /// <remarks>
    /// Единственное место, где урон не только применяется, но и отменяется, <b>порождая
    /// встречный эффект</b>. Ответ — обычный список эффектов, поэтому меняется в ассете, а не
    /// в коде. Ложится он на тик позже парирования: парирование судится в фиче здоровья, ниже
    /// процессоров эффектов, и выпущенный оттуда запрос в этом тике уже никто не исполнит.
    /// </remarks>
    [Serializable]
    public sealed class GrantParryCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the parry window stays open, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        [Tooltip("Effects the attacker gets when its hit is parried. They land one tick after the parry.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _replyEffects = new List<CombatEffectData>();

        public GrantParryCombatEffectData()
        {
        }

        public GrantParryCombatEffectData(int durationTicks, params CombatEffectData[] replyEffects)
        {
            _durationTicks = durationTicks;
            _replyEffects = new List<CombatEffectData>(replyEffects);
        }

        public int DurationTicks => _durationTicks;
        public IReadOnlyList<CombatEffectData> ReplyEffects => _replyEffects;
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

    /// <summary>Неуязвимость на срок: тем же числом, каким её дают рывок и защита появления.</summary>
    /// <remarks>
    /// Атом, а не статус: срок читают и фильтр урона на сервере, и клиент, решающий про
    /// косметику попадания, — оба из <c>CombatInvulnerability.UntilTick</c>. Статус пришлось бы
    /// разбирать обоим отдельно.
    /// </remarks>
    [Serializable]
    public sealed class GrantInvulnerabilityCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the target cannot be hurt, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        public GrantInvulnerabilityCombatEffectData()
        {
        }

        public GrantInvulnerabilityCombatEffectData(int durationTicks)
        {
            _durationTicks = durationTicks;
        }

        public int DurationTicks => _durationTicks;
    }

    /// <summary>Невидимость на срок: цель перестают замечать, пока она не ударит и не получит удар.</summary>
    /// <remarks>
    /// Атом по той же причине, что и неуязвимость: срок читают выбор целей, отображение
    /// и правило «урон снимает», все из <c>CombatInvisibility</c>. Снятие уроном в обе стороны —
    /// правило механики, а не поле эффекта, и живёт в <c>ApplyDamageSystem</c>.
    /// </remarks>
    [Serializable]
    public sealed class GrantInvisibilityCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the target stays unseen, in ticks. Any damage taken or dealt ends it early.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        public GrantInvisibilityCombatEffectData()
        {
        }

        public GrantInvisibilityCombatEffectData(int durationTicks)
        {
            _durationTicks = durationTicks;
        }

        public int DurationTicks => _durationTicks;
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

    /// <summary>Вампиризм — не мгновенный эффект, а окно: он ловит урон, нанесённый позже.</summary>
    /// <remarks>
    /// Иначе залп стрел не лечил бы вообще: снаряды попадают через несколько тиков, и эффект,
    /// живущий один тик, к этому моменту исчез бы.
    /// </remarks>
    [Serializable]
    public sealed class LifestealCombatEffectData : CombatEffectData
    {
        private const int DEFAULT_DURATION_TICKS = 90;

        [Tooltip("Share of the damage dealt that comes back as health.")]
        [Range(0f, 1f)] [SerializeField] private float _fraction;

        [Tooltip("How long the window catches damage, in ticks.")]
        [Min(1)] [SerializeField] private int _durationTicks = DEFAULT_DURATION_TICKS;

        public LifestealCombatEffectData()
        {
        }

        public LifestealCombatEffectData(float fraction, int durationTicks = DEFAULT_DURATION_TICKS)
        {
            _fraction = fraction;
            _durationTicks = durationTicks;
        }

        public float Fraction => _fraction;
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
    /// бафф. Снимаются и статусы, и модификаторы статов: метка — обычный <c>ModifyStat</c>.
    /// </remarks>
    [Serializable]
    public sealed class CleanseCombatEffectData : CombatEffectData
    {
    }
}
