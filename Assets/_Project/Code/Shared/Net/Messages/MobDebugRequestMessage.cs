using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public enum MobDebugRequest : byte
    {
        SpawnInFront = 0,
        SpawnFlyingInFront = 1,
        SpawnPackInFront = 2,
        SpawnFlyingPackInFront = 3,
        SpawnGoblinInFront = 4,
        SpawnGoblinPackInFront = 5,
        SpawnLargeInFront = 6,
        SpawnCampInFront = 7
    }

    public readonly struct MobDebugRequestMessage : IBroadcast
    {
        public readonly MobDebugRequest Request;

        public MobDebugRequestMessage(MobDebugRequest request)
        {
            Request = request;
        }
    }
}
