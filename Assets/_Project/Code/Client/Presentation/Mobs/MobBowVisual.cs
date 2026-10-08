using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Лук гуманоидного моба: существующие модели оружия и размер позы относительно игрока.</summary>
    [CreateAssetMenu(fileName = "MobBowVisual", menuName = "CubePG/Mobs/Mob Bow Visual")]
    public sealed class MobBowVisual : ScriptableObject
    {
        [Tooltip("Existing weapon models used by the player.")]
        [SerializeField] private WeaponVisualCatalog _weapons;

        [Tooltip("Bow whose model this creature holds. The creature's combat action is configured separately.")]
        [SerializeField] private BowWeaponDefinition _bow;

        [Tooltip("Size of the humanoid rig and its bow pose relative to the player.")]
        [Min(0.1f)] [SerializeField] private float _scale = 0.85f;

        public WeaponVisualCatalog Weapons => _weapons;
        public BowWeaponDefinition Bow => _bow;
        public float Scale => _scale;

        public bool IsValid => _weapons != null && _bow != null && _scale > 0f
            && _weapons.TryGetWeapon(_bow.Id, out WeaponVisual _);

        /// <summary>Задаёт ссылки и масштаб только при авторинге.</summary>
        public void ApplyForAuthoring(WeaponVisualCatalog weapons, BowWeaponDefinition bow, float scale)
        {
            _weapons = weapons;
            _bow = bow;
            _scale = scale;
        }
    }
}
