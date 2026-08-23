using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сериализация <see cref="InputCommand"/> для сети.
    /// </summary>
    /// <remarks>
    /// Написана руками, а не отдана кодогенератору FishNet, по двум причинам.
    /// Первая: поля команды объявлены <c>readonly</c>, и сгенерированный читатель не смог бы
    /// их присвоить. Вторая: формат пакета ввода — самая частая посылка в игре, и держать его
    /// на виду дешевле, чем гадать, что именно сгенерировалось.
    ///
    /// FishNet находит эти методы по имени: <c>Write&lt;Имя типа&gt;</c> и <c>Read&lt;Имя типа&gt;</c>.
    /// Переименование сломает сериализацию молча, на этапе кодогенерации.
    /// </remarks>
    public static class InputCommandSerializer
    {
        public static void WriteInputCommand(this Writer writer, InputCommand value)
        {
            writer.WriteInt32(value.Tick);
            writer.WriteSingle(value.MoveAxis.x);
            writer.WriteSingle(value.MoveAxis.y);
            writer.WriteSingle(value.Yaw);
            writer.WriteBoolean(value.IsJumpRequested);
        }

        public static InputCommand ReadInputCommand(this Reader reader)
        {
            int tick = reader.ReadInt32();
            float moveAxisX = reader.ReadSingle();
            float moveAxisY = reader.ReadSingle();
            float yaw = reader.ReadSingle();
            bool isJumpRequested = reader.ReadBoolean();

            return new InputCommand(tick, new float2(moveAxisX, moveAxisY), yaw, isJumpRequested);
        }
    }
}
