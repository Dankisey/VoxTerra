using _Project.Code.Shared.Gameplay.Features.Movement;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Bridges
{
    /// <remarks>
    /// Читать габариты клиенту из своего ассета нельзя: предсказание считает те же тики, что и сервер,
    /// и разные числа дадут постоянную коррекцию.
    /// </remarks>
    public static class MovementBodySerializer
    {
        public static void WriteMovementBody(this Writer writer, MovementBody value)
        {
            writer.WriteSingle(value.Radius);
            writer.WriteSingle(value.Height);
            writer.WriteSingle(value.Speed);
            writer.WriteSingle(value.JumpSpeed);
            writer.WriteSingle(value.StepHeight);
            writer.WriteSingle(value.StepSpeed);
        }

        public static MovementBody ReadMovementBody(this Reader reader)
        {
            return new MovementBody
            {
                Radius = reader.ReadSingle(),
                Height = reader.ReadSingle(),
                Speed = reader.ReadSingle(),
                JumpSpeed = reader.ReadSingle(),
                StepHeight = reader.ReadSingle(),
                StepSpeed = reader.ReadSingle()
            };
        }
    }
}
