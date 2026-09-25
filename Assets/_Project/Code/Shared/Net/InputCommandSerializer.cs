using FishNet.CodeGenerating;
using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сериализация <see cref="InputCommand"/> для сети.
    /// </summary>
    /// <remarks>
    /// Написана руками, а не отдана кодогенератору FishNet: формат пакета ввода — самая
    /// частая посылка в игре, и держать его на виду дешевле, чем гадать, что именно
    /// сгенерировалось из полей <c>Unity.Mathematics</c>.
    ///
    /// FishNet находит эти методы по имени: <c>Write&lt;Имя типа&gt;</c> и <c>Read&lt;Имя типа&gt;</c>.
    /// Переименование сломает сериализацию молча, на этапе кодогенерации.
    /// </remarks>
    public static class InputCommandSerializer
    {
        /// <summary>
        /// Сравнение двух команд. Нужно предсказанию, чтобы понять, изменился ли ввод.
        /// </summary>
        /// <remarks>
        /// Написано руками не для красоты: без него FishNet генерирует компаратор сам
        /// и падает с <c>InvalidProgramException</c> прямо в рантайме. Виноват
        /// <c>Unity.Mathematics</c>: у <c>float2</c> оператор <c>==</c> возвращает
        /// <c>bool2</c>, а не <c>bool</c>, — генератор рассчитывает на <c>bool</c>
        /// и собирает невалидный IL. Ошибка вылезает не при компиляции, а на первом же тике.
        /// </remarks>
        [CustomComparer]
        public static bool CompareInputCommand(InputCommand left, InputCommand right)
        {
            return left.Tick == right.Tick
                && left.MoveAxis.x == right.MoveAxis.x
                && left.MoveAxis.y == right.MoveAxis.y
                && left.Yaw == right.Yaw
                && left.Pitch == right.Pitch
                && left.IsJumpHeld == right.IsJumpHeld
                && left.HeldButtons == right.HeldButtons
                && left.PressedButtons == right.PressedButtons
                && left.CombatZoom == right.CombatZoom
                && left.RequestId == right.RequestId
                && left.ClaimedTick == right.ClaimedTick
                && left.CameraPosition.x == right.CameraPosition.x
                && left.CameraPosition.y == right.CameraPosition.y
                && left.CameraPosition.z == right.CameraPosition.z;
        }

        public static void WriteInputCommand(this Writer writer, InputCommand value)
        {
            writer.WriteUInt32(value.Tick);
            writer.WriteSingle(value.MoveAxis.x);
            writer.WriteSingle(value.MoveAxis.y);
            writer.WriteSingle(value.Yaw);
            writer.WriteSingle(value.Pitch);
            writer.WriteBoolean(value.IsJumpHeld);
            writer.WriteUInt8Unpacked((byte)value.HeldButtons);
            writer.WriteUInt8Unpacked((byte)value.PressedButtons);
            writer.WriteUInt8Unpacked(value.CombatZoom);
            writer.WriteUInt16(value.RequestId);
            writer.WriteUInt32(value.ClaimedTick);
            writer.WriteSingle(value.CameraPosition.x);
            writer.WriteSingle(value.CameraPosition.y);
            writer.WriteSingle(value.CameraPosition.z);
        }

        public static InputCommand ReadInputCommand(this Reader reader)
        {
            uint tick = reader.ReadUInt32();
            float moveAxisX = reader.ReadSingle();
            float moveAxisY = reader.ReadSingle();
            float yaw = reader.ReadSingle();
            float pitch = reader.ReadSingle();
            bool isJumpHeld = reader.ReadBoolean();
            PlayerInputButtons heldButtons = (PlayerInputButtons)reader.ReadUInt8Unpacked();
            PlayerInputButtons pressedButtons = (PlayerInputButtons)reader.ReadUInt8Unpacked();
            byte combatZoom = reader.ReadUInt8Unpacked();
            ushort requestId = reader.ReadUInt16();
            uint claimedTick = reader.ReadUInt32();
            float cameraX = reader.ReadSingle();
            float cameraY = reader.ReadSingle();
            float cameraZ = reader.ReadSingle();

            return new InputCommand(
                tick,
                new float2(moveAxisX, moveAxisY),
                yaw,
                pitch,
                isJumpHeld,
                heldButtons,
                pressedButtons,
                combatZoom,
                requestId,
                claimedTick,
                new float3(cameraX, cameraY, cameraZ));
        }
    }
}
