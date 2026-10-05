using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Как существо идёт к своей точке: набранная доля скорости, точка пути, когда просило путь и как продвигалось.</summary>
    /// <remarks>
    /// Пишет только <c>SteerMobsAlongPathsSystem</c>. Доля скорости меняется разгоном, а не скачком: скачок
    /// «стою — бегу» у самой цели давал десятки стартов и остановок в секунду и смену походки на каждом
    /// (журнал локомоции, 2026-09-29). Продвижение нужно, чтобы заметить застрявшее существо и попросить путь заново.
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
