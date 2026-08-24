using FishNet.CodeGenerating;
using FishNet.Serializing;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Сериализация <see cref="MovementSnapshot"/> для сети.
    /// </summary>
    /// <remarks>
    /// Написана руками по той же причине, что и сериализатор ввода: снимок состояния едет
    /// каждый тик каждому клиенту, и его формат надо держать на виду, а не полагаться
    /// на то, что кодогенератор правильно разберёт типы <c>Unity.Mathematics</c>.
    ///
    /// Числа пишутся без упаковки: снимок сравнивается с предсказанным состоянием
    /// на равенство, и потеря младших бит превратилась бы в вечную коррекцию.
    /// </remarks>
    public static class MovementSnapshotSerializer
    {
        /// <summary>
        /// Сравнение двух снимков. Нужно по той же причине, что и у команды ввода:
        /// сгенерированный компаратор для <c>float3</c> даёт невалидный IL, потому что
        /// у типов <c>Unity.Mathematics</c> оператор <c>==</c> возвращает вектор, а не флаг.
        /// </summary>
        [CustomComparer]
        public static bool CompareMovementSnapshot(MovementSnapshot left, MovementSnapshot right)
        {
            return left.Tick == right.Tick
                && left.IsGrounded == right.IsGrounded
                && left.Position.x == right.Position.x
                && left.Position.y == right.Position.y
                && left.Position.z == right.Position.z
                && left.Velocity.x == right.Velocity.x
                && left.Velocity.y == right.Velocity.y
                && left.Velocity.z == right.Velocity.z;
        }

        public static void WriteMovementSnapshot(this Writer writer, MovementSnapshot value)
        {
            writer.WriteUInt32(value.Tick);
            writer.WriteSingle(value.Position.x);
            writer.WriteSingle(value.Position.y);
            writer.WriteSingle(value.Position.z);
            writer.WriteSingle(value.Velocity.x);
            writer.WriteSingle(value.Velocity.y);
            writer.WriteSingle(value.Velocity.z);
            writer.WriteBoolean(value.IsGrounded);
        }

        public static MovementSnapshot ReadMovementSnapshot(this Reader reader)
        {
            uint tick = reader.ReadUInt32();
            float positionX = reader.ReadSingle();
            float positionY = reader.ReadSingle();
            float positionZ = reader.ReadSingle();
            float velocityX = reader.ReadSingle();
            float velocityY = reader.ReadSingle();
            float velocityZ = reader.ReadSingle();
            bool isGrounded = reader.ReadBoolean();

            return new MovementSnapshot(
                tick,
                new float3(positionX, positionY, positionZ),
                new float3(velocityX, velocityY, velocityZ),
                isGrounded);
        }
    }
}
