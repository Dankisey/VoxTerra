using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct CombatParryMessage : IBroadcast
    {
        public readonly uint ParrierNetworkId;

        public readonly uint SourceNetworkId;

        public readonly Vector3 Position;

        public readonly uint OriginalTick;

        public readonly bool ReactsOnSource;

        public CombatParryMessage(uint parrierNetworkId, uint sourceNetworkId, Vector3 position, uint originalTick, bool reactsOnSource = true)
        {
            ParrierNetworkId = parrierNetworkId;
            SourceNetworkId = sourceNetworkId;
            Position = position;
            OriginalTick = originalTick;
            ReactsOnSource = reactsOnSource;
        }
    }
}
