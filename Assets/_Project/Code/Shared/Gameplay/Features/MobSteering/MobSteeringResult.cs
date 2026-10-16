using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Следующее состояние и запросы, которые применяет только система рулёжки.</summary>
    public struct MobSteeringResult
    {
        public float SpeedShare;
        public int WaypointIndex;
        public uint PathFoundAtTick;
        public uint LastRequestTick;
        public float3 ProgressPosition;
        public uint ProgressTick;
        public float3 Direction;
        public bool IsArrived;
        public bool FollowsPath;
        public bool RequestsPath;
        public bool RequestsJump;
        public bool ChangesFlightHeight;
        public float FlightHeight;

        public MobSteeringResult(MobSteeringComponent steering, bool isArrived)
        {
            this = default;
            SpeedShare = steering.SpeedShare;
            WaypointIndex = steering.WaypointIndex;
            PathFoundAtTick = steering.PathFoundAtTick;
            LastRequestTick = steering.LastRequestTick;
            ProgressPosition = steering.ProgressPosition;
            ProgressTick = steering.ProgressTick;
            IsArrived = isArrived;
        }
    }
}
