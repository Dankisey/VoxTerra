using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Оружие в руке гуманоидного моба: модель из общего каталога оружия; размер позы берётся из арматуры.</summary>
    /// <remarks>Лук гоблина и дубина тролля — одна запись: какую позу играет атака, решает каталог поз действия.</remarks>
    [CreateAssetMenu(fileName = "MobWeaponVisual", menuName = "CubePG/Mobs/Mob Weapon Visual")]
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
