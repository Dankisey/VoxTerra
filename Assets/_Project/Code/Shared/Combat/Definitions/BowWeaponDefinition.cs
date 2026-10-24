using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    [CreateAssetMenu(fileName = "BowWeapon", menuName = "VoxTerra/Combat/Weapon/Bow")]
    public sealed class BowWeaponDefinition : WeaponDefinition
    {
        [Tooltip("The combat action of a shot: drawing the string, letting it go and the arrow it shoots.")]
        [SerializeField] private CombatActionDefinition _shot;

        public CombatActionDefinition Shot => _shot;

        public sealed class BowWeaponDefinitionCreator
        {
            public BowWeaponDefinition Create(ushort id, CombatActionDefinition shot)
        {
            BowWeaponDefinition definition = ScriptableObject.CreateInstance<BowWeaponDefinition>();
            definition.SetId(id);
            definition._shot = shot;

            return definition;
        }
    }
}
}
