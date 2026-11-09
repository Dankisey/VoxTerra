using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class DerivedSkinColorTests
    {
        private const string SKIN_PROPERTY = "_SkinColor";
        private const float TOLERANCE = 0.00001f;
        private const int PALE_FUR_TOLERANCE = 3;

        [TestCase(CharacterColorGroup.SkinLight, 0.82f, 49f / 255f, 254f / 255f)]
        [TestCase(CharacterColorGroup.SkinDark, 0.85f, 0f, 253f / 255f)]
        [TestCase(CharacterColorGroup.SkinHorn, 0.4f, 10f / 255f, 252f / 255f)]
        public void ShatteredSkin_UsesTheSameDerivedTintAsTheMesh(CharacterColorGroup group, float scale, float offset, float marker)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            Color skin = new Color(0.4f, 0.5f, 0.6f);
            properties.SetVector(SKIN_PROPERTY, skin);
            Color result = new ColorGroupPainter().ColorOf(group, 0, properties) * marker;
            Assert.That(result.r, Is.EqualTo(Mathf.Clamp01(skin.r * scale + offset)).Within(TOLERANCE));
            Assert.That(result.g, Is.EqualTo(Mathf.Clamp01(skin.g * scale + offset)).Within(TOLERANCE));
            Assert.That(result.b, Is.EqualTo(Mathf.Clamp01(skin.b * scale + offset)).Within(TOLERANCE));
        }

        [TestCase(ColorGroupPainter.PALE_FUR_STEP, 222, 224, 220)]
        [TestCase(ColorGroupPainter.PALE_FUR_SHADE_STEP, 196, 200, 200)]
        public void PaleFurOfTheDrawnGrayFur_IsCloseToTheDrawnPaleFur(int step, int red, int green, int blue)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            Color drawnFur = new Color32(142, 153, 164, 255);
            properties.SetVector(SKIN_PROPERTY, drawnFur);
            Color32 result = new ColorGroupPainter().ColorOf(CharacterColorGroup.SkinLight, step, properties);
            Assert.That(result.r, Is.EqualTo(red).Within(PALE_FUR_TOLERANCE));
            Assert.That(result.g, Is.EqualTo(green).Within(PALE_FUR_TOLERANCE));
            Assert.That(result.b, Is.EqualTo(blue).Within(PALE_FUR_TOLERANCE));
        }
    }
}
