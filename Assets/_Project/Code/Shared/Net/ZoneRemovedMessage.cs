using FishNet.Broadcast;

namespace _Project.Code.Shared.Net
{
    /// <summary>Убирает область зоны независимо от существования её владельца.</summary>
    public readonly struct ZoneRemovedMessage : IBroadcast
    {
        public readonly uint Key;

        public ZoneRemovedMessage(uint key)
        {
            Key = key;
        }
    }
}
