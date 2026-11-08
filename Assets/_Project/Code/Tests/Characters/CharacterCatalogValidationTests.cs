using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CharacterCatalogValidationTests
    {
        private const float LONG_HEAD_WIDTH = 0.625f;
        private const float LONG_HEAD_HEIGHT = 0.75f;
        private const float LONG_HEAD_DEPTH = 0.9375f;
        private const byte UNKNOWN_PART = 200;

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<string> _errors = new List<string>();
        private readonly CharacterCatalogValidator _characterCatalogValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CharacterCatalogValidationTests()
        {
            _characterCatalogValidator = _testComposition.Get<CharacterCatalogValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            _errors.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Mesh mesh in _meshes)
                Object.DestroyImmediate(mesh);

            _meshes.Clear();
        }

        [Test]
        public void Validate_GoodParts_Passes()
        {
            List<CharacterPart> parts = new List<CharacterPart> { PartOf(1, CharacterSlot.Head, 0.5f) };

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(parts, _errors), Join());
        }

        [Test]
        public void Validate_DuplicateId_Fails()
        {
            List<CharacterPart> parts = new List<CharacterPart>
            {
                PartOf(1, CharacterSlot.Head, 0.5f),
                PartOf(1, CharacterSlot.Torso, 0.5f)
            };

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(parts, _errors));
        }

        [Test]
        public void Validate_ZeroId_Fails()
        {
            List<CharacterPart> parts = new List<CharacterPart> { PartOf(0, CharacterSlot.Head, 0.5f) };

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(parts, _errors));
        }

        [Test]
        public void Validate_PartWithoutMesh_Fails()
        {
            List<CharacterPart> parts = new List<CharacterPart>
            {
                new CharacterPart(1, "Empty", CharacterSlot.Head, CreatureBone.Head, Vector3.zero, Vector3.zero, null)
            };

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(parts, _errors));
        }

        [Test]
        public void Validate_TooWidePart_Fails()
        {
            float tooWide = CharacterCatalogLimits.MAX_PART_WIDTH + CharacterCatalogLimits.ART_VOXEL_SIZE;
            List<CharacterPart> parts = new List<CharacterPart> { PartOf(1, CharacterSlot.Head, tooWide) };

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(parts, _errors));
        }

        [Test]
        public void Validate_WideAttachment_Passes()
        {
            float tooWide = CharacterCatalogLimits.MAX_PART_WIDTH + CharacterCatalogLimits.ART_VOXEL_SIZE * 4f;
            List<CharacterPart> parts = new List<CharacterPart> { PartOf(1, CharacterSlot.Attachment, tooWide) };

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(parts, _errors), Join());
        }

        [Test]
        public void Validate_PartAtExactWidthLimit_Passes()
        {
            Vector3 size = new Vector3(CharacterCatalogLimits.MAX_PART_WIDTH, LONG_HEAD_HEIGHT, CharacterCatalogLimits.MAX_PART_DEPTH);
            CharacterPart head = PartWithSize(CharacterSlot.Head, size);

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(new[] { head }, _errors), Join());
        }

        [TestCase(LONG_HEAD_DEPTH)]
        [TestCase(CharacterCatalogLimits.MAX_HEAD_DEPTH)]
        public void Validate_LongHeadWithinDepthLimit_Passes(float depth)
        {
            CharacterPart head = PartWithSize(CharacterSlot.Head, new Vector3(LONG_HEAD_WIDTH, LONG_HEAD_HEIGHT, depth));

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(new[] { head }, _errors), Join());
        }

        [Test]
        public void Validate_HeadBeyondDepthLimit_Fails()
        {
            float depth = CharacterCatalogLimits.MAX_HEAD_DEPTH + CharacterCatalogLimits.ART_VOXEL_SIZE;
            CharacterPart head = PartWithSize(CharacterSlot.Head, new Vector3(LONG_HEAD_WIDTH, LONG_HEAD_HEIGHT, depth));

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(new[] { head }, _errors));
        }

        [Test]
        public void Validate_LongTorsoStillUsesPartDepthLimit_Fails()
        {
            CharacterPart torso = PartWithSize(CharacterSlot.Torso, new Vector3(LONG_HEAD_WIDTH, LONG_HEAD_HEIGHT, LONG_HEAD_DEPTH));

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(new[] { torso }, _errors));
        }

        [Test]
        public void ValidateRaces_TestCatalog_Passes()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();

            Assert.IsTrue(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors), Join());
        }

        [Test]
        public void ValidateRaces_ZeroOrRepeatedRaceId_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            CharacterGender[] genders = content.SecondRace.Genders;

            content.SecondRace.ApplyBodyForAuthoring(TestCharacterCatalog.FIRST_RACE, "Second", genders, 3, 4, 5, 6);
            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors), "repeated");

            content.SecondRace.ApplyBodyForAuthoring(0, "Second", genders, 3, 4, 5, 6);
            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors), "zero");
        }

        [Test]
        public void ValidateRaces_RaceWithoutGender_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();

            content.SecondRace.ApplyBodyForAuthoring(TestCharacterCatalog.SECOND_RACE, "Second", new CharacterGender[0], 3, 4, 5, 6);

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_PartInWrongSlot_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            CharacterGender[] swapped = { new CharacterGender("Swapped", TestCharacterCatalog.TORSO, TestCharacterCatalog.HEAD) };

            content.SecondRace.ApplyBodyForAuthoring(TestCharacterCatalog.SECOND_RACE, "Second", swapped, 3, 4, 5, 6);

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_OptionThatIsNotAnAttachment_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            CharacterRaceOption[] headAsHair = { new CharacterRaceOption("Head", TestCharacterCatalog.HEAD) };

            content.SecondRace.ApplyHairstylesForAuthoring(headAsHair);

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_HeadAsFace_Passes()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            CharacterRaceOption[] headAsFace = { new CharacterRaceOption("Head", TestCharacterCatalog.HEAD) };

            content.SecondRace.Genders[0].WithFaces(headAsFace);

            Assert.IsTrue(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors), Join());
        }

        [TestCase(TestCharacterCatalog.TORSO)]
        [TestCase(UNKNOWN_PART)]
        public void ValidateRaces_WrongOrMissingFacePart_Fails(byte part)
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            content.SecondRace.Genders[0].WithFaces(new[] { new CharacterRaceOption("Invalid", part) });

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_HeadAsFeature_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            content.SecondRace.Genders[0].WithFeatures(new[] { new CharacterRaceOption("Head", TestCharacterCatalog.HEAD) });

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_EmptyPalette_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();

            content.SecondRace.ApplyPalettesForAuthoring(content.ColorsOf(1), new ColorRamp[0], content.ColorsOf(1));

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_HandMissingAFingerPiece_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            List<CharacterPart> parts = new List<CharacterPart>(content.Catalog.Parts);
            int handIndex = parts.FindIndex(part => part.Id == TestCharacterCatalog.HAND_LEFT);
            parts[handIndex] = content.HandOf(
                TestCharacterCatalog.HAND_LEFT,
                CharacterSlot.HandLeft,
                CreatureBone.LeftThumbProximal,
                CreatureBone.LeftLittleIntermediate
            );

            content.Catalog.ApplyForAuthoring(parts, new List<CharacterRace>(content.Catalog.Races), content.Catalog.ClothingColors);

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
            StringAssert.Contains(CreatureBone.LeftLittleDistal.ToString(), Join());
        }

        [Test]
        public void Validate_TwoPiecesOnOneBone_Fails()
        {
            CharacterPartPiece piece = new CharacterPartPiece("Finger", CreatureBone.LeftIndexProximal, Vector3.zero, MeshOf(0.1f));
            CharacterPart hand = PartOf(1, CharacterSlot.HandLeft, 0.2f).WithPieces(new[] { piece, piece });

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(new[] { hand }, _errors));
        }

        [Test]
        public void Validate_ClawOnTheBoneOfARegularPiece_Passes()
        {
            CharacterPartPiece finger = new CharacterPartPiece("Finger", CreatureBone.LeftIndexDistal, Vector3.zero, MeshOf(0.1f));
            CharacterPart hand = PartOf(1, CharacterSlot.HandLeft, 0.2f).WithPieces(new[] { finger, ClawOn(CreatureBone.LeftIndexDistal) });

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(new[] { hand }, _errors), Join());
        }

        [Test]
        public void Validate_ClawWithoutARegularPieceOnItsBone_Fails()
        {
            CharacterPartPiece finger = new CharacterPartPiece("Finger", CreatureBone.LeftIndexDistal, Vector3.zero, MeshOf(0.1f));
            CharacterPart hand = PartOf(1, CharacterSlot.HandLeft, 0.2f).WithPieces(new[] { finger, ClawOn(CreatureBone.LeftMiddleDistal) });

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(new[] { hand }, _errors));
            StringAssert.Contains(CreatureBone.LeftMiddleDistal.ToString(), Join());
        }

        [Test]
        public void Validate_TwoClawsOnOneBone_Fails()
        {
            CharacterPartPiece finger = new CharacterPartPiece("Finger", CreatureBone.LeftIndexDistal, Vector3.zero, MeshOf(0.1f));
            CharacterPartPiece claw = ClawOn(CreatureBone.LeftIndexDistal);
            CharacterPart hand = PartOf(1, CharacterSlot.HandLeft, 0.2f).WithPieces(new[] { finger, claw, claw });

            Assert.IsFalse(_characterCatalogValidator.TryValidateParts(new[] { hand }, _errors));
        }

        private CharacterPartPiece ClawOn(CreatureBone bone)
        {
            return new CharacterPartPiece("Claw", bone, Vector3.zero, MeshOf(0.05f)).WithKind(CharacterPieceKind.Claw);
        }

        [Test]
        public void ValidateRaces_OptionSwappingPickedPartsWithinTheirSlots_Passes()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            content.FirstRace.Genders[1].WithFaces(
                new[]
                {
                    content.MarkedFace(
                        new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_SECOND_TORSO),
                        new CharacterPartSwap(TestCharacterCatalog.HAND_LEFT, TestCharacterCatalog.MARKED_HAND_LEFT),
                        new CharacterPartSwap(TestCharacterCatalog.LONG_HAIR, TestCharacterCatalog.MARKED_LONG_HAIR)
                    )
                }
            );

            Assert.IsTrue(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors), Join());
        }

        [TestCase(TestCharacterCatalog.MARKED_HAND_LEFT)]
        [TestCase(UNKNOWN_PART)]
        public void ValidateRaces_SwapIntoAnotherSlotOrAMissingPart_Fails(byte to)
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            content.FirstRace.Genders[1].WithFaces(new[] { content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, to)) });

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_SwapOfAPartTheGenderNeverGets_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            content.FirstRace.Genders[0].WithFaces(
                new[] { content.MarkedFace(new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_SECOND_TORSO)) }
            );

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
            StringAssert.Contains("never picked", Join());
        }

        [Test]
        public void ValidateRaces_OnePartSwappedTwiceInAnOption_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            content.FirstRace.Genders[1].WithFaces(
                new[]
                {
                    content.MarkedFace(
                        new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_SECOND_TORSO),
                        new CharacterPartSwap(TestCharacterCatalog.SECOND_TORSO, TestCharacterCatalog.MARKED_TORSO)
                    )
                }
            );

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
            StringAssert.Contains("swapped twice", Join());
        }

        private CharacterPart PartOf(byte id, CharacterSlot slot, float width)
        {
            return new CharacterPart(id, "Part " + id, slot, CreatureBone.Head, Vector3.zero, Vector3.zero, MeshOf(width));
        }

        private CharacterPart PartWithSize(CharacterSlot slot, Vector3 size)
        {
            Mesh mesh = new Mesh { bounds = new Bounds(Vector3.zero, size) };
            _meshes.Add(mesh);

            return new CharacterPart(1, "Sized part", slot, CreatureBone.Head, Vector3.zero, Vector3.zero, mesh);
        }

        private Mesh MeshOf(float width)
        {
            Mesh mesh = new Mesh();

            mesh.vertices = new[] { new Vector3(-width * 0.5f, 0f, -width * 0.5f), new Vector3(width * 0.5f, 1f, width * 0.5f) };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(width, 1f, width));

            _meshes.Add(mesh);

            return mesh;
        }

        private string Join()
        {
            return string.Join("; ", _errors);
        }
    }
}
