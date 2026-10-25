using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CreatureRigValidationTests
    {
        private const string SPECIES_SEARCH = "t:" + nameof(CreatureSpecies);
        private const string MODEL_NAME = "Test model";

        private readonly List<CreatureRigDefinition> _created = new List<CreatureRigDefinition>();
        private readonly CreatureRigValidator _creatureRigValidator;
        private readonly PreviewObjectCreator _previewObjectCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private OpenScenesSnapshot _openScenes;
        private Scene _preview;
        public CreatureRigValidationTests()
        {
            _creatureRigValidator = _testComposition.Get<CreatureRigValidator>();
            _previewObjectCreator = _testComposition.Get<PreviewObjectCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _openScenes = new OpenScenesSnapshot();
            _preview = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = 0; index < _created.Count; index++)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
            EditorSceneManager.ClosePreviewScene(_preview);
            _openScenes.AssertUnchanged();
        }

        [Test]
        public void Model_WithEveryRigBoneOnce_IsValid()
        {
            CreatureRigDefinition rig = Biped();
            List<string> errors = new List<string>();

            Assert.IsTrue(_creatureRigValidator.TryValidateModel(rig, ModelWith(BoneNamesOf(rig)), MODEL_NAME, errors), string.Join("; ", errors));
        }

        [Test]
        public void Model_WithoutARigBone_IsRejected()
        {
            CreatureRigDefinition rig = Biped();
            List<string> boneNames = BoneNamesOf(rig);
            boneNames.Remove("LeftFoot");
            List<string> errors = new List<string>();

            Assert.IsFalse(_creatureRigValidator.TryValidateModel(rig, ModelWith(boneNames), MODEL_NAME, errors));
            Assert.That(errors, Has.Count.EqualTo(1));
            StringAssert.Contains("LeftFoot", errors[0]);
        }

        [Test]
        public void Model_WithARigBoneNameTwice_IsRejected()
        {
            CreatureRigDefinition rig = Biped();
            List<string> boneNames = BoneNamesOf(rig);
            boneNames.Add("Hips");
            List<string> errors = new List<string>();

            Assert.IsFalse(_creatureRigValidator.TryValidateModel(rig, ModelWith(boneNames), MODEL_NAME, errors));
            Assert.That(errors, Has.Count.EqualTo(1));
            StringAssert.Contains("Hips", errors[0]);
        }

        [Test]
        public void EveryCreatureSpeciesModel_HasEachRigBoneExactlyOnce()
        {
            string[] guids = AssetDatabase.FindAssets(SPECIES_SEARCH);
            List<string> errors = new List<string>();

            Assert.IsNotEmpty(guids);

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(path);

                Assert.IsNotNull(species.Rig, path);
                Assert.IsNotNull(species.Model, path);
                _creatureRigValidator.TryValidateModel(species.Rig, species.Model.transform, path, errors);
            }

            Assert.IsEmpty(errors, string.Join("; ", errors));
        }

        [Test]
        public void Rig_WithTwoLegs_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(_creatureRigValidator.TryValidateRig(Biped(), errors), string.Join("; ", errors));
        }

        [Test]
        public void Rig_WithoutNumber_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            SetField(rig, CreatureRigDefinition.ID_FIELD, (byte)0);

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithTheSameSlotTwice_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Hips, "SecondHips"));

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithTheSameBoneInTwoSlots_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Neck, "Hips"));

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithoutBoneName_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Neck, string.Empty));

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithoutItsRootBone_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            SetField(rig, CreatureRigDefinition.ROOT_BONE_FIELD, CreatureBone.Neck);

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Limb_WithoutBones_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            // Use an arm so leg-pair validation cannot hide a broken empty-chain check.
            Limbs(rig).Add(new CreatureLimb("Empty", CreatureLimbKind.Arm, CreatureBodySide.Center, new CreatureBone[0]));

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Limb_PointingAtAMissingSlot_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Limbs(rig).Add(new CreatureLimb(
                "Wing",
                CreatureLimbKind.Wing,
                CreatureBodySide.Left,
                new[] { CreatureBone.LeftShoulder })
            );

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Legs_WrittenRightBeforeLeft_AreRejected()
        {
            CreatureRigDefinition rig = Biped();

            Limbs(rig).Reverse();

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Legs_WithoutAPair_AreRejected()
        {
            CreatureRigDefinition rig = Biped();

            Limbs(rig).Add(new CreatureLimb(
                "Third leg",
                CreatureLimbKind.Leg,
                CreatureBodySide.Left,
                new[] { CreatureBone.LeftUpperLeg })
            );

            Assert.IsFalse(_creatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Catalog_WithTheSameNumberTwice_IsRejected()
        {
            List<CreatureRigDefinition> rigs = new List<CreatureRigDefinition> { Biped(), Biped() };

            Assert.IsFalse(_creatureRigValidator.TryValidateCatalog(rigs, new List<string>()));
        }

        [Test]
        public void Catalog_WithAnEmptyReference_IsRejected()
        {
            List<CreatureRigDefinition> rigs = new List<CreatureRigDefinition> { null };

            Assert.IsFalse(_creatureRigValidator.TryValidateCatalog(rigs, new List<string>()));
        }

        private CreatureRigDefinition Biped()
        {
            CreatureRigDefinition rig = ScriptableObject.CreateInstance<CreatureRigDefinition>();

            _created.Add(rig);

            SetField(rig, CreatureRigDefinition.ID_FIELD, (byte)1);
            SetField(rig, CreatureRigDefinition.RIG_NAME_FIELD, "Biped");
            SetField(rig, CreatureRigDefinition.ROOT_BONE_FIELD, CreatureBone.Hips);

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Hips, "Hips"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.LeftUpperLeg, "LeftUpperLeg"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.LeftFoot, "LeftFoot"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.RightUpperLeg, "RightUpperLeg"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.RightFoot, "RightFoot"));

            Limbs(rig).Add(new CreatureLimb(
                "Left leg",
                CreatureLimbKind.Leg,
                CreatureBodySide.Left,
                new[] { CreatureBone.LeftUpperLeg, CreatureBone.LeftFoot })
            );

            Limbs(rig).Add(new CreatureLimb(
                "Right leg",
                CreatureLimbKind.Leg,
                CreatureBodySide.Right,
                new[] { CreatureBone.RightUpperLeg, CreatureBone.RightFoot })
            );

            return rig;
        }

        private List<string> BoneNamesOf(CreatureRigDefinition rig)
        {
            List<string> boneNames = new List<string>();

            foreach (CreatureRigSlot slot in rig.Slots)
                boneNames.Add(slot.BoneName);

            return boneNames;
        }

        private Transform ModelWith(List<string> nodeNames)
        {
            return _previewObjectCreator.CreateIn(_preview, () =>
            {
                Transform model = new GameObject(MODEL_NAME).transform;

                foreach (string nodeName in nodeNames)
                    new GameObject(nodeName).transform.SetParent(model, false);

                Assert.AreEqual(_preview, model.gameObject.scene);

                return model;
            });
        }

        private List<CreatureRigSlot> Slots(CreatureRigDefinition rig)
        {
            return (List<CreatureRigSlot>)FieldOf(CreatureRigDefinition.SLOTS_FIELD).GetValue(rig);
        }

        private List<CreatureLimb> Limbs(CreatureRigDefinition rig)
        {
            return (List<CreatureLimb>)FieldOf(CreatureRigDefinition.LIMBS_FIELD).GetValue(rig);
        }

        private void SetField(CreatureRigDefinition rig, string name, object value)
        {
            FieldOf(name).SetValue(rig, value);
        }

        private FieldInfo FieldOf(string name)
        {
            FieldInfo field = typeof(CreatureRigDefinition).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, name);

            return field;
        }
    }
}
