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

        [Tooltip("Head, torso, faces, and features for each gender, in editor order.")]
        [SerializeField] private CharacterGender[] _genders = new CharacterGender[0];

        [Header("Hands and feet")]
        [SerializeField] private byte _handLeftPart;
        [SerializeField] private byte _handRightPart;
        [SerializeField] private byte _footLeftPart;
        [SerializeField] private byte _footRightPart;

        [Tooltip("Parts always present for this race, without an editor choice.")]
        [SerializeField] private byte[] _bodyAttachments = new byte[0];

        [Header("Editor rows")]
        [Tooltip("Row title in the editor. An empty list hides the row.")]
        [SerializeField] private string _hairstyleTitle = "Hairstyle";
        [SerializeField] private CharacterRaceOption[] _hairstyles = new CharacterRaceOption[0];

        [Tooltip("Row title in the editor, such as Eyes. Each gender lists its own face options.")]
        [SerializeField] private string _faceTitle = "Face";

        [Tooltip("Row title in the editor, such as Beard or Tail. Each gender lists its own feature options.")]
        [SerializeField] private string _featureTitle = "Feature";

        [Header("Palettes")]
        [Tooltip("Color ramps for skin voxels: head, hands, and bare feet.")]
        [SerializeField] private ColorRamp[] _skinColors = new ColorRamp[0];

        [Tooltip("Color ramps for hair voxels, brows included.")]
        [SerializeField] private ColorRamp[] _hairColors = new ColorRamp[0];

        [Tooltip("Color ramps for eye voxels. Eye whites keep their drawn color.")]
        [SerializeField] private ColorRamp[] _eyeColors = new ColorRamp[0];

        public byte Id => _id;
        public string DisplayName => _displayName;
        public CharacterGender[] Genders => _genders;
        public byte HandLeftPart => _handLeftPart;
        public byte HandRightPart => _handRightPart;
        public byte FootLeftPart => _footLeftPart;
        public byte FootRightPart => _footRightPart;
        public byte[] BodyAttachments => _bodyAttachments;
        public string HairstyleTitle => _hairstyleTitle;
        public CharacterRaceOption[] Hairstyles => _hairstyles;
        public string FaceTitle => _faceTitle;
        public string FeatureTitle => _featureTitle;
        public ColorRamp[] SkinColors => _skinColors;
        public ColorRamp[] HairColors => _hairColors;
        public ColorRamp[] EyeColors => _eyeColors;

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

        public void ApplyHairstylesForAuthoring(CharacterRaceOption[] hairstyles)
        {
            _hairstyles = hairstyles;
        }

        public void ApplyAttachmentsForAuthoring(byte[] parts)
        {
            _bodyAttachments = parts;
        }

        public void ApplyRowTitlesForAuthoring(string hairstyle, string face, string feature)
        {
            _hairstyleTitle = hairstyle;
            _faceTitle = face;
            _featureTitle = feature;
        }

        public void ApplyPalettesForAuthoring(ColorRamp[] skinColors, ColorRamp[] hairColors, ColorRamp[] eyeColors)
        {
            _skinColors = skinColors;
            _hairColors = hairColors;
            _eyeColors = eyeColors;
        }
    }
}
