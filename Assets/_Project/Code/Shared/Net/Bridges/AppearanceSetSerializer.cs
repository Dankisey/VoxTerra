using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Messages;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Bridges
{
    public static class AppearanceSetSerializer
    {
        public static void WriteAppearanceSet(this Writer writer, AppearanceSet value)
        {
            writer.WriteUInt8Unpacked(value.RaceId);
            writer.WriteUInt8Unpacked(value.Gender);
            writer.WriteUInt8Unpacked(value.Hairstyle);
            writer.WriteUInt8Unpacked(value.Face);
            writer.WriteUInt8Unpacked(value.Feature);
            writer.WriteUInt8Unpacked(value.SkinColor);
            writer.WriteUInt8Unpacked(value.HairColor);
            writer.WriteUInt8Unpacked(value.EyeColor);
            writer.WriteUInt8Unpacked(value.ClothingColor);
        }

        public static AppearanceSet ReadAppearanceSet(this Reader reader)
        {
            return new AppearanceSet(reader.ReadUInt8Unpacked())
                .WithGender(reader.ReadUInt8Unpacked())
                .WithHairstyle(reader.ReadUInt8Unpacked())
                .WithFace(reader.ReadUInt8Unpacked())
                .WithFeature(reader.ReadUInt8Unpacked())
                .WithSkinColor(reader.ReadUInt8Unpacked())
                .WithHairColor(reader.ReadUInt8Unpacked())
                .WithEyeColor(reader.ReadUInt8Unpacked())
                .WithClothingColor(reader.ReadUInt8Unpacked());
        }

        public static void WriteAppearanceRequestMessage(this Writer writer, AppearanceRequestMessage value)
        {
            writer.WriteAppearanceSet(value.Appearance);
        }

        public static AppearanceRequestMessage ReadAppearanceRequestMessage(this Reader reader)
        {
            return new AppearanceRequestMessage(reader.ReadAppearanceSet());
        }
    }
}
