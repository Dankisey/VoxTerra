using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    [CreateAssetMenu(fileName = "WeaponVisualCatalog", menuName = "VoxTerra/Combat/Weapon Visual Catalog")]
    public sealed class WeaponVisualCatalog : ScriptableObject
    {
        internal const string WEAPONS_FIELD = nameof(_weapons);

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

        public void ApplyWeaponForAuthoring(WeaponVisual visual)
        {
            _weapons.RemoveAll(candidate => candidate == null || candidate.WeaponId == visual.WeaponId);
            _weapons.Add(visual);
        }
    }
}
