using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public sealed class CharacterPartSwap
    {
        [Tooltip("ID of the part the character would get without this option, such as the gender torso or a tail from the feature row.")]
        [SerializeField] private byte _from;

        [Tooltip("ID of the part drawn in its place. It must fill the same slot.")]
        [SerializeField] private byte _to;

        public CharacterPartSwap()
        {
        }

        public CharacterPartSwap(byte from, byte to)
        {
            _from = from;
            _to = to;
        }

        public byte From => _from;
        public byte To => _to;
    }
}
