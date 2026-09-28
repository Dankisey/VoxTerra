using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Как выглядит оружие на персонаже: куски и их места в руке и убранными.</summary>
    /// <remarks>
    /// Каталог клиентский и в хэш боевого контента не входит. Запись находится по номеру
    /// оружия из боевого каталога — совпадение держит тест.
    /// </remarks>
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
    }
}
