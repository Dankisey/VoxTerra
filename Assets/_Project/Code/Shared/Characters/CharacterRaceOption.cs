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
    }
}
