using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public enum MobDebugRequest : byte
    {
        SpawnInFront = 0,
        SpawnFlyingInFront = 1,
        SpawnPackInFront = 2,
        SpawnFlyingPackInFront = 3,
        SpawnRangedInFront = 4,
        SpawnRangedPackInFront = 5,
        SpawnLargeInFront = 6,
        SpawnCampInFront = 7
    }

    /// <summary>Отладочный запрос «поставь существо или стаю передо мной».</summary>
    public readonly struct MobDebugRequestMessage : IBroadcast
    {
        public readonly MobDebugRequest Request;

        public MobDebugRequestMessage(MobDebugRequest request)
        {
            Request = request;
        }
    }
}
