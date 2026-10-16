using FishNet.Serializing;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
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
            Vector3 position = reader.ReadVector3();
            float radius = reader.ReadSingle();
            float height = reader.ReadSingle();
            float lifetimeSeconds = reader.ReadSingle();

            return new ZoneVisualMessage(key, definitionId, position, radius, height, lifetimeSeconds);
        }
    }
}
