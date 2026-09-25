using FishNet.Serializing;

namespace _Project.Code.Shared.Net
{
    /// <summary>Ручной FishNet-формат transient-события зоны.</summary>
    public static class ZoneVisualMessageSerializer
    {
        public static void WriteZoneVisualMessage(this Writer writer, ZoneVisualMessage value)
        {
            writer.WriteUInt32(value.Key);
            writer.WriteUInt16(value.DefinitionId);
            writer.WriteVector3(value.Position);
            writer.WriteSingle(value.Radius);
            writer.WriteSingle(value.Height);
            writer.WriteSingle(value.LifetimeSeconds);
        }

        public static ZoneVisualMessage ReadZoneVisualMessage(this Reader reader)
        {
            uint key = reader.ReadUInt32();
            ushort definitionId = reader.ReadUInt16();

            return new ZoneVisualMessage(
                key,
                definitionId,
                reader.ReadVector3(),
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle());
        }
    }
}
