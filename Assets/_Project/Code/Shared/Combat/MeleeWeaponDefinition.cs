using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Оружие ближнего боя: связка ударов, идущих один за другим.</summary>
    /// <remarks>
    /// Порядок в списке и есть порядок связки: удар с номером ноль начинает её, последний
    /// её закрывает. Форма попадания и эффекты живут в самом ударе, а не в оружии, потому
    /// что у каждого удара связки они свои.
    /// </remarks>
    [CreateAssetMenu(fileName = "MeleeWeapon", menuName = "CubePG/Combat/Weapon/Melee")]
    public sealed class MeleeWeaponDefinition : WeaponDefinition
    {
        [Tooltip("Strikes of the combo, in the order they follow each other.")]
        [SerializeField] private List<CombatActionTiming> _actions = new List<CombatActionTiming>();

        public IReadOnlyList<CombatActionTiming> Actions => _actions;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static MeleeWeaponDefinition Create(ushort id, params CombatActionTiming[] actions)
        {
            MeleeWeaponDefinition definition = CreateInstance<MeleeWeaponDefinition>();
            definition.SetId(id);
            definition._actions = new List<CombatActionTiming>(actions);

            return definition;
        }
    }
}
