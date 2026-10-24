using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CreatureRigValidationTests
    {
        private readonly List<CreatureRigDefinition> _created = new List<CreatureRigDefinition>();
        private readonly CreatureRigValidator _creatureRigValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CreatureRigValidationTests()
        {
            _creatureRigValidator = _testComposition.Get<CreatureRigValidator>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = 0; index < _created.Count; index++)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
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

            SetField(rig, "_id", (byte)0);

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

            SetField(rig, "_rootBone", CreatureBone.Neck);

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

            SetField(rig, "_id", (byte)1);
            SetField(rig, "_rigName", "Biped");
            SetField(rig, "_rootBone", CreatureBone.Hips);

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

        private List<CreatureRigSlot> Slots(CreatureRigDefinition rig)
        {
            return (List<CreatureRigSlot>)FieldOf("_slots").GetValue(rig);
        }

        private List<CreatureLimb> Limbs(CreatureRigDefinition rig)
        {
            return (List<CreatureLimb>)FieldOf("_limbs").GetValue(rig);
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
