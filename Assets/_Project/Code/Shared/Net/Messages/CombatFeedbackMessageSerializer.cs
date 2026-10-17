using _Project.Code.Shared.Combat.Effects;
using FishNet.Serializing;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public static class CombatFeedbackMessageSerializer
    {
        public static void WriteCombatFeedbackMessage(this Writer writer, CombatFeedbackMessage value)
        {
            writer.WriteUInt32(value.SourceNetworkId);
            writer.WriteUInt32(value.TargetNetworkId);
            writer.WriteUInt8Unpacked((byte)value.SourceKind);
            writer.WriteUInt16(value.DefinitionId);
            writer.WriteUInt16(value.EffectId);
            writer.WriteUInt32(value.FeedbackId);
            writer.WriteSingle(value.Amount);
            writer.WriteVector3(value.Position);
            writer.WriteVector3(value.Direction);
            writer.WriteBoolean(value.CanMatchPrediction);
            writer.WriteBoolean(value.IsAtWeakSpot);
        }

        public static CombatFeedbackMessage ReadCombatFeedbackMessage(this Reader reader)
        {
            uint sourceNetworkId = reader.ReadUInt32();
            uint targetNetworkId = reader.ReadUInt32();
            CombatSourceKind sourceKind = (CombatSourceKind)reader.ReadUInt8Unpacked();
            ushort definitionId = reader.ReadUInt16();
            ushort effectId = reader.ReadUInt16();
            uint feedbackId = reader.ReadUInt32();
            float amount = reader.ReadSingle();
            Vector3 position = reader.ReadVector3();
            Vector3 direction = reader.ReadVector3();
            bool canMatchPrediction = reader.ReadBoolean();
            bool isAtWeakSpot = reader.ReadBoolean();

            return new CombatFeedbackMessage(
                sourceNetworkId,
                targetNetworkId,
                sourceKind,
                definitionId,
                effectId,
                feedbackId,
                amount,
                position,
                direction,
                canMatchPrediction
            )
                .WithWeakSpot(isAtWeakSpot);
        }
    }
}
