using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "MeleeWeapon", menuName = "VoxTerra/Combat/Weapon/Melee")]
    public sealed class MeleeWeaponDefinition : WeaponDefinition
    {
        [Tooltip("Strikes of the combo, in the order they follow each other.")]
        [SerializeField] private List<ComboStrike> _strikes = new List<ComboStrike>();

        public IReadOnlyList<ComboStrike> Strikes => _strikes;

        public CombatActionDefinition StrikeActionAt(int comboIndex)
        {
            bool hasStrike = comboIndex >= 0 && comboIndex < _strikes.Count && _strikes[comboIndex] != null;

            return hasStrike ? _strikes[comboIndex].Action : null;
        }

        public sealed class MeleeWeaponDefinitionCreator
        {
            public MeleeWeaponDefinition Create(ushort id, params ComboStrike[] strikes)
        {
            MeleeWeaponDefinition definition = ScriptableObject.CreateInstance<MeleeWeaponDefinition>();
            definition.SetId(id);
            definition._strikes = new List<ComboStrike>(strikes);

            return definition;
        }
    }
}
}
