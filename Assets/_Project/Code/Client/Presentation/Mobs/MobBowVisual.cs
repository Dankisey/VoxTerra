using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Лук гуманоидного моба: существующие модели оружия; размер позы берётся из арматуры.</summary>
    [CreateAssetMenu(fileName = "MobBowVisual", menuName = "CubePG/Mobs/Mob Bow Visual")]
    public sealed class MobBowVisual : ScriptableObject
    {
        [Tooltip("Existing weapon models used by the player.")]
        [SerializeField] private WeaponVisualCatalog _weapons;

        [Tooltip("Bow whose model this creature holds. The creature's combat action is configured separately.")]
        [SerializeField] private BowWeaponDefinition _bow;

        public WeaponVisualCatalog Weapons => _weapons;
        public BowWeaponDefinition Bow => _bow;
        public bool IsValid => _weapons != null && _bow != null && _weapons.TryGetWeapon(_bow.Id, out WeaponVisual _);

        public void ApplyForAuthoring(WeaponVisualCatalog weapons, BowWeaponDefinition bow)
        {
            _weapons = weapons;
            _bow = bow;
        }
    }
}
