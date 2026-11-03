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
    }
}
