using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "CreatureWeapon", menuName = "VoxTerra/Combat/Weapon/Creature")]
    public sealed class CreatureWeaponDefinition : WeaponDefinition
    {
        public static CreatureWeaponDefinition Create(ushort id)
        {
            CreatureWeaponDefinition definition = CreateInstance<CreatureWeaponDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}
