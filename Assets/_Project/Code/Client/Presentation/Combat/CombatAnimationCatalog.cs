using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Что показывать на каждое боевое действие. Этот каталог не входит в хэш боевой симуляции.</summary>
    /// <remarks>
    /// <b>Связь идёт отсюда к бою, а не наоборот.</b> Каталог называет, какому удару, какой
    /// способности и какому луку принадлежит поза; сама симуляция про позы не знает и ни одним
    /// полем на них не ссылается. Раньше между ними стоял ассет-номер, и открытый файл
    /// «первый удар катаны» содержал одно число вместо позы — посредник убран.
    ///
    /// Списков три, потому что и способов найти позу ровно три: по удару оружия, по
    /// способности и по луку. Снаряды и статусы своих поз не имеют — показывать на них пока
    /// нечего, и пустых полей ради симметрии здесь нет.
    ///
    /// <b>Клипов здесь нет и не будет.</b> Боевые действия рисуются только кодом: траекторию
    /// клипа нельзя проверить тестом. Машинерия клипов в проекте осталась, но принадлежит
    /// отладочному пробнику, а не бою.
    /// </remarks>
    [CreateAssetMenu(fileName = "CombatAnimationCatalog", menuName = "CubePG/Combat/Animation Catalog")]
    public sealed class CombatAnimationCatalog : ScriptableObject
    {
        [Tooltip("Strikes of every melee weapon, in combo order.")]
        [SerializeField] private List<MeleeWeaponAnimations> _weapons = new List<MeleeWeaponAnimations>();

        [Tooltip("Shot of every bow.")]
        [SerializeField] private List<BowWeaponAnimations> _bows = new List<BowWeaponAnimations>();

        [Tooltip("Animation of every ability.")]
        [SerializeField] private List<AbilityAnimation> _abilities = new List<AbilityAnimation>();

        [Tooltip("How a landed hit reads on screen: hit stop, camera kick, damage numbers and the flash.")]
        [SerializeField] private CombatFeedbackSettings _feedback = new CombatFeedbackSettings();

        public IReadOnlyList<MeleeWeaponAnimations> Weapons => _weapons;
        public IReadOnlyList<BowWeaponAnimations> Bows => _bows;
        public IReadOnlyList<AbilityAnimation> Abilities => _abilities;

        public CombatFeedbackSettings Feedback
        {
            get
            {
                if (_feedback == null)
                    _feedback = new CombatFeedbackSettings();

                return _feedback;
            }
        }

        /// <summary>Находит позу удара по оружию и номеру удара в связке.</summary>
        public bool TryGetStrike(MeleeWeaponDefinition weapon, int comboIndex, out StrikeAnimation strike)
        {
            strike = null;

            if (weapon == null || comboIndex < 0)
                return false;

            for (int i = 0; i < _weapons.Count; i++)
            {
                MeleeWeaponAnimations entry = _weapons[i];

                if (entry == null || entry.Weapon != weapon)
                    continue;

                if (comboIndex >= entry.Strikes.Count)
                    return false;

                strike = entry.Strikes[comboIndex];

                return strike != null;
            }

            return false;
        }

        /// <summary>Находит позу выстрела по луку.</summary>
        public bool TryGetBow(BowWeaponDefinition bow, out BowAnimation animation)
        {
            animation = null;

            if (bow == null)
                return false;

            for (int i = 0; i < _bows.Count; i++)
            {
                BowWeaponAnimations entry = _bows[i];

                if (entry == null || entry.Bow != bow)
                    continue;

                animation = entry.Animation;

                return animation != null;
            }

            return false;
        }

        /// <summary>Находит позу способности. Способности рисуются тем же движением, что и удары.</summary>
        public bool TryGetAbility(AbilityDefinition ability, out StrikeAnimation strike)
        {
            strike = null;

            if (ability == null)
                return false;

            for (int i = 0; i < _abilities.Count; i++)
            {
                AbilityAnimation entry = _abilities[i];

                if (entry == null || entry.Ability != ability)
                    continue;

                strike = entry.Animation;

                return strike != null;
            }

            return false;
        }

        /// <summary>Подменяет весь состав. Только для авторинга и тестов.</summary>
        public void ApplyForAuthoring(
            IEnumerable<MeleeWeaponAnimations> weapons,
            IEnumerable<BowWeaponAnimations> bows,
            IEnumerable<AbilityAnimation> abilities)
        {
            _weapons = weapons == null ? new List<MeleeWeaponAnimations>() : new List<MeleeWeaponAnimations>(weapons);
            _bows = bows == null ? new List<BowWeaponAnimations>() : new List<BowWeaponAnimations>(bows);
            _abilities = abilities == null ? new List<AbilityAnimation>() : new List<AbilityAnimation>(abilities);
        }
    }

    /// <summary>Позы всех ударов одного оружия ближнего боя.</summary>
    [Serializable]
    public sealed class MeleeWeaponAnimations
    {
        [Tooltip("Weapon these strikes belong to.")]
        [SerializeField] private MeleeWeaponDefinition _weapon;

        [Tooltip("One strike per action of the weapon, in the same order as in the weapon asset.")]
        [SerializeField] private List<StrikeAnimation> _strikes = new List<StrikeAnimation>();

        public MeleeWeaponAnimations()
        {
        }

        public MeleeWeaponAnimations(MeleeWeaponDefinition weapon, params StrikeAnimation[] strikes)
        {
            _weapon = weapon;
            _strikes = new List<StrikeAnimation>(strikes);
        }

        public MeleeWeaponDefinition Weapon => _weapon;
        public IReadOnlyList<StrikeAnimation> Strikes => _strikes;
    }

    /// <summary>Поза выстрела одного лука.</summary>
    [Serializable]
    public sealed class BowWeaponAnimations
    {
        [Tooltip("Bow this shot belongs to.")]
        [SerializeField] private BowWeaponDefinition _bow;

        [Tooltip("Movement of the whole shot, from the first tick of the draw to the end of the recovery.")]
        [SerializeField] private BowAnimation _animation;

        public BowWeaponAnimations()
        {
        }

        public BowWeaponAnimations(BowWeaponDefinition bow, BowAnimation animation)
        {
            _bow = bow;
            _animation = animation;
        }

        public BowWeaponDefinition Bow => _bow;
        public BowAnimation Animation => _animation;
    }

    /// <summary>Анимация одной способности.</summary>
    [Serializable]
    public sealed class AbilityAnimation
    {
        [Tooltip("Ability this animation belongs to.")]
        [SerializeField] private AbilityDefinition _ability;

        [Tooltip("Movement of the ability. Abilities are drawn by the same arcs as strikes.")]
        [SerializeField] private StrikeAnimation _animation;

        public AbilityAnimation()
        {
        }

        public AbilityAnimation(AbilityDefinition ability, StrikeAnimation animation)
        {
            _ability = ability;
            _animation = animation;
        }

        public AbilityDefinition Ability => _ability;
        public StrikeAnimation Animation => _animation;
    }

    /// <summary>Только клиентские длительности и амплитуды обратной связи от попадания.</summary>
    [Serializable]
    public sealed class CombatFeedbackSettings
    {
        [Tooltip("How long the attacker freezes on a landed hit, in seconds.")]
        [Min(0f)] [SerializeField] private float _hitStopSeconds = 0.05f;

        [Tooltip("How far the camera of the victim kicks, in degrees.")]
        [Min(0f)] [SerializeField] private float _cameraKickDegrees = 1.75f;

        [Tooltip("How long the camera kick takes to settle, in seconds.")]
        [Min(0f)] [SerializeField] private float _cameraKickSeconds = 0.14f;

        [Tooltip("How long a damage number stays on screen, in seconds.")]
        [Min(0.001f)] [SerializeField] private float _damageNumberLifetimeSeconds = 0.9f;

        [Tooltip("How far a damage number floats up over its life, in meters.")]
        [Min(0f)] [SerializeField] private float _damageNumberRise = 0.45f;

        [Tooltip("How long the body of the victim reacts to a hit, in seconds.")]
        [Min(0.001f)] [SerializeField] private float _reactionSeconds = 0.3f;

        [Tooltip("How far the body of the victim leans away from a hit, in degrees.")]
        [Min(0f)] [SerializeField] private float _reactionLeanDegrees = 9f;

        [Tooltip("Strength of the colour flash on a hit. One is a full flash.")]
        [Range(0f, 1f)] [SerializeField] private float _flashPeak = 1f;

        [Tooltip("Colour the character flashes when hit.")]
        [SerializeField] private Color _flashColor = new Color(1f, 0.05f, 0.02f, 1f);

        [Header("States the body itself shows")]
        [Tooltip("Width of the outline around a character in a state worth seeing, in meters. Zero turns it off.")]
        [Min(0f)] [SerializeField] private float _stateOutlineWidth = 0.035f;

        [Tooltip("Colour of the outline around a character that cannot be hurt.")]
        [SerializeField] private Color _invulnerableOutlineColor = Color.white;

        [Tooltip("Colour of the outline while the parry window is open.")]
        [SerializeField] private Color _parryOutlineColor = new Color(0.35f, 0.8f, 1f, 1f);

        [Tooltip("Colour of the outline around a character somebody has marked.")]
        [SerializeField] private Color _markedOutlineColor = new Color(1f, 0.35f, 0.05f, 1f);

        [Tooltip("How ghostly an unseen character looks: grey and see-through. One is the full ghost.")]
        [Range(0f, 1f)] [SerializeField] private float _invisibleGhost = 1f;

        public float HitStopSeconds => _hitStopSeconds;
        public float CameraKickDegrees => _cameraKickDegrees;
        public float CameraKickSeconds => _cameraKickSeconds;
        public float DamageNumberLifetimeSeconds => _damageNumberLifetimeSeconds;
        public float DamageNumberRise => _damageNumberRise;
        public float ReactionSeconds => _reactionSeconds;
        public float ReactionLeanDegrees => _reactionLeanDegrees;
        public float FlashPeak => _flashPeak;
        public Color FlashColor => _flashColor;

        /// <summary>Ширина обводки состояния. Одна на все состояния — их различает цвет.</summary>
        public float StateOutlineWidth => _stateOutlineWidth;

        /// <summary>Цвет обводки у того, кого нельзя ранить.</summary>
        /// <remarks>
        /// Обводка означает ровно «неуязвим», а не «применил дым»: срок берётся из общего
        /// <c>CombatInvulnerability</c>, где источников три — защита появления, кадры рывка
        /// и выданная эффектом неуязвимость. Разводить их по виду значило бы учить игрока
        /// трём разным картинкам для одного и того же правила.
        /// </remarks>
        public Color InvulnerableOutlineColor => _invulnerableOutlineColor;

        /// <summary>Цвет обводки открытого окна парирования.</summary>
        public Color ParryOutlineColor => _parryOutlineColor;

        /// <summary>Цвет обводки помеченной цели.</summary>
        public Color MarkedOutlineColor => _markedOutlineColor;

        /// <summary>Насколько сильно невидимый персонаж уходит в серое и в прозрачность.</summary>
        public float InvisibleGhost => _invisibleGhost;
    }
}
