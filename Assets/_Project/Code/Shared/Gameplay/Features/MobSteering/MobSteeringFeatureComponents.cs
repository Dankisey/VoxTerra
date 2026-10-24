using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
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
