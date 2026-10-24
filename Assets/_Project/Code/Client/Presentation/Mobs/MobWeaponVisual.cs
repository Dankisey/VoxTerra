using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Mobs
{
    [CreateAssetMenu(fileName = "MobWeaponVisual", menuName = "VoxTerra/Mobs/Mob Weapon Visual")]
    public sealed class MobWeaponVisual : ScriptableObject
    {
        [Tooltip("Existing weapon models used by the player.")]
        [SerializeField] private WeaponVisualCatalog _weapons;

        [Tooltip("Weapon whose model this creature holds. The creature's combat actions are configured separately.")]
        [FormerlySerializedAs("_bow")] [SerializeField] private WeaponDefinition _weapon;

        public WeaponVisualCatalog Weapons => _weapons;
        public WeaponDefinition Weapon => _weapon;
        public bool IsBow => _weapon is BowWeaponDefinition;
        public bool IsValid => _weapons != null && _weapon != null && _weapons.TryGetWeapon(_weapon.Id, out WeaponVisual _);

        public void ApplyForAuthoring(WeaponVisualCatalog weapons, WeaponDefinition weapon)
        {
            _weapons = weapons;
            _weapon = weapon;
        }
    }
}
