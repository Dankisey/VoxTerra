using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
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
        [SerializeField] private bool _stowsInGuard;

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

        /// <summary>Ключ поиска: сущность знает номер оружия, а не ссылку.</summary>
        public ushort WeaponId => CombatDefinition.IdOf(_weapon);

        public string Name => _name;

        /// <summary>Остаётся ли оружие убранным в боевой стойке: катана — да, лук — нет.</summary>
        public bool StowsInGuard => _stowsInGuard;

        public IReadOnlyList<WeaponVisualPiece> Pieces => _pieces;
    }
}
