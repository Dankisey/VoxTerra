using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct ZoneRemovedMessage : IBroadcast
    {
        public readonly uint Key;

        public ZoneRemovedMessage(uint key)
        {
            Key = key;
        }
    }
}
