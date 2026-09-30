using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Все данные симуляции боя в одном сериализуемом блоке.</summary>
    /// <remarks>
    /// Это не каталог отображения: здесь намеренно нет клипов, моделей и VFX. Один и тот
    /// же блок читает сервер и клиентское предсказание, а его хэш участвует в рукопожатии.
    ///
    /// <b>Списки держат ссылки на ассеты и перечисляют, что вообще существует в сессии:</b>
    /// по ним считается хэш и по ним номер из сети находит своё определение. Ассет, которого
    /// нет в списке, для игры не существует.
    /// </remarks>
    [Serializable]
    public sealed class CombatCatalogData
    {
        /// <summary>Значение буфера ввода для ассетов, сохранённых до появления поля.</summary>
        public const int DEFAULT_INPUT_BUFFER_TICKS = 15;

        private const int MIN_INPUT_BUFFER_TICKS = 1;

        [Tooltip("Every ability that exists this session. An asset missing from the list does not exist for the game.")]
        [SerializeField] private List<AbilityDefinition> _abilities = new List<AbilityDefinition>();

        [Tooltip("Every combat action that is not an ability: strikes of melee weapons, and later attacks of creatures. Numbers are shared with abilities and never repeat.")]
        [SerializeField] private List<CombatActionDefinition> _actions = new List<CombatActionDefinition>();

        [Tooltip("Every status that exists this session.")]
        [SerializeField] private List<StatusDefinition> _statuses = new List<StatusDefinition>();

        [Tooltip("Every stat that exists this session.")]
        [SerializeField] private List<StatDefinition> _stats = new List<StatDefinition>();

        [Tooltip("Every damage type that exists this session.")]
        [SerializeField] private List<DamageTypeDefinition> _damageTypes = new List<DamageTypeDefinition>();

        [Tooltip("Every weapon that exists this session, melee and ranged alike.")]
        [SerializeField] private List<WeaponDefinition> _weapons = new List<WeaponDefinition>();

        [Tooltip("Every projectile that exists this session.")]
        [SerializeField] private List<ProjectileDefinition> _projectiles = new List<ProjectileDefinition>();

        [Tooltip("Every zone that exists this session: traps, clouds and anything else that stands in the world.")]
        [SerializeField] private List<ZoneDefinition> _zones = new List<ZoneDefinition>();

        [Tooltip("Every effect set that exists this session: named groups of effects other definitions point to, like the reply to a parry.")]
        [SerializeField] private List<EffectSetDefinition> _effectSets = new List<EffectSetDefinition>();

        [Tooltip("The dodge. One for everybody, so it is not a separate asset.")]
        [SerializeField] private DodgeDefinition _dodge = DodgeDefinition.Default;

        [Tooltip("Health, regeneration and respawn. One for everybody, so it is not a separate asset.")]
        [SerializeField] private HealthDefinition _health = HealthDefinition.Default;

        /// <remarks>
        /// Число большое намеренно: окно продолжения связки открывается в самом конце удара,
        /// и нажатие в его начале обязано дождаться окна, а не пропасть — иначе остаётся
        /// одна рабочая стратегия, спам. Плата — заранее нажатый рывок тоже подождёт.
        /// </remarks>
        [Tooltip("How long a button press waits for a window in which it may run, in ticks. Long on purpose: the combo window opens at the very end of a strike, and a press made at its start must wait rather than vanish.")]
        [SerializeField, Min(1)] private int _inputBufferTicks = DEFAULT_INPUT_BUFFER_TICKS;

        public CombatCatalogData()
        {
        }

        public CombatCatalogData(
            IEnumerable<AbilityDefinition> abilities,
            IEnumerable<StatusDefinition> statuses,
            IEnumerable<StatDefinition> stats,
            IEnumerable<DamageTypeDefinition> damageTypes,
            IEnumerable<WeaponDefinition> weapons,
            IEnumerable<ProjectileDefinition> projectiles,
            IEnumerable<ZoneDefinition> zones = null,
            DodgeDefinition dodge = null,
            HealthDefinition health = null
        )
        {
            _abilities = ListOrEmpty(abilities);
            _statuses = ListOrEmpty(statuses);
            _stats = ListOrEmpty(stats);
            _damageTypes = ListOrEmpty(damageTypes);
            _weapons = ListOrEmpty(weapons);
            _projectiles = ListOrEmpty(projectiles);
            _zones = ListOrEmpty(zones);
            _dodge = dodge ?? DodgeDefinition.Default;
            _health = health ?? HealthDefinition.Default;
        }

        public IReadOnlyList<AbilityDefinition> Abilities => _abilities;

        /// <summary>Боевые действия, которые не способности: удары оружия, позже атаки существ.</summary>
        public IReadOnlyList<CombatActionDefinition> Actions => _actions;
        public IReadOnlyList<StatusDefinition> Statuses => _statuses;
        public IReadOnlyList<StatDefinition> Stats => _stats;
        public IReadOnlyList<DamageTypeDefinition> DamageTypes => _damageTypes;
        public IReadOnlyList<WeaponDefinition> Weapons => _weapons;
        public IReadOnlyList<ProjectileDefinition> Projectiles => _projectiles;
        public IReadOnlyList<ZoneDefinition> Zones => _zones;
        public IReadOnlyList<EffectSetDefinition> EffectSets => _effectSets;
        public DodgeDefinition Dodge => _dodge ?? DodgeDefinition.Default;
        public HealthDefinition Health => _health ?? HealthDefinition.Default;

        /// <summary>Сколько тиков живёт нажатие, ожидающее разрешённого окна.</summary>
        public int InputBufferTicks => _inputBufferTicks < MIN_INPUT_BUFFER_TICKS ? DEFAULT_INPUT_BUFFER_TICKS : _inputBufferTicks;

        /// <summary>Оружие ближнего боя под этим номером, или null, если номер не его.</summary>
        public MeleeWeaponDefinition MeleeWeaponById(ushort id)
        {
            return WeaponById(id) as MeleeWeaponDefinition;
        }

        /// <summary>Лук под этим номером, или null, если номер не его.</summary>
        public BowWeaponDefinition BowWeaponById(ushort id)
        {
            return WeaponById(id) as BowWeaponDefinition;
        }

        public WeaponDefinition WeaponById(ushort id)
        {
            return FindById(_weapons, id);
        }

        public ProjectileDefinition ProjectileById(ushort id)
        {
            return FindById(_projectiles, id);
        }

        public ZoneDefinition ZoneById(ushort id)
        {
            return FindById(_zones, id);
        }

        public EffectSetDefinition EffectSetById(ushort id)
        {
            return FindById(_effectSets, id);
        }

        public AbilityDefinition AbilityById(ushort id)
        {
            return FindById(_abilities, id);
        }

        /// <summary>Любое боевое действие под этим номером — удар оружия или способность.</summary>
        /// <remarks>
        /// Номер берётся из состояния действия, и по нему определение находится одним поиском,
        /// кто бы ни действовал. Номера ударов и способностей не пересекаются, это стережёт валидатор.
        /// </remarks>
        public CombatActionDefinition ActionById(ushort id)
        {
            CombatActionDefinition action = FindById(_actions, id);

            return action != null ? action : FindById(_abilities, id);
        }

        public StatusDefinition StatusById(ushort id)
        {
            return FindById(_statuses, id);
        }

        public CombatCatalogData WithEffectSets(params EffectSetDefinition[] effectSets)
        {
            _effectSets = ListOrEmpty(effectSets);

            return this;
        }

        public CombatCatalogData WithActions(params CombatActionDefinition[] actions)
        {
            _actions = ListOrEmpty(actions);

            return this;
        }

        public StatDefinition StatByKind(CombatStatKind kind)
        {
            foreach (StatDefinition stat in _stats)
            {
                if (stat != null && stat.Kind == kind)
                    return stat;
            }

            return null;
        }

        private static T FindById<T>(List<T> definitions, ushort id) where T : CombatDefinition
        {
            foreach (T definition in definitions)
            {
                if (definition != null && definition.Id == id)
                    return definition;
            }

            return null;
        }

        private static List<T> ListOrEmpty<T>(IEnumerable<T> source)
        {
            return source == null ? new List<T>() : new List<T>(source);
        }
    }
}
