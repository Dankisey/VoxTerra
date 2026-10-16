using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Messages;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Bridges
{
    /// <remarks>
    /// Навесные части пишутся блоком фиксированной длины, без счётчика: со счётчиком клиент управлял бы тем,
    /// сколько байт прочитает сервер. Ноль — пусто, читатель собирает список из ненулевых.
    /// </remarks>
    public static class AppearanceSetSerializer
    {
        public static void WriteAppearanceSet(this Writer writer, AppearanceSet value)
        {
            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                writer.WriteUInt8Unpacked(value.MainPart(slot));

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                writer.WriteUInt32Unpacked(value.PackedTint(slot));

            for (int i = 0; i < CharacterCatalogLimits.MAX_ATTACHMENTS; i++)
                writer.WriteUInt8Unpacked(i < value.AttachmentCount ? value.Attachment(i) : (byte)0);
        }

        public static AppearanceSet ReadAppearanceSet(this Reader reader)
        {
            AppearanceSet value = default(AppearanceSet);

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                value.SetMainPart(slot, reader.ReadUInt8Unpacked());

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
                value.SetPackedTint(slot, reader.ReadUInt32Unpacked());

            for (int i = 0; i < CharacterCatalogLimits.MAX_ATTACHMENTS; i++)
            {
                byte id = reader.ReadUInt8Unpacked();

                if (id != 0)
                    value.TryAddAttachment(id);
            }

            return value;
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
