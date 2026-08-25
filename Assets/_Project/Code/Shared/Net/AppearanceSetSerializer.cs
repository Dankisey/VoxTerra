using _Project.Code.Shared.Characters;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сериализация <see cref="AppearanceSet"/> и запроса на её смену для сети.
    /// </summary>
    /// <remarks>
    /// Внешность едет двумя путями: от сервера всем клиентам синхронизируемым полем моста
    /// и от клиента серверу — запросом на смену. Формат один и тот же, и это не совпадение:
    /// у запроса и у состояния одна и та же форма, различается только кто кому верит.
    ///
    /// <b>Список навесных частей пишется блоком фиксированной длины</b>, без счётчика.
    /// Счётчик в пакете означал бы, что клиент управляет тем, сколько байт прочитает сервер, —
    /// и присланное «двести навесных» пришлось бы отдельно ловить, чтобы не разъехался поток.
    /// Восемь байт вместо счётчика делают это невозможным: ноль означает «пусто», читатель
    /// собирает список из ненулевых, и любой мусор в середине просто пропускается.
    /// Весь набор — 38 байт, и едет он один раз при спавне, а не каждый тик.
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
                    value.AddAttachment(id);
            }

            return value;
        }

        /// <remarks>
        /// Поле сообщения объявлено <c>readonly</c>, поэтому сгенерированный читатель его
        /// не присвоил бы. FishNet находит эти методы по имени типа — переименование сломает
        /// сериализацию молча, на этапе кодогенерации.
        /// </remarks>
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
