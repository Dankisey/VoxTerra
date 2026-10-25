using System;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [Serializable]
    public sealed class CharacterGender
    {
        [Tooltip("Name shown in the character editor.")]
        [SerializeField] private string _name;

        [Tooltip("ID of the head part from the part catalog.")]
        [SerializeField] private byte _headPart;

        [Tooltip("ID of the torso part from the part catalog.")]
        [SerializeField] private byte _torsoPart;

        public CharacterGender()
        {
        }

        public CharacterGender(string name, byte headPart, byte torsoPart)
        {
            _name = name;
            _headPart = headPart;
            _torsoPart = torsoPart;
        }

        public string Name => _name;
        public byte HeadPart => _headPart;
        public byte TorsoPart => _torsoPart;
    }
}
