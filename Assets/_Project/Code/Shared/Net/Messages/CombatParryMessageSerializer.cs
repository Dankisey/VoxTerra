using FishNet.Serializing;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public static class CombatParryMessageSerializer
    {
        public static void WriteCombatParryMessage(this Writer writer, CombatParryMessage value)
        {
            writer.WriteUInt32(value.ParrierNetworkId);
            writer.WriteUInt32(value.SourceNetworkId);
            writer.WriteVector3(value.Position);
            writer.WriteUInt32(value.OriginalTick);
            writer.WriteBoolean(value.ReactsOnSource);
        }

        public static CombatParryMessage ReadCombatParryMessage(this Reader reader)
        {
            uint parrierNetworkId = reader.ReadUInt32();
            uint sourceNetworkId = reader.ReadUInt32();
            Vector3 position = reader.ReadVector3();
            uint originalTick = reader.ReadUInt32();
            bool reactsOnSource = reader.ReadBoolean();

            return new CombatParryMessage(parrierNetworkId, sourceNetworkId, position, originalTick, reactsOnSource);
        }
    }
}
