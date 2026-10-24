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
        public void ValidatePreset_UnknownPartId_Fails()
        {
            List<CharacterPart> parts = FullSet();
            CharacterPreset preset = PresetOf(new byte[] { 1, 2, 3, 4, 5, 200 }, new byte[0]);

            Assert.IsFalse(_characterCatalogValidator.TryValidatePreset(preset, parts, _errors));
        }

        [Test]
        public void ValidatePreset_PartInWrongSlot_Fails()
        {
            List<CharacterPart> parts = FullSet();
            CharacterPreset preset = PresetOf(new byte[] { 2, 1, 3, 4, 5, 6 }, new byte[0]);

            Assert.IsFalse(_characterCatalogValidator.TryValidatePreset(preset, parts, _errors));
        }

        [Test]
        public void ValidatePreset_TooManyAttachments_Fails()
        {
            List<CharacterPart> parts = FullSet();
            byte[] attachments = new byte[CharacterCatalogLimits.MAX_ATTACHMENTS + 1];

            for (int attachment = 0; attachment < attachments.Length; attachment++)
                attachments[attachment] = 7;

            CharacterPreset preset = PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, attachments);

            Assert.IsFalse(_characterCatalogValidator.TryValidatePreset(preset, parts, _errors));
        }

        [Test]
        public void ValidatePreset_FullSet_Passes()
        {
            List<CharacterPart> parts = FullSet();
            CharacterPreset preset = PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[] { 7 });

            Assert.IsTrue(_characterCatalogValidator.TryValidatePreset(preset, parts, _errors), Join());
        }

        private List<CharacterPart> FullSet()
        {
            return new List<CharacterPart>
            {
                PartOf(1, CharacterSlot.Head, 0.5f),
                PartOf(2, CharacterSlot.Torso, 0.5f),
                PartOf(3, CharacterSlot.HandLeft, 0.2f),
                PartOf(4, CharacterSlot.HandRight, 0.2f),
                PartOf(5, CharacterSlot.FootLeft, 0.2f),
                PartOf(6, CharacterSlot.FootRight, 0.2f),
                PartOf(7, CharacterSlot.Attachment, 0.3f)
            };
        }

        private CharacterPart PartOf(byte id, CharacterSlot slot, float width)
        {
            return new CharacterPart(id, "Part " + id, slot, CreatureBone.Head, Vector3.zero, Vector3.zero, MeshOf(width));
        }

        private CharacterPreset PresetOf(byte[] slotParts, byte[] attachments)
        {
            Color[] tints = new Color[CharacterCatalogLimits.MAIN_SLOT_COUNT];

            for (int tint = 0; tint < tints.Length; tint++)
                tints[tint] = Color.white;

            return new CharacterPreset("Test", slotParts, attachments, tints);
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
