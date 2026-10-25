using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Messages;
using FishNet.Serializing;
using NUnit.Framework;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class AppearanceSetSerializerTests
    {
        private const int FIELD_COUNT = 9;

        [Test]
        public void Roundtrip_KeepsEveryField()
        {
            AppearanceSet original = new AppearanceSet(3)
                .WithGender(1)
                .WithHairstyle(2)
                .WithFace(4)
                .WithFeature(5)
                .WithSkinColor(6)
                .WithHairColor(7)
                .WithEyeColor(8)
                .WithClothingColor(255);

            Writer writer = new Writer();
            writer.WriteAppearanceSet(original);
            AppearanceSet restored = new Reader(writer.GetArraySegment(), null).ReadAppearanceSet();

            Assert.IsTrue(original.SameAs(restored));
        }

        [Test]
        public void Appearance_IsOneBytePerField()
        {
            Writer writer = new Writer();

            writer.WriteAppearanceSet(default(AppearanceSet));

            Assert.AreEqual(FIELD_COUNT, writer.Length);
        }

        [Test]
        public void Answer_Roundtrips()
        {
            Writer writer = new Writer();

            writer.WriteAppearanceAnswerMessage(new AppearanceAnswerMessage(true));

            Assert.IsTrue(new Reader(writer.GetArraySegment(), null).ReadAppearanceAnswerMessage().IsAccepted);
        }
    }
}
