using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Проверка валидатора описаний арматуры на выдуманных данных.
    /// </summary>
    /// <remarks>
    /// Настоящие ассеты проверяет <see cref="CharacterCatalogAssetTests"/>, и правильно, что
    /// проверяет: там ловится испорченный ассет. Здесь ловится противоположное — валидатор,
    /// который перестал что-то замечать. На настоящем ассете такую поломку не увидеть:
    /// он-то как раз в порядке.
    ///
    /// Описания собираются рефлексией, потому что поля у них приватные и сериализуемые:
    /// тот же приём, что в тестах каталога моделей оружия.
    /// </remarks>
    [TestFixture]
    public sealed class CreatureRigValidationTests
    {
        private readonly List<CreatureRigDefinition> _created = new List<CreatureRigDefinition>();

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

            Assert.IsTrue(CreatureRigValidator.TryValidateRig(Biped(), errors), string.Join("; ", errors));
        }

        [Test]
        public void Rig_WithoutNumber_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            SetField(rig, "_id", (byte)0);

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithTheSameSlotTwice_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Hips, "SecondHips"));

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithTheSameBoneInTwoSlots_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Neck, "Hips"));

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithoutBoneName_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Neck, string.Empty));

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Rig_WithoutItsRootBone_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            SetField(rig, "_rootBone", CreatureBone.Neck);

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Limb_WithoutBones_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            // Рука, а не нога: нога без пары отвергается ещё и правилом пар, и тест перестал
            // бы замечать, что проверка пустой цепочки сломалась.
            Limbs(rig).Add(new CreatureLimb("Пустая", CreatureLimbKind.Arm, CreatureBodySide.Center, new CreatureBone[0]));

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        /// <remarks>
        /// Самая дорогая опечатка из всех: нога ссылается на кость, которой у этого вида нет,
        /// и молча перестаёт шагать. Снаружи это выглядит поломкой шагателя, а не описания.
        /// </remarks>
        [Test]
        public void Limb_PointingAtAMissingSlot_IsRejected()
        {
            CreatureRigDefinition rig = Biped();

            Limbs(rig).Add(new CreatureLimb(
                "Крыло",
                CreatureLimbKind.Wing,
                CreatureBodySide.Left,
                new[] { CreatureBone.LeftShoulder })
            );

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        /// <remarks>
        /// Шагатель берёт ноги парами «левая, правая» и ставит правую стопу туда, где ждёт
        /// левую. Ошибки при этом нет никакой — стопы просто меняются местами.
        /// </remarks>
        [Test]
        public void Legs_WrittenRightBeforeLeft_AreRejected()
        {
            CreatureRigDefinition rig = Biped();

            Limbs(rig).Reverse();

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Legs_WithoutAPair_AreRejected()
        {
            CreatureRigDefinition rig = Biped();

            Limbs(rig).Add(new CreatureLimb(
                "Третья нога",
                CreatureLimbKind.Leg,
                CreatureBodySide.Left,
                new[] { CreatureBone.LeftUpperLeg })
            );

            Assert.IsFalse(CreatureRigValidator.TryValidateRig(rig, new List<string>()));
        }

        [Test]
        public void Catalog_WithTheSameNumberTwice_IsRejected()
        {
            List<CreatureRigDefinition> rigs = new List<CreatureRigDefinition> { Biped(), Biped() };

            Assert.IsFalse(CreatureRigValidator.TryValidateCatalog(rigs, new List<string>()));
        }

        [Test]
        public void Catalog_WithAnEmptyReference_IsRejected()
        {
            List<CreatureRigDefinition> rigs = new List<CreatureRigDefinition> { null };

            Assert.IsFalse(CreatureRigValidator.TryValidateCatalog(rigs, new List<string>()));
        }

        /// <summary>Двуногий из таза, левой и правой ноги. Меньше для проверок и не нужно.</summary>
        private CreatureRigDefinition Biped()
        {
            CreatureRigDefinition rig = ScriptableObject.CreateInstance<CreatureRigDefinition>();

            _created.Add(rig);

            SetField(rig, "_id", (byte)1);
            SetField(rig, "_rigName", "Двуногий");
            SetField(rig, "_rootBone", CreatureBone.Hips);

            Slots(rig).Add(new CreatureRigSlot(CreatureBone.Hips, "Hips"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.LeftUpperLeg, "LeftUpperLeg"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.LeftFoot, "LeftFoot"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.RightUpperLeg, "RightUpperLeg"));
            Slots(rig).Add(new CreatureRigSlot(CreatureBone.RightFoot, "RightFoot"));

            Limbs(rig).Add(new CreatureLimb(
                "Левая нога",
                CreatureLimbKind.Leg,
                CreatureBodySide.Left,
                new[] { CreatureBone.LeftUpperLeg, CreatureBone.LeftFoot })
            );

            Limbs(rig).Add(new CreatureLimb(
                "Правая нога",
                CreatureLimbKind.Leg,
                CreatureBodySide.Right,
                new[] { CreatureBone.RightUpperLeg, CreatureBone.RightFoot })
            );

            return rig;
        }

        private static List<CreatureRigSlot> Slots(CreatureRigDefinition rig)
        {
            return (List<CreatureRigSlot>)FieldOf("_slots").GetValue(rig);
        }

        private static List<CreatureLimb> Limbs(CreatureRigDefinition rig)
        {
            return (List<CreatureLimb>)FieldOf("_limbs").GetValue(rig);
        }

        private static void SetField(CreatureRigDefinition rig, string name, object value)
        {
            FieldOf(name).SetValue(rig, value);
        }

        private static FieldInfo FieldOf(string name)
        {
            FieldInfo field = typeof(CreatureRigDefinition).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, name);

            return field;
        }
    }
}
