using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Одно оружие целиком: клинок, ножны, колчан — всё, что появляется вместе с ним.</summary>
    /// <remarks>
    /// Кусков несколько, потому что оружие живёт сразу в двух местах: клинок в руке, а ножны
    /// на поясе; лук убран, а колчан всё равно на спине.
    /// </remarks>
    [Serializable]
    public sealed class WeaponVisual
    {
        [Tooltip("Weapon from the combat catalog these models belong to.")]
        [SerializeField] private WeaponDefinition _weapon;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        // Флагом, а не выводом из анимации: в стойке действия нет, и лук без флага не попадал в руку никогда.
        [Tooltip("Whether the weapon stays put away while the character stands in the combat guard. True for a katana, which waits in its sheath; false for a bow, which has no sheath at all.")]
        [FormerlySerializedAs("_stowsInGuard")] [SerializeField] private bool _isStowedInGuard;

        [Tooltip("Whether the second hand grips the weapon in the combat guard as well, not only in two-handed strikes. True for a spear held ready.")]
        [SerializeField] private bool _isTwoHandedInGuard;

        [Tooltip("How far the body turns toward the weapon side while standing in the combat guard, in degrees: plus to the right. Brings a weapon held at one side closer to the middle of the body. Zero: the body faces straight.")]
        [SerializeField] private float _guardStanceDegrees;

        [Tooltip("Separate pieces the weapon is drawn from: blade, sheath, quiver, arrow.")]
        [SerializeField] private List<WeaponVisualPiece> _pieces = new List<WeaponVisualPiece>();

        public WeaponVisual()
        {
        }

        public WeaponVisual(WeaponDefinition weapon, string name, params WeaponVisualPiece[] pieces)
        {
            _weapon = weapon;
            _name = name;
            _pieces = new List<WeaponVisualPiece>(pieces);
        }

        public WeaponDefinition Weapon => _weapon;

        public ushort WeaponId => CombatDefinition.IdOf(_weapon);

        public string Name => _name;

        public bool IsStowedInGuard => _isStowedInGuard;
        public bool IsTwoHandedInGuard => _isTwoHandedInGuard;
        public float GuardStanceDegrees => _guardStanceDegrees;

        public IReadOnlyList<WeaponVisualPiece> Pieces => _pieces;

        public WeaponVisual WithTwoHandedGuard(float stanceDegrees)
        {
            _isTwoHandedInGuard = true;
            _guardStanceDegrees = stanceDegrees;

            return this;
        }
    }
}
