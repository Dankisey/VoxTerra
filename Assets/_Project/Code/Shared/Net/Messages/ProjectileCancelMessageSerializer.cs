using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Messages
{
    public static class ProjectileCancelMessageSerializer
    {
        public static void WriteProjectileCancelMessage(this Writer writer, ProjectileCancelMessage value)
        {
            writer.WriteUInt32(value.SourceNetworkId);
            writer.WriteUInt32(value.PredictionKey);
        }

        public static ProjectileCancelMessage ReadProjectileCancelMessage(this Reader reader)
        {
            uint sourceNetworkId = reader.ReadUInt32();
            uint predictionKey = reader.ReadUInt32();

            return new ProjectileCancelMessage(sourceNetworkId, predictionKey);
        }
    }
}
