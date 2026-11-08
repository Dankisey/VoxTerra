using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using NUnit.Framework;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class AppearanceSetTests
    {
        private const byte REPLACEMENT_HEAD = 11;
        private const byte UNKNOWN_PART = 200;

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
        public void Pick_HeadFace_ReplacesOnlyHead_WithoutAddingAnAttachment()
        {
            AddReplacementHead();
            _content.FirstRace.Genders[1].WithFaces(new[] { new CharacterRaceOption("Head", REPLACEMENT_HEAD) });

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));

            Assert.AreEqual(REPLACEMENT_HEAD, _picked.MainParts[(int)CharacterSlot.Head]);
            Assert.AreEqual(TestCharacterCatalog.SECOND_TORSO, _picked.MainParts[(int)CharacterSlot.Torso]);
            Assert.AreEqual(TestCharacterCatalog.HAND_LEFT, _picked.MainParts[(int)CharacterSlot.HandLeft]);
            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.LONG_HAIR }, _picked.Attachments);
        }

        [Test]
        public void Pick_AttachmentFace_AfterHeadFace_RestoresTheGenderHead()
        {
            AddReplacementHead();
            _content.FirstRace.Genders[1].WithFaces(
                new[]
                {
                    new CharacterRaceOption("Head", REPLACEMENT_HEAD),
                    new CharacterRaceOption("Eyes", TestCharacterCatalog.FACE)
                }
            );

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));
            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithFace(1), _content.Catalog, _picked));

            Assert.AreEqual(TestCharacterCatalog.HEAD, _picked.MainParts[(int)CharacterSlot.Head]);
            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.LONG_HAIR, TestCharacterCatalog.FACE }, _picked.Attachments);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Pick_NoFace_AfterHeadFace_RestoresTheGenderHead(bool emptyRow)
        {
            AddReplacementHead();
            CharacterGender gender = _content.FirstRace.Genders[1];
            gender.WithFaces(new[] { new CharacterRaceOption("Head", REPLACEMENT_HEAD) });

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));

            CharacterRaceOption[] faces = emptyRow
                ? new CharacterRaceOption[0]
                : new[] { new CharacterRaceOption("None", CharacterRaceOption.NO_PART) };
            gender.WithFaces(faces);

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));
            Assert.AreEqual(TestCharacterCatalog.HEAD, _picked.MainParts[(int)CharacterSlot.Head]);
            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.LONG_HAIR }, _picked.Attachments);
        }

        [TestCase(TestCharacterCatalog.TORSO)]
        [TestCase(UNKNOWN_PART)]
        public void Pick_WrongOrMissingFacePart_Fails(byte part)
        {
            _content.FirstRace.Genders[1].WithFaces(new[] { new CharacterRaceOption("Invalid", part) });

            Assert.IsFalse(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));
        }

        [Test]
        public void Pick_HeadAsHairstyle_Fails()
        {
            _content.FirstRace.ApplyHairstylesForAuthoring(new[] { new CharacterRaceOption("Head", TestCharacterCatalog.HEAD) });

            Assert.IsFalse(_picker.TryPick(_content.FullFirstRaceAppearance.WithHairstyle(0), _content.Catalog, _picked));
        }

        [Test]
        public void Pick_HeadAsFeature_Fails()
        {
            _content.FirstRace.Genders[1].WithFeatures(new[] { new CharacterRaceOption("Head", TestCharacterCatalog.HEAD) });

            Assert.IsFalse(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));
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

        [Test]
        public void Pick_OptionSwaps_ReplaceTheBodyPartsAndAttachmentsTheyName()
        {
            _content.FirstRace.Genders[1].WithFaces(
                new[]
                {
                    _content.MarkedFace(
                        new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_SECOND_TORSO),
                        new CharacterPartSwap(TestCharacterCatalog.HAND_LEFT, TestCharacterCatalog.MARKED_HAND_LEFT),
                        new CharacterPartSwap(TestCharacterCatalog.LONG_HAIR, TestCharacterCatalog.MARKED_LONG_HAIR)
                    )
                }
            );

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));

            Assert.AreEqual(TestCharacterCatalog.HEAD, _picked.MainParts[(int)CharacterSlot.Head]);
            Assert.AreEqual(TestCharacterCatalog.MARKED_SECOND_TORSO, _picked.MainParts[(int)CharacterSlot.Torso]);
            Assert.AreEqual(TestCharacterCatalog.MARKED_HAND_LEFT, _picked.MainParts[(int)CharacterSlot.HandLeft]);
            Assert.AreEqual(TestCharacterCatalog.HAND_RIGHT, _picked.MainParts[(int)CharacterSlot.HandRight]);
            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.MARKED_LONG_HAIR, TestCharacterCatalog.FACE }, _picked.Attachments);
        }

        [Test]
        public void Pick_SwapOfAnAttachmentThatIsNotChosen_AddsNothing()
        {
            _content.FirstRace.Genders[1].WithFaces(
                new[] { _content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.LONG_HAIR, TestCharacterCatalog.MARKED_LONG_HAIR)) }
            );

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithHairstyle(1), _content.Catalog, _picked));

            CollectionAssert.AreEqual(new[] { TestCharacterCatalog.HAIR, TestCharacterCatalog.FACE }, _picked.Attachments);
        }

        [Test]
        public void Pick_EachGender_UsesTheSwapsOfItsOwnOption()
        {
            _content.FirstRace.Genders[0].WithFaces(
                new[] { _content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.TORSO, TestCharacterCatalog.MARKED_TORSO)) }
            );
            _content.FirstRace.Genders[1].WithFaces(
                new[] { _content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_SECOND_TORSO)) }
            );

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithGender(0), _content.Catalog, _picked));
            Assert.AreEqual(TestCharacterCatalog.MARKED_TORSO, _picked.MainParts[(int)CharacterSlot.Torso]);

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithGender(1), _content.Catalog, _picked));
            Assert.AreEqual(TestCharacterCatalog.MARKED_SECOND_TORSO, _picked.MainParts[(int)CharacterSlot.Torso]);
        }

        [Test]
        public void Pick_PlainOption_AfterASwappingOne_RestoresTheUsualParts()
        {
            _content.FirstRace.Genders[1].WithFaces(
                new[]
                {
                    new CharacterRaceOption("Plain", TestCharacterCatalog.FACE),
                    _content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_SECOND_TORSO))
                }
            );

            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithFace(1), _content.Catalog, _picked));
            Assert.IsTrue(_picker.TryPick(_content.FullFirstRaceAppearance.WithFace(0), _content.Catalog, _picked));

            Assert.AreEqual(TestCharacterCatalog.SECOND_TORSO, _picked.MainParts[(int)CharacterSlot.Torso]);
        }

        [Test]
        public void Pick_SwapIntoAnotherSlot_Fails()
        {
            _content.FirstRace.Genders[1].WithFaces(
                new[] { _content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_HAND_LEFT)) }
            );

            Assert.IsFalse(_picker.TryPick(_content.FullFirstRaceAppearance, _content.Catalog, _picked));
        }

        private void AddReplacementHead()
        {
            List<CharacterPart> parts = new List<CharacterPart>(_content.Catalog.Parts)
            {
                _content.PartOf(REPLACEMENT_HEAD, CharacterSlot.Head)
            };
            List<CharacterRace> races = new List<CharacterRace>(_content.Catalog.Races);
            _content.Catalog.ApplyForAuthoring(parts, races, _content.Catalog.ClothingColors);
        }
    }
}
