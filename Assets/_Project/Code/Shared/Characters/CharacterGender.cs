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

        [Tooltip("Options of the race's face row for this gender. Keep the same count in every gender so a gender change keeps the choice. An empty list hides the row.")]
        [SerializeField] private CharacterRaceOption[] _faces = new CharacterRaceOption[0];

        [Tooltip("Title of the feature row in the editor for this gender, such as Beard, Tusks, or Tail.")]
        [SerializeField] private string _featureTitle = "Feature";

        [Tooltip("Options of the feature row for this gender, such as beards. An empty list hides the row.")]
        [SerializeField] private CharacterRaceOption[] _features = new CharacterRaceOption[0];

        [Tooltip("Parts always present for this gender, without an editor choice, such as brows or a tail.")]
        [SerializeField] private byte[] _bodyAttachments = new byte[0];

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
        public CharacterRaceOption[] Faces => _faces;
        public string FeatureTitle => _featureTitle;
        public CharacterRaceOption[] Features => _features;
        public byte[] BodyAttachments => _bodyAttachments;

        public CharacterGender WithFaces(CharacterRaceOption[] faces)
        {
            _faces = faces;

            return this;
        }

        public CharacterGender WithFeatureTitle(string title)
        {
            _featureTitle = title;

            return this;
        }

        public CharacterGender WithFeatures(CharacterRaceOption[] features)
        {
            _features = features;

            return this;
        }

        public CharacterGender WithBodyAttachments(byte[] parts)
        {
            _bodyAttachments = parts;

            return this;
        }
    }
}
