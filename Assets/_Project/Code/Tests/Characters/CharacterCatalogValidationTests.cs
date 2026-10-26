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
            List<CharacterPart> parts = new List<CharacterPart>
            {
                PartOf(1, CharacterSlot.Head, CharacterCatalogLimits.MAX_PART_WIDTH)
            };

            Assert.IsTrue(_characterCatalogValidator.TryValidateParts(parts, _errors), Join());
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
        public void ValidateRaces_GenderFaceThatIsNotAnAttachment_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();
            CharacterRaceOption[] headAsFace = { new CharacterRaceOption("Head", TestCharacterCatalog.HEAD) };

            content.SecondRace.Genders[0].WithFaces(headAsFace);

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        [Test]
        public void ValidateRaces_EmptyPalette_Fails()
        {
            using TestCharacterCatalog content = new TestCharacterCatalog();

            content.SecondRace.ApplyPalettesForAuthoring(content.ColorsOf(1), new Color[0], content.ColorsOf(1));

            Assert.IsFalse(_characterCatalogValidator.TryValidateRaces(content.Catalog, _errors));
        }

        private CharacterPart PartOf(byte id, CharacterSlot slot, float width)
        {
            return new CharacterPart(id, "Part " + id, slot, CreatureBone.Head, Vector3.zero, Vector3.zero, MeshOf(width));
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
