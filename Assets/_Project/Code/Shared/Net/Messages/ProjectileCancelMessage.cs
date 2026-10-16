using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct ProjectileCancelMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint PredictionKey;

        public ProjectileCancelMessage(uint sourceNetworkId, uint predictionKey)
        {
            SourceNetworkId = sourceNetworkId;
            PredictionKey = predictionKey;
        }
    }
}
