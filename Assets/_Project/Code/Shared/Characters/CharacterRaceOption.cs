using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public sealed class CharacterRaceOption
    {
        public const byte NO_PART = 0;

        [Tooltip("Name shown in the character editor.")]
        [SerializeField] private string _name;

        [Tooltip("ID of an attachment part from the part catalog. Zero means the option adds nothing.")]
        [SerializeField] private byte _part;

        [Tooltip("Other parts this option puts in place of the usual ones after the whole body is picked, such as the torso, paws, and tail of a fur marking.")]
        [SerializeField] private CharacterPartSwap[] _partSwaps = new CharacterPartSwap[0];

        public CharacterRaceOption()
        {
        }

        public CharacterRaceOption(string name, byte part)
        {
            _name = name;
            _part = part;
        }

        public string Name => _name;
        public byte Part => _part;
        public CharacterPartSwap[] PartSwaps => _partSwaps;

        public CharacterRaceOption WithPartSwaps(CharacterPartSwap[] partSwaps)
        {
            _partSwaps = partSwaps;

            return this;
        }
    }
}
