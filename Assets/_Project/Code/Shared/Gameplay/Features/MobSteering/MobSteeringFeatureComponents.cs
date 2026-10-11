using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <remarks>
    /// Доля скорости меняется разгоном, а не скачком: скачок «стою — бегу» у самой цели давал бы десятки
    /// стартов и остановок в секунду. Продвижение нужно, чтобы заметить застрявшее существо.
    /// </remarks>
    [Game]
    public sealed class MobSteeringComponent : IComponent
    {
        public float SpeedShare;
        public int WaypointIndex;
        public uint PathFoundAtTick;
        public uint LastRequestTick;
        public float3 ProgressPosition;
        public uint ProgressTick;
    }
}
