using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Как выглядит оружие на персонаже: куски и их места в руке и убранными.</summary>
    /// <remarks>Запись находится по номеру оружия из боевого каталога — совпадение держит тест.</remarks>
    [CreateAssetMenu(fileName = "WeaponVisualCatalog", menuName = "CubePG/Combat/Weapon Visual Catalog")]
    public sealed class WeaponVisualCatalog : ScriptableObject
    {
        [Tooltip("Model set for every weapon of the combat catalog.")]
        [SerializeField] private List<WeaponVisual> _weapons = new List<WeaponVisual>();

        public IReadOnlyList<WeaponVisual> Weapons => _weapons;

        public bool TryGetWeapon(ushort id, out WeaponVisual weapon)
        {
            foreach (WeaponVisual candidate in _weapons)
            {
                if (candidate.WeaponId != id)
                    continue;

                weapon = candidate;

                return true;
            }

            weapon = null;

            return false;
        }

        /// <summary>Только для авторинга: заменяет модели того же оружия или добавляет новую запись.</summary>
        public void ApplyWeaponForAuthoring(WeaponVisual visual)
        {
            _weapons.RemoveAll(candidate => candidate == null || candidate.WeaponId == visual.WeaponId);
            _weapons.Add(visual);
        }
    }
}
