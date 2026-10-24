using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "DamageType", menuName = "VoxTerra/Combat/Damage Type")]
    public sealed class DamageTypeDefinition : CombatDefinition
    {
        public static DamageTypeDefinition Create(ushort id)
        {
            DamageTypeDefinition definition = CreateInstance<DamageTypeDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}
