using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Оружие ближнего боя: связка ударов, идущих один за другим.</summary>
    /// <remarks>
    /// Порядок в списке и есть порядок связки: удар с номером ноль начинает её, последний
    /// её закрывает. Фазы, объём удара и эффекты живут в боевом действии каждого удара,
    /// а не в оружии, потому что у каждого удара связки они свои.
    /// </remarks>
    [CreateAssetMenu(fileName = "MeleeWeapon", menuName = "CubePG/Combat/Weapon/Melee")]
    public sealed class MeleeWeaponDefinition : WeaponDefinition
    {
        [Tooltip("Strikes of the combo, in the order they follow each other.")]
        [SerializeField] private List<ComboStrike> _strikes = new List<ComboStrike>();

        public IReadOnlyList<ComboStrike> Strikes => _strikes;

        /// <summary>Боевое действие удара с этим номером в связке, или null, если такого удара нет.</summary>
        public CombatActionDefinition StrikeActionAt(int comboIndex)
        {
            bool hasStrike = comboIndex >= 0 && comboIndex < _strikes.Count && _strikes[comboIndex] != null;

            return hasStrike ? _strikes[comboIndex].Action : null;
        }

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static MeleeWeaponDefinition Create(ushort id, params ComboStrike[] strikes)
        {
            MeleeWeaponDefinition definition = CreateInstance<MeleeWeaponDefinition>();
            definition.SetId(id);
            definition._strikes = new List<ComboStrike>(strikes);

            return definition;
        }
    }
}
