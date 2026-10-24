using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "DamageType", menuName = "VoxTerra/Combat/Damage Type")]
    public sealed class DamageTypeDefinition : CombatDefinition
    {
        public sealed class DamageTypeDefinitionCreator
        {
            public DamageTypeDefinition Create(ushort id)
        {
            DamageTypeDefinition definition = ScriptableObject.CreateInstance<DamageTypeDefinition>();
            definition.SetId(id);

            return definition;
        }
    }
}
}
