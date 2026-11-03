using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class ColorGroupPainterTests
    {
        private readonly Color _base = new Color(0.9f, 0.6f, 0.5f);
        private readonly Color _first = new Color(0.8f, 0.5f, 0.4f);
        private readonly Color _second = new Color(0.7f, 0.4f, 0.3f);
        private readonly Color _third = new Color(0.6f, 0.3f, 0.2f);

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EachRampStep_ReachesTheShadedVoxels_Unchanged(int step)
        {
            ColorRamp ramp = new ColorRamp(_base, _first, _second, _third);
            PickedAppearance picked = new PickedAppearance { HairColor = ramp };
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            ColorGroupPainter painter = new ColorGroupPainter();

            painter.Write(picked, properties);

            Assert.That(painter.ColorOf(CharacterColorGroup.Hair, step, properties), Is.EqualTo(ramp.StepAt(step)));
        }

        [Test]
        public void DerivedSkinGroups_FollowTheBaseSkinColor_WhateverTheStep()
        {
            PickedAppearance picked = new PickedAppearance { SkinColor = new ColorRamp(_base, _first, _second, _third) };
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            ColorGroupPainter painter = new ColorGroupPainter();

            painter.Write(picked, properties);

            Color fromBase = painter.ColorOf(CharacterColorGroup.SkinDark, 0, properties);
            Color fromShade = painter.ColorOf(CharacterColorGroup.SkinDark, 2, properties);

            Assert.That(fromShade, Is.EqualTo(fromBase));
        }
    }
}
