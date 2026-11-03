using System.Collections.Generic;

namespace _Project.Code.Shared.Characters
{
    public sealed class PickedAppearance
    {
        public readonly byte[] MainParts = new byte[CharacterCatalogLimits.MAIN_SLOT_COUNT];
        public readonly List<byte> Attachments = new List<byte>();

        public ColorRamp SkinColor { get; set; }
        public ColorRamp HairColor { get; set; }
        public ColorRamp EyeColor { get; set; }
        public ColorRamp ClothingColor { get; set; }
    }
}
