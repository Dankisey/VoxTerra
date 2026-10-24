using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Serializing;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class AppearanceSetSerializerTests
    {
        [Test]
        public void Roundtrip_KeepsPartsTintsAndAttachments()
        {
            AppearanceSet original = default(AppearanceSet);

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                original.SetMainPart(slot, (byte)(slot + 1));
                original.SetMainTint(slot, new Color32((byte)(slot * 10), 20, 30, 255));
            }

            original.TryAddAttachment(7);
            original.TryAddAttachment(9);

            AppearanceSet restored = Roundtrip(original);

            Assert.IsTrue(original.SameAs(restored));
            Assert.AreEqual(2, restored.AttachmentCount);
            Assert.AreEqual(7, restored.Attachment(0));
            Assert.AreEqual(9, restored.Attachment(1));
        }

        [Test]
        public void Roundtrip_DropsZeroAttachments()
        {
            AppearanceSet original = default(AppearanceSet);

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                original.SetMainPart(slot, (byte)(slot + 1));

            AppearanceSet restored = Roundtrip(original);

            Assert.AreEqual(0, restored.AttachmentCount);
            Assert.IsTrue(original.SameAs(restored));
        }

        [Test]
        public void Roundtrip_HasFixedLength()
        {
            Writer writer = new Writer();

            writer.WriteAppearanceSet(default(AppearanceSet));

            int emptyLength = writer.Length;

            AppearanceSet full = default(AppearanceSet);

            for (int attachment = 0; attachment < CharacterCatalogLimits.MAX_ATTACHMENTS; attachment++)
                full.TryAddAttachment(7);

            Writer fullWriter = new Writer();

            fullWriter.WriteAppearanceSet(full);

            Assert.AreEqual(emptyLength, fullWriter.Length);
        }

        private static AppearanceSet Roundtrip(AppearanceSet value)
        {
            Writer writer = new Writer();

            writer.WriteAppearanceSet(value);

            Reader reader = new Reader(writer.GetArraySegment(), null);

            return reader.ReadAppearanceSet();
        }
    }
}
