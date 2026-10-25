using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    public sealed class PickedAppearance
    {
        public readonly byte[] MainParts = new byte[CharacterCatalogLimits.MAIN_SLOT_COUNT];
        public readonly List<byte> Attachments = new List<byte>();

        public Color SkinColor { get; set; }
        public Color HairColor { get; set; }
        public Color EyeColor { get; set; }
        public Color ClothingColor { get; set; }
    }
}
