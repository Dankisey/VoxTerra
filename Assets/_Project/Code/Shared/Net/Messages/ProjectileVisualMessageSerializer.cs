using FishNet.Serializing;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public static class ProjectileVisualMessageSerializer
    {
        public static void WriteProjectileVisualMessage(this Writer writer, ProjectileVisualMessage value)
        {
            writer.WriteUInt32(value.SourceNetworkId);
            writer.WriteUInt32(value.PredictionKey);
            writer.WriteUInt16(value.DefinitionId);
            writer.WriteVector3(value.Position);
            writer.WriteVector3(value.Velocity);
            writer.WriteSingle(value.Gravity);
            writer.WriteSingle(value.LifetimeSeconds);
            writer.WriteBoolean(value.StartsAtContact);
            writer.WriteInt32(value.StraightTicks);
        }

        public static ProjectileVisualMessage ReadProjectileVisualMessage(this Reader reader)
        {
            uint sourceNetworkId = reader.ReadUInt32();
            uint predictionKey = reader.ReadUInt32();
            ushort definitionId = reader.ReadUInt16();
            Vector3 position = reader.ReadVector3();
            Vector3 velocity = reader.ReadVector3();
            float gravity = reader.ReadSingle();
            float lifetimeSeconds = reader.ReadSingle();
            bool startsAtContact = reader.ReadBoolean();
            int straightTicks = reader.ReadInt32();

            return new ProjectileVisualMessage(
                sourceNetworkId,
                predictionKey,
                definitionId,
                position,
                velocity,
                gravity,
                lifetimeSeconds,
                startsAtContact,
                straightTicks
            );
        }
    }
}
