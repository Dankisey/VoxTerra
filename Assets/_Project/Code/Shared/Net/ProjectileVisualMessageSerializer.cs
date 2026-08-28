using FishNet.Serializing;

namespace _Project.Code.Shared.Net
{
    /// <summary>Ручной FishNet-формат transient-события стрелы.</summary>
    public static class ProjectileVisualMessageSerializer
    {
        public static void WriteProjectileVisualMessage(this Writer writer, ProjectileVisualMessage value)
        {
            writer.WriteUInt32(value.SourceNetworkId);
            writer.WriteUInt32(value.PredictionKey);
            writer.WriteVector3(value.Position);
            writer.WriteVector3(value.Velocity);
            writer.WriteSingle(value.Gravity);
            writer.WriteSingle(value.LifetimeSeconds);
        }

        public static ProjectileVisualMessage ReadProjectileVisualMessage(this Reader reader)
        {
            uint sourceNetworkId = reader.ReadUInt32();
            uint predictionKey = reader.ReadUInt32();

            return new ProjectileVisualMessage(
                sourceNetworkId,
                predictionKey,
                reader.ReadVector3(),
                reader.ReadVector3(),
                reader.ReadSingle(),
                reader.ReadSingle());
        }
    }
}
