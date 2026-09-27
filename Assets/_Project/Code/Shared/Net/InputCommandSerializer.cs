using FishNet.CodeGenerating;
using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <remarks>
    /// Пакет ввода — самая частая посылка в игре, поэтому формат написан руками и виден глазами.
    /// FishNet находит методы по имени <c>Write&lt;Тип&gt;</c> / <c>Read&lt;Тип&gt;</c>:
    /// переименование сломает сериализацию молча.
    /// </remarks>
    public static class InputCommandSerializer
    {
        /// <remarks>
        /// Без ручного компаратора FishNet генерирует свой и падает с <c>InvalidProgramException</c>
        /// на первом тике: у <c>float2</c> оператор <c>==</c> возвращает <c>bool2</c>.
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
                && left.CameraPosition.z == right.CameraPosition.z
                && left.AimPoint.x == right.AimPoint.x
                && left.AimPoint.y == right.AimPoint.y
                && left.AimPoint.z == right.AimPoint.z
                && left.AimTargetNetworkId == right.AimTargetNetworkId;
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
            writer.WriteSingle(value.AimPoint.x);
            writer.WriteSingle(value.AimPoint.y);
            writer.WriteSingle(value.AimPoint.z);
            writer.WriteUInt32(value.AimTargetNetworkId);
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
            float aimPointX = reader.ReadSingle();
            float aimPointY = reader.ReadSingle();
            float aimPointZ = reader.ReadSingle();
            uint aimTargetNetworkId = reader.ReadUInt32();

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
                new float3(cameraX, cameraY, cameraZ),
                new float3(aimPointX, aimPointY, aimPointZ),
                aimTargetNetworkId
            );
        }
    }
}
