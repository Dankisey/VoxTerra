using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Позы всех ударов одного оружия ближнего боя.</summary>
    [Serializable]
    public sealed class MeleeWeaponAnimations
    {
        [Tooltip("Weapon these strikes belong to.")]
        [SerializeField] private MeleeWeaponDefinition _weapon;

        [Tooltip("One strike per action of the weapon, in the same order as in the weapon asset.")]
        [SerializeField] private List<StrikeAnimation> _strikes = new List<StrikeAnimation>();

        public MeleeWeaponAnimations()
        {
        }

        public MeleeWeaponAnimations(MeleeWeaponDefinition weapon, params StrikeAnimation[] strikes)
        {
            _weapon = weapon;
            _strikes = new List<StrikeAnimation>(strikes);
        }

        public MeleeWeaponDefinition Weapon => _weapon;
        public IReadOnlyList<StrikeAnimation> Strikes => _strikes;
    }
}
