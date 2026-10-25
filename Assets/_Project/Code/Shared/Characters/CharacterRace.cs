using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [CreateAssetMenu(fileName = "CharacterRace", menuName = "VoxTerra/Character Race")]
    public sealed class CharacterRace : ScriptableObject
    {
        [Tooltip("Stable number this race is known by on the wire and in saves. Set once and never changed. Zero is reserved.")]
        [SerializeField] private byte _id;

        [Tooltip("Name shown in the character editor.")]
        [SerializeField] private string _displayName;

        [Tooltip("Head and torso for each gender, in editor order.")]
        [SerializeField] private CharacterGender[] _genders = new CharacterGender[0];

        [Header("Hands and feet")]
        [SerializeField] private byte _handLeftPart;
        [SerializeField] private byte _handRightPart;
        [SerializeField] private byte _footLeftPart;
        [SerializeField] private byte _footRightPart;

        [Header("Editor rows")]
        [Tooltip("Row title in the editor. An empty list hides the row.")]
        [SerializeField] private string _hairstyleTitle = "Hairstyle";
        [SerializeField] private CharacterRaceOption[] _hairstyles = new CharacterRaceOption[0];

        [Tooltip("Row title in the editor. An empty list hides the row.")]
        [SerializeField] private string _faceTitle = "Face";
        [SerializeField] private CharacterRaceOption[] _faces = new CharacterRaceOption[0];

        [Tooltip("Row title in the editor, such as Beard or Tail. An empty list hides the row.")]
        [SerializeField] private string _featureTitle = "Feature";
        [SerializeField] private CharacterRaceOption[] _features = new CharacterRaceOption[0];

        [Header("Palettes")]
        [Tooltip("Colors for skin voxels: head, hands, and bare feet.")]
        [SerializeField] private Color[] _skinColors = new Color[0];

        [Tooltip("Colors for hair voxels, brows included.")]
        [SerializeField] private Color[] _hairColors = new Color[0];

        [Tooltip("Colors for eye voxels. Eye whites keep their drawn color.")]
        [SerializeField] private Color[] _eyeColors = new Color[0];

        public byte Id => _id;
        public string DisplayName => _displayName;
        public CharacterGender[] Genders => _genders;
        public byte HandLeftPart => _handLeftPart;
        public byte HandRightPart => _handRightPart;
        public byte FootLeftPart => _footLeftPart;
        public byte FootRightPart => _footRightPart;
        public string HairstyleTitle => _hairstyleTitle;
        public CharacterRaceOption[] Hairstyles => _hairstyles;
        public string FaceTitle => _faceTitle;
        public CharacterRaceOption[] Faces => _faces;
        public string FeatureTitle => _featureTitle;
        public CharacterRaceOption[] Features => _features;
        public Color[] SkinColors => _skinColors;
        public Color[] HairColors => _hairColors;
        public Color[] EyeColors => _eyeColors;

        public void ApplyBodyForAuthoring(byte id, string displayName, CharacterGender[] genders, byte handLeft, byte handRight, byte footLeft, byte footRight)
        {
            _id = id;
            _displayName = displayName;
            _genders = genders;
            _handLeftPart = handLeft;
            _handRightPart = handRight;
            _footLeftPart = footLeft;
            _footRightPart = footRight;
        }

        public void ApplyOptionsForAuthoring(CharacterRaceOption[] hairstyles, CharacterRaceOption[] faces, CharacterRaceOption[] features)
        {
            _hairstyles = hairstyles;
            _faces = faces;
            _features = features;
        }

        public void ApplyPalettesForAuthoring(Color[] skinColors, Color[] hairColors, Color[] eyeColors)
        {
            _skinColors = skinColors;
            _hairColors = hairColors;
            _eyeColors = eyeColors;
        }
    }
}
