using System;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Поза выстрела одного лука.</summary>
    [Serializable]
    public sealed class BowWeaponAnimations
    {
        [Tooltip("Bow this shot belongs to.")]
        [SerializeField] private BowWeaponDefinition _bow;

        [Tooltip("Movement of the whole shot, from the first tick of the draw to the end of the recovery.")]
        [SerializeField] private BowAnimation _animation;

        public BowWeaponAnimations()
        {
        }

        public BowWeaponAnimations(BowWeaponDefinition bow, BowAnimation animation)
        {
            _bow = bow;
            _animation = animation;
        }

        public BowWeaponDefinition Bow => _bow;
        public BowAnimation Animation => _animation;
    }
}
