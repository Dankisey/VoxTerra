using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public sealed class CreatureRigSlot
    {
        [Tooltip("Slot this bone fills.")]
        [SerializeField] private CreatureBone _slot;

        [Tooltip("Name of the bone object inside the rig hierarchy.")]
        [SerializeField] private string _boneName;

        public CreatureRigSlot()
        {
        }

        public CreatureRigSlot(CreatureBone slot, string boneName)
        {
            _slot = slot;
            _boneName = boneName;
        }

        public CreatureBone Slot => _slot;

        public string BoneName => _boneName;
    }
}
