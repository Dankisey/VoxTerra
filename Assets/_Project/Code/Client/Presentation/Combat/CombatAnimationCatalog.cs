using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Что показывать на каждое боевое действие. В хэш боевой симуляции не входит.</summary>
    /// <remarks>
    /// Связь идёт отсюда к бою: каталог называет, чьи это позы, а симуляция про позы не знает.
    /// Способов найти позу три — по удару оружия, по способности и по луку, — отсюда три списка.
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

        public bool TryGetStrike(MeleeWeaponDefinition weapon, int comboIndex, out StrikeAnimation strike)
        {
            strike = null;

            if (weapon == null || comboIndex < 0)
                return false;

            foreach (MeleeWeaponAnimations entry in _weapons)
            {
                if (entry == null || entry.Weapon != weapon)
                    continue;

                if (comboIndex >= entry.Strikes.Count)
                    return false;

                strike = entry.Strikes[comboIndex];

                return strike != null;
            }

            return false;
        }

        public bool TryGetBow(BowWeaponDefinition bow, out BowAnimation animation)
        {
            animation = null;

            if (bow == null)
                return false;

            foreach (BowWeaponAnimations entry in _bows)
            {
                if (entry == null || entry.Bow != bow)
                    continue;

                animation = entry.Animation;

                return animation != null;
            }

            return false;
        }

        public bool TryGetAbility(AbilityDefinition ability, out StrikeAnimation strike)
        {
            strike = null;

            if (ability == null)
                return false;

            foreach (AbilityAnimation entry in _abilities)
            {
                if (entry == null || entry.Ability != ability)
                    continue;

                strike = entry.Animation;

                return strike != null;
            }

            return false;
        }

        /// <summary>Подменяет весь состав — для авторинга и тестов.</summary>
        public void ApplyForAuthoring(
            IEnumerable<MeleeWeaponAnimations> weapons,
            IEnumerable<BowWeaponAnimations> bows,
            IEnumerable<AbilityAnimation> abilities
        )
        {
            _weapons = ListOf(weapons);
            _bows = ListOf(bows);
            _abilities = ListOf(abilities);
        }

        private static List<T> ListOf<T>(IEnumerable<T> items)
        {
            return items == null ? new List<T>() : new List<T>(items);
        }
    }
}
