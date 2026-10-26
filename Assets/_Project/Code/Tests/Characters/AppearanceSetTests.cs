using _Project.Code.Shared.Characters;
using NUnit.Framework;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class AppearanceSetTests
    {
        private readonly AppearancePartPicker _picker = new AppearancePartPicker();
        private readonly PickedAppearance _picked = new PickedAppearance();
        private TestCharacterCatalog _content;

        [SetUp]
        public void SetUp()
        {
            _content = new TestCharacterCatalog();
        }

        [TearDown]
        public void TearDown()
        {
            _content.Dispose();
        }

        [Test]
        public void EmptySet_HasNoRace()
        {
            Assert.IsFalse(default(AppearanceSet).HasRace);
            Assert.IsTrue(new AppearanceSet(TestCharacterCatalog.FIRST_RACE).HasRace);
        }

        [Test]
        public void With_ChangesACopy_AndLeavesTheOriginal()
        {
            AppearanceSet original = new AppearanceSet(TestCharacterCatalog.FIRST_RACE);
            AppearanceSet changed = original.WithHairstyle(2).WithClothingColor(3);

            Assert.AreEqual(0, original.Hairstyle);
            Assert.AreEqual(0, original.ClothingColor);
            Assert.AreEqual(2, changed.Hairstyle);
            Assert.AreEqual(3, changed.ClothingColor);
        }

        [Test]
        public void SameAs_DetectsEveryField()
        {
            AppearanceSet first = _content.FullFirstRaceAppearance;

            Assert.IsTrue(first.SameAs(_content.FullFirstRaceAppearance));
            Assert.IsFalse(first.SameAs(first.WithRaceId(TestCharacterCatalog.SECOND_RACE)));
            Assert.IsFalse(first.SameAs(first.WithGender(0)));
            Assert.IsFalse(first.SameAs(first.WithHairstyle(0)));
            Assert.IsFalse(first.SameAs(first.WithFace(1)));
            Assert.IsFalse(first.SameAs(first.WithFeature(1)));
            Assert.IsFalse(first.SameAs(first.WithSkinColor(0)));
            Assert.IsFalse(first.SameAs(first.WithHairColor(0)));
            Assert.IsFalse(first.SameAs(first.WithEyeColor(0)));
            Assert.IsFalse(first.SameAs(first.WithClothingColor(0)));
        }

        [Test]
        public void Pick_ChosenGender_GivesItsHeadAndTorso_AndRaceHandsAndFeet()
        {
            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));

            Assert.AreEqual(TestCharacterCatalog.HEAD, _picked.MainParts[(int)CharacterSlot.Head]);
            Assert.AreEqual(TestCharacterCatalog.SECOND_TORSO, _picked.MainParts[(int)CharacterSlot.Torso]);
            Assert.AreEqual(TestCharacterCatalog.HAND_LEFT, _picked.MainParts[(int)CharacterSlot.HandLeft]);
            Assert.AreEqual(TestCharacterCatalog.FOOT_RIGHT, _picked.MainParts[(int)CharacterSlot.FootRight]);
        }

        [Test]
        public void Pick_Options_BecomeAttachments_AndNothingOptionsAddNone()
        {
            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));
            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.LONG_HAIR, TestCharacterCatalog.FACE }, _picked.Attachments);

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithHairstyle(0), _content.Catalog, _picked));
            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.FACE }, _picked.Attachments);
        }

        [Test]
        public void Pick_PaletteIndexes_GiveRaceAndClothingColors()
        {
            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));

            Assert.AreEqual(_content.FirstRace.SkinColors[2], _picked.SkinColor);
            Assert.AreEqual(_content.FirstRace.HairColors[1], _picked.HairColor);
            Assert.AreEqual(_content.FirstRace.EyeColors[1], _picked.EyeColor);
            Assert.AreEqual(_content.Catalog.ClothingColors[3], _picked.ClothingColor);
        }

        [Test]
        public void Pick_AnythingOutsideTheCatalog_Fails()
        {
            AppearanceSet valid = _content.FullFirstRaceAppearance;

            Assert.IsFalse(_picker.TryPick(default(AppearanceSet), _content.Catalog, _picked), "no race");
            Assert.IsFalse(_picker.TryPick(valid.WithRaceId(200), _content.Catalog, _picked), "unknown race");
            Assert.IsFalse(_picker.TryPick(valid.WithGender(2), _content.Catalog, _picked), "gender");
            Assert.IsFalse(_picker.TryPick(valid.WithHairstyle(3), _content.Catalog, _picked), "hairstyle");
            Assert.IsFalse(_picker.TryPick(valid.WithFace(1), _content.Catalog, _picked), "face");
            Assert.IsFalse(_picker.TryPick(valid.WithSkinColor(3), _content.Catalog, _picked), "skin");
            Assert.IsFalse(_picker.TryPick(valid.WithHairColor(3), _content.Catalog, _picked), "hair color");
            Assert.IsFalse(_picker.TryPick(valid.WithEyeColor(2), _content.Catalog, _picked), "eyes");
            Assert.IsFalse(_picker.TryPick(valid.WithClothingColor(4), _content.Catalog, _picked), "clothing");
        }

        [Test]
        public void Pick_EmptyRow_AcceptsOnlyTheFirstIndex()
        {
            AppearanceSet valid = _content.FullFirstRaceAppearance;

            Assert.IsTrue(_picker.TryPick(valid.WithFeature(0), _content.Catalog, _picked));
            Assert.IsFalse(_picker.TryPick(valid.WithFeature(1), _content.Catalog, _picked));
        }

        [Test]
        public void Pick_Feature_IsCheckedAgainstTheChosenGender()
        {
            AppearanceSet bearded = _content.FullFirstRaceAppearance.WithGender(0).WithFeature(1);

            Assert.IsTrue(_picker.TryPick(bearded, _content.Catalog, _picked), "male beard");
            Assert.Contains(TestCharacterCatalog.LONG_HAIR, _picked.Attachments);
            Assert.IsFalse(_picker.TryPick(bearded.WithGender(1), _content.Catalog, _picked), "female has no beard");
        }
    }
}
