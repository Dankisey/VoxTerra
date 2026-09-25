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

        [Tooltip("Indirect damage nobody struck for: a trap somebody stepped into, a fire still burning. It does not give away anyone hiding.")]
        [SerializeField] private bool _isIndirect;

        public float Amount => _amount;
        public DamageTypeDefinition DamageType => _damageType;

        /// <summary>
        /// Непрямой ли это урон — тот, который никто не наносил рукой.
        /// </summary>
        /// <remarks>
        /// Ловушка, в которую кто-то наступил, горение, шипы под ногами: источник у такого
        /// урона есть, но удара в этот момент не было ни с одной стороны. Отсюда единственное
        /// на сегодня последствие флага — <b>непрямой урон не выводит из невидимости</b>:
        /// ни того, кто в него попал, ни того, кто его когда-то поставил.
        ///
        /// Флаг живёт в данных эффекта, а не выводится из вида источника, потому что зона
        /// умеет и прямой урон тоже: волна, накрывшая площадь в момент применения, — это
        /// удар, и прятаться после неё нельзя.
        /// </remarks>
        public bool IsIndirect => _isIndirect;

        public DamageCombatEffectData()
        {
        }

        public DamageCombatEffectData(float amount, DamageTypeDefinition damageType, bool isIndirect = false)
        {
            _amount = amount;
            _damageType = damageType;
            _isIndirect = isIndirect;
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

    /// <summary>Открывает окно парирования: урон в нём гаснет, а атакующий получает сдачи.</summary>
    /// <remarks>
    /// Ломает единственную оставшуюся однонаправленность боевого конвейера: до сих пор урон
    /// только применялся, а здесь он обязан быть отменён и <b>породить встречный эффект</b>.
    /// Порядок фич при этом не меняется — парирование живёт фильтром в фиче здоровья рядом
    /// с PvP и неуязвимостью, потому что это решение о том же самом входящем запросе.
    /// </remarks>
    [Serializable]
    public sealed class GrantParryCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the parry window stays open, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        [Tooltip("How long the attacker is stunned out of its action when its hit is parried, in ticks.")]
        [Min(0)] [SerializeField] private int _staggerTicks;

        public int DurationTicks => _durationTicks;
        public int StaggerTicks => _staggerTicks;

        public GrantParryCombatEffectData()
        {
        }

        public GrantParryCombatEffectData(int durationTicks, int staggerTicks)
        {
            _durationTicks = durationTicks;
            _staggerTicks = staggerTicks;
        }
    }

    /// <summary>Ставит зону в точку, которую выбрал targeting.</summary>
    /// <remarks>
    /// Цель этому эффекту не нужна, как и снаряду: он принадлежит самой пачке, а кого зона
    /// накроет — решается уже в её собственных тиках, и в момент постановки там может
    /// не быть никого.
    /// </remarks>
    [Serializable]
    public sealed class SpawnZoneCombatEffectData : CombatEffectData
    {
        [Tooltip("Zone to place.")]
        [SerializeField] private ZoneDefinition _zone;

        public ZoneDefinition Zone => _zone;

        public SpawnZoneCombatEffectData()
        {
        }

        public SpawnZoneCombatEffectData(ZoneDefinition zone)
        {
            _zone = zone;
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

    /// <summary>Невидимость на срок: цель перестают замечать, пока она не ударит и не получит удар.</summary>
    /// <remarks>
    /// Атом, а не статус, по той же причине, что и неуязвимость: срок читают сразу трое —
    /// выбор целей на сервере, отображение на клиенте и правило «любой урон снимает», —
    /// и все обязаны брать его из одного места (<c>CombatInvisibility</c>).
    ///
    /// Снимается невидимость <b>уроном в обе стороны</b>: и полученным, и нанесённым.
    /// Это не поле эффекта, а правило механики, и живёт оно в <c>ApplyDamageSystem</c> —
    /// там, где урон действительно списан, а не там, где его только попросили.
    /// </remarks>
    [Serializable]
    public sealed class GrantInvisibilityCombatEffectData : CombatEffectData
    {
        [Tooltip("How long the target stays unseen, in ticks. Any damage taken or dealt ends it early.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        public int DurationTicks => _durationTicks;

        public GrantInvisibilityCombatEffectData()
        {
        }

        public GrantInvisibilityCombatEffectData(int durationTicks)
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

    /// <summary>Снимает с цели всё, что на неё навесил не союзник.</summary>
    /// <remarks>
    /// Отдельный эффект, а не список статусов: «снять отрицательное» обязано работать
    /// и с тем, чего в момент авторинга ещё не существовало, иначе каждая новая помеха
    /// требовала бы правки очищающей способности.
    ///
    /// <b>Отрицательное определяется источником, а не флагом в определении.</b> Чужой
    /// множитель урона и чужое замедление снимаются, свои и союзные баффы остаются.
    /// Флаг «этот статус вредный» пришлось бы проставлять руками у каждого определения,
    /// и первая же ошибка авторинга сняла бы собственный бафф.
    ///
    /// Снимаются и статусы, и модификаторы статов: метка — обычный <c>ModifyStat</c>,
    /// и очистка, знающая только про статусы, её бы не увидела.
    /// </remarks>
    [Serializable]
    public sealed class CleanseCombatEffectData : CombatEffectData
    {
    }
}
