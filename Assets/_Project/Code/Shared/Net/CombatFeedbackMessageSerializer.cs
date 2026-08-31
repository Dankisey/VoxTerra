using _Project.Code.Shared.Combat;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net
{
    /// <summary>Ручной FishNet-формат transient-события попадания.</summary>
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
        }

        public static CombatFeedbackMessage ReadCombatFeedbackMessage(this Reader reader)
        {
            return new CombatFeedbackMessage(
                reader.ReadUInt32(),
                reader.ReadUInt32(),
                (CombatSourceKind)reader.ReadUInt8Unpacked(),
                reader.ReadUInt16(),
                reader.ReadUInt16(),
                reader.ReadUInt32(),
                reader.ReadSingle(),
                reader.ReadVector3(),
                reader.ReadVector3(),
                reader.ReadBoolean());
        }
    }
}
