using FishNet.Serializing;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public static class ProjectileRestMessageSerializer
    {
        public static void WriteProjectileRestMessage(this Writer writer, ProjectileRestMessage value)
        {
            writer.WriteUInt32(value.SourceNetworkId);
            writer.WriteUInt32(value.PredictionKey);
            writer.WriteUInt16(value.DefinitionId);
            writer.WriteVector3(value.Position);
            writer.WriteVector3(value.Direction);
            writer.WriteUInt32(value.UntilTick);
            writer.WriteUInt32(value.SurfaceNetworkId);
            writer.WriteVector3(value.LocalPosition);
            writer.WriteVector3(value.LocalDirection);
        }

        public static ProjectileRestMessage ReadProjectileRestMessage(this Reader reader)
        {
            uint sourceNetworkId = reader.ReadUInt32();
            uint predictionKey = reader.ReadUInt32();
            ushort definitionId = reader.ReadUInt16();
            Vector3 position = reader.ReadVector3();
            Vector3 direction = reader.ReadVector3();
            uint untilTick = reader.ReadUInt32();
            uint surfaceNetworkId = reader.ReadUInt32();
            Vector3 localPosition = reader.ReadVector3();
            Vector3 localDirection = reader.ReadVector3();

            return new ProjectileRestMessage(
                sourceNetworkId, predictionKey, definitionId, position, direction, untilTick, surfaceNetworkId, localPosition, localDirection
            );
        }
    }
}
