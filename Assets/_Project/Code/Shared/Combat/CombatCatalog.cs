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
    /// <b>Списки держат ссылки на ассеты, а не сами данные.</b> Каждое определение —
    /// отдельный файл, и здесь перечислено, что вообще существует в этой сессии: по этому
    /// списку считается хэш и по нему же номер из сети находит своё определение. Забыл
    /// добавить новый ассет в список — он не существует для игры, и валидация об этом
    /// не скажет, потому что искать ей негде.
    /// </remarks>
    [Serializable]
    public sealed class CombatCatalogData
    {
        /// <summary>Значение буфера ввода для ассетов, сохранённых до появления поля.</summary>
        public const int DEFAULT_INPUT_BUFFER_TICKS = 15;

        [Tooltip("Every ability that exists this session. An asset missing from the list does not exist for the game.")]
        [SerializeField] private List<AbilityDefinition> _abilities = new List<AbilityDefinition>();

        [Tooltip("Every status that exists this session.")]
        [SerializeField] private List<StatusDefinition> _statuses = new List<StatusDefinition>();

        [Tooltip("Every stat that exists this session.")]
        [SerializeField] private List<StatDefinition> _stats = new List<StatDefinition>();

        [Tooltip("Every damage type that exists this session.")]
        [SerializeField] private List<DamageTypeDefinition> _damageTypes = new List<DamageTypeDefinition>();

        [Tooltip("Every animation the presentation may be asked for this session.")]
        [SerializeField] private List<CombatAnimationDefinition> _animations = new List<CombatAnimationDefinition>();

        [Tooltip("Every weapon that exists this session, melee and ranged alike.")]
        [SerializeField] private List<WeaponDefinition> _weapons = new List<WeaponDefinition>();

        [Tooltip("Every projectile that exists this session.")]
        [SerializeField] private List<ProjectileDefinition> _projectiles = new List<ProjectileDefinition>();

        [Tooltip("The dodge. One for everybody, so it is not a separate asset.")]
        [SerializeField] private DodgeDefinition _dodge = DodgeDefinition.Default;

        [Tooltip("Health, regeneration and respawn. One for everybody, so it is not a separate asset.")]
        [SerializeField] private HealthDefinition _health = HealthDefinition.Default;

        /// <remarks>
        /// Сколько тиков помнится нажатие, которому ещё нельзя исполниться. Число большое
        /// (12 тиков, 0.4 с) намеренно: окно продолжения связки открывается в самом конце
        /// удара, и нажатие в его начале обязано дождаться окна, а не пропасть. Без длинного
        /// буфера остаётся ровно одна рабочая стратегия — спам.
        ///
        /// Плата — рывок, нажатый заранее, тоже подождёт и сработает позже. Для коммитного
        /// боя это скорее плюс, но если начнёт мешать, крутить надо здесь.
        /// </remarks>
        [Tooltip("How long a button press waits for a window in which it may run, in ticks. Long on purpose: the combo window opens at the very end of a strike, and a press made at its start must wait rather than vanish.")]
        [SerializeField, Min(1)] private int _inputBufferTicks = DEFAULT_INPUT_BUFFER_TICKS;

        public IReadOnlyList<AbilityDefinition> Abilities => _abilities;
        public IReadOnlyList<StatusDefinition> Statuses => _statuses;
        public IReadOnlyList<StatDefinition> Stats => _stats;
        public IReadOnlyList<DamageTypeDefinition> DamageTypes => _damageTypes;
        public IReadOnlyList<CombatAnimationDefinition> Animations => _animations;
        public IReadOnlyList<WeaponDefinition> Weapons => _weapons;
        public IReadOnlyList<ProjectileDefinition> Projectiles => _projectiles;
        public DodgeDefinition Dodge => _dodge ?? DodgeDefinition.Default;
        public HealthDefinition Health => _health ?? HealthDefinition.Default;

        /// <summary>Сколько тиков живёт нажатие, ожидающее разрешённого окна.</summary>
        public int InputBufferTicks => _inputBufferTicks < 1 ? DEFAULT_INPUT_BUFFER_TICKS : _inputBufferTicks;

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
            for (int i = 0; i < _weapons.Count; i++)
            {
                WeaponDefinition weapon = _weapons[i];

                if (weapon != null && weapon.Id == id)
                    return weapon;
            }

            return null;
        }

        public ProjectileDefinition ProjectileById(ushort id)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                ProjectileDefinition projectile = _projectiles[i];

                if (projectile != null && projectile.Id == id)
                    return projectile;
            }

            return null;
        }

        public AbilityDefinition AbilityById(ushort id)
        {
            for (int i = 0; i < _abilities.Count; i++)
            {
                AbilityDefinition ability = _abilities[i];

                if (ability != null && ability.Id == id)
                    return ability;
            }

            return null;
        }

        public StatusDefinition StatusById(ushort id)
        {
            for (int i = 0; i < _statuses.Count; i++)
            {
                StatusDefinition status = _statuses[i];

                if (status != null && status.Id == id)
                    return status;
            }

            return null;
        }

        public CombatAnimationDefinition AnimationById(ushort id)
        {
            for (int i = 0; i < _animations.Count; i++)
            {
                CombatAnimationDefinition animation = _animations[i];

                if (animation != null && animation.Id == id)
                    return animation;
            }

            return null;
        }

        public StatDefinition StatByKind(CombatStatKind kind)
        {
            for (int i = 0; i < _stats.Count; i++)
            {
                StatDefinition stat = _stats[i];

                if (stat != null && stat.Kind == kind)
                    return stat;
            }

            return null;
        }

        public CombatCatalogData()
        {
        }

        public CombatCatalogData(
            IEnumerable<AbilityDefinition> abilities,
            IEnumerable<StatusDefinition> statuses,
            IEnumerable<StatDefinition> stats,
            IEnumerable<DamageTypeDefinition> damageTypes,
            IEnumerable<CombatAnimationDefinition> animations,
            IEnumerable<WeaponDefinition> weapons,
            IEnumerable<ProjectileDefinition> projectiles,
            DodgeDefinition dodge = null,
            HealthDefinition health = null)
        {
            _abilities = Copy(abilities);
            _statuses = Copy(statuses);
            _stats = Copy(stats);
            _damageTypes = Copy(damageTypes);
            _animations = Copy(animations);
            _weapons = Copy(weapons);
            _projectiles = Copy(projectiles);
            _dodge = dodge ?? DodgeDefinition.Default;
            _health = health ?? HealthDefinition.Default;
        }

        private static List<T> Copy<T>(IEnumerable<T> source)
        {
            return source == null ? new List<T>() : new List<T>(source);
        }
    }

    /// <summary>Серверный ассет с боевыми числами и стабильными идентификаторами.</summary>
    [CreateAssetMenu(fileName = "CombatCatalog", menuName = "CubePG/Combat/Combat Catalog")]
    public sealed class CombatCatalog : ScriptableObject
    {
        [Header("Combat camera and aim (shared with server)")]
        [Tooltip("Geometry of the combat camera and of the aim ray. The server reads it too, which is why it does not live in the local camera settings.")]
        [SerializeField] private CombatAimParams _aim = CombatAimParams.Default;

        [Header("Combat definitions")]
        [Tooltip("Everything the combat simulation reads. Rebuilt from code by CubePG > Combat > Rebuild Combat Content.")]
        [SerializeField] private CombatCatalogData _definitions = new CombatCatalogData();

        public CombatAimParams Aim => _aim;
        public CombatCatalogData Definitions => _definitions;

        [ContextMenu("Apply M5 Baseline")]
        public void ApplyM5BaselineForAuthoring()
        {
            _aim = CombatAimParams.Default;
            _definitions = CombatCatalogDefaults.CreateM5Baseline();
        }

        /// <summary>Подменяет весь блок definition. Только для авторинга и тестов.</summary>
        /// <remarks>
        /// Нужен затем, что каталог — обычный ассет, а собрать способность из данных обязано
        /// быть возможно без единой строки кода. Тест той же дорогой проверяет, что новая
        /// комбинация эффектов работает без нового runtime-класса.
        /// </remarks>
        public void ApplyDefinitionsForAuthoring(CombatCatalogData definitions)
        {
            _definitions = definitions ?? new CombatCatalogData();
        }
    }
}
