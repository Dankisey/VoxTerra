using FishNet.Broadcast;

namespace _Project.Code.Shared.Net
{
    /// <summary>Что именно просит отладочная клавиша существ.</summary>
    public enum MobDebugRequest : byte
    {
        SpawnInFront = 0,
        SpawnFlyingInFront = 1,
        SpawnPackInFront = 2,
        SpawnFlyingPackInFront = 3,
        SpawnRangedInFront = 4,
        SpawnRangedPackInFront = 5
    }

    /// <summary>Отладочный запрос «поставь существо или стаю передо мной». Едет от клиента серверу.</summary>
    /// <remarks>
    /// Намерение, а не результат (инвариант 10): где именно и какое существо встанет, решает сервер,
    /// и сущность создаёт только он. Нужен для отдельной проверки типа врага вне естественного лагеря.
    /// </remarks>
    public readonly struct MobDebugRequestMessage : IBroadcast
    {
        public readonly MobDebugRequest Request;

        public MobDebugRequestMessage(MobDebugRequest request)
        {
            Request = request;
        }
    }
}
