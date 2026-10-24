using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "CreatureWeapon", menuName = "VoxTerra/Combat/Weapon/Creature")]
    public sealed class CreatureWeaponDefinition : WeaponDefinition
    {
        public sealed class CreatureWeaponDefinitionCreator
        {
            public CreatureWeaponDefinition Create(ushort id)
        {
            CreatureWeaponDefinition definition = ScriptableObject.CreateInstance<CreatureWeaponDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}
}
