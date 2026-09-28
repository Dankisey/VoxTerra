using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Набор внешности и серверная проверка запроса на её смену.
    /// </summary>
    /// <remarks>
    /// Смысл этих тестов — недоверчивость сервера. Клиент шлёт намерение, и номер части
    /// в нём — обычный байт: он может указывать на удалённую часть, на часть из чужого
    /// слота, на что угодно. Пропущенный такой запрос не падает и не рисует ошибку —
    /// у игрока просто нет головы, и объяснить это потом будет нечем.
    /// </remarks>
    [TestFixture]
    public sealed class AppearanceSetTests
    {
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<string> _errors = new List<string>();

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
        public void FromPreset_KeepsPartsTintsAndAttachments()
        {
            CharacterPreset preset = PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[] { 7 });
            AppearanceSet set = AppearanceSet.FromPreset(preset);

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                Assert.AreEqual(slot + 1, set.MainPart(slot), "слот " + slot);

            Assert.AreEqual(1, set.AttachmentCount);
            Assert.AreEqual(7, set.Attachment(0));
            Assert.IsTrue(set.IsFilled());
        }

        /// <remarks>
        /// Цвет хранится упакованным в четыре байта, поэтому обратно он приходит округлённым
        /// до 1/255. Это и есть точность тонировки — палитра, а не градиент.
        /// </remarks>
        [Test]
        public void FromPreset_KeepsTintWithinByteAccuracy()
        {
            CharacterPreset preset = PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[0]);
            Color expected = new Color(0.3f, 0.52f, 0.85f, 1f);

            preset.SlotTints[0] = expected;

            AppearanceSet set = AppearanceSet.FromPreset(preset);
            Color actual = set.MainTint(0);

            Assert.AreEqual(expected.r, actual.r, 0.005f);
            Assert.AreEqual(expected.g, actual.g, 0.005f);
            Assert.AreEqual(expected.b, actual.b, 0.005f);
            Assert.AreEqual(expected.a, actual.a, 0.005f);
        }

        [Test]
        public void EmptySet_IsNotFilled()
        {
            Assert.IsFalse(default(AppearanceSet).IsFilled());
        }

        /// <remarks>
        /// Тот самый предел, который в пакете переступить нечем: под навесные части отведён
        /// блок фиксированной длины, а сам набор больше предела не вмещает. Проверка стоит
        /// на случай, если формат когда-нибудь сменится на список переменной длины.
        /// </remarks>
        [Test]
        public void AddAttachment_BeyondLimit_IsRefused()
        {
            AppearanceSet set = default(AppearanceSet);

            for (int attachment = 0; attachment < CharacterCatalogLimits.MAX_ATTACHMENTS; attachment++)
                Assert.IsTrue(set.AddAttachment(7), "часть " + attachment);

            Assert.IsFalse(set.AddAttachment(7));
            Assert.AreEqual(CharacterCatalogLimits.MAX_ATTACHMENTS, set.AttachmentCount);
        }

        [Test]
        public void SameAs_DetectsChangedPartAndTint()
        {
            AppearanceSet first = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[0]));
            AppearanceSet same = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[0]));

            Assert.IsTrue(first.SameAs(same));

            AppearanceSet otherPart = same;
            otherPart.SetMainPart(0, 9);

            Assert.IsFalse(first.SameAs(otherPart));

            AppearanceSet otherTint = same;
            otherTint.SetMainTint(0, new Color32(1, 2, 3, 255));

            Assert.IsFalse(first.SameAs(otherTint));
        }

        /// <remarks>
        /// Структура копируется присваиванием и ссылок внутри не держит. Если это когда-нибудь
        /// перестанет быть так, набор внешности начнёт меняться у всех сразу.
        /// </remarks>
        [Test]
        public void Set_IsCopiedByValue()
        {
            AppearanceSet original = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[] { 7 }));
            AppearanceSet copy = original;

            copy.SetMainPart(0, 9);
            copy.ClearAttachments();

            Assert.AreEqual(1, original.MainPart(0));
            Assert.AreEqual(1, original.AttachmentCount);
        }

        [Test]
        public void ValidateAppearance_FullSet_Passes()
        {
            AppearanceSet set = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[] { 7 }));

            Assert.IsTrue(CharacterCatalogValidator.TryValidateAppearance(set, FullSet(), _errors), Join());
        }

        [Test]
        public void ValidateAppearance_UnknownPartId_Fails()
        {
            AppearanceSet set = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 200 }, new byte[0]));

            Assert.IsFalse(CharacterCatalogValidator.TryValidateAppearance(set, FullSet(), _errors));
        }

        [Test]
        public void ValidateAppearance_UnknownAttachmentId_Fails()
        {
            AppearanceSet set = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[] { 200 }));

            Assert.IsFalse(CharacterCatalogValidator.TryValidateAppearance(set, FullSet(), _errors));
        }

        [Test]
        public void ValidateAppearance_PartInWrongSlot_Fails()
        {
            AppearanceSet set = AppearanceSet.FromPreset(PresetOf(new byte[] { 2, 1, 3, 4, 5, 6 }, new byte[0]));

            Assert.IsFalse(CharacterCatalogValidator.TryValidateAppearance(set, FullSet(), _errors));
        }

        /// <remarks>
        /// Навесная часть в основном слоте — это тот же обман, что и несуществующий номер:
        /// шляпа, приехавшая в слот стопы, встанет не на ту кость.
        /// </remarks>
        [Test]
        public void ValidateAppearance_MainPartUsedAsAttachment_Fails()
        {
            AppearanceSet set = AppearanceSet.FromPreset(PresetOf(new byte[] { 1, 2, 3, 4, 5, 6 }, new byte[] { 1 }));

            Assert.IsFalse(CharacterCatalogValidator.TryValidateAppearance(set, FullSet(), _errors));
        }

        [Test]
        public void ValidateAppearance_EmptySet_Fails()
        {
            Assert.IsFalse(CharacterCatalogValidator.TryValidateAppearance(default(AppearanceSet), FullSet(), _errors));
        }

        private List<CharacterPart> FullSet()
        {
            return new List<CharacterPart>
            {
                PartOf(1, CharacterSlot.Head),
                PartOf(2, CharacterSlot.Torso),
                PartOf(3, CharacterSlot.HandLeft),
                PartOf(4, CharacterSlot.HandRight),
                PartOf(5, CharacterSlot.FootLeft),
                PartOf(6, CharacterSlot.FootRight),
                PartOf(7, CharacterSlot.Attachment)
            };
        }

        private CharacterPart PartOf(byte id, CharacterSlot slot)
        {
            return new CharacterPart(id, "Часть " + id, slot, CreatureBone.Head, Vector3.zero, Vector3.zero, MeshOf());
        }

        private static CharacterPreset PresetOf(byte[] slotParts, byte[] attachments)
        {
            Color[] tints = new Color[CharacterCatalogLimits.MAIN_SLOT_COUNT];

            for (int tint = 0; tint < tints.Length; tint++)
                tints[tint] = Color.white;

            return new CharacterPreset("Тест", slotParts, attachments, tints);
        }

        private Mesh MeshOf()
        {
            Mesh mesh = new Mesh();

            mesh.bounds = new Bounds(Vector3.zero, new Vector3(0.2f, 0.2f, 0.2f));
            _meshes.Add(mesh);

            return mesh;
        }

        private string Join()
        {
            return string.Join("; ", _errors);
        }
    }
}
