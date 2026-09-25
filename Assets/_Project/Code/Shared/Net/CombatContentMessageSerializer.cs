using _Project.Code.Shared.Combat;
using FishNet.Serializing;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Ручная сериализация content hash и параметров боевого прицела.</summary>
    public static class CombatContentMessageSerializer
    {
        public static void WriteCombatContentMessage(this Writer writer, CombatContentMessage value)
        {
            writer.WriteUInt64(value.Hash);
            writer.WriteCombatAimParams(value.Aim);
        }

        public static CombatContentMessage ReadCombatContentMessage(this Reader reader)
        {
            ulong hash = reader.ReadUInt64();
            CombatAimParams aim = reader.ReadCombatAimParams();

            return new CombatContentMessage(hash, aim);
        }

        public static void WriteCombatAimParams(this Writer writer, CombatAimParams value)
        {
            writer.WriteSingle(value.MinZoom);
            writer.WriteSingle(value.MaxZoom);
            writer.WriteVector3(value.ShoulderOffset);
            writer.WriteVector3(value.PivotOffset);
            writer.WriteSingle(value.CollisionMargin);
            writer.WriteSingle(value.CollisionProbeRadius);
        }

        public static CombatAimParams ReadCombatAimParams(this Reader reader)
        {
            return new CombatAimParams
            {
                MinZoom = reader.ReadSingle(),
                MaxZoom = reader.ReadSingle(),
                ShoulderOffset = reader.ReadVector3(),
                PivotOffset = reader.ReadVector3(),
                CollisionMargin = reader.ReadSingle(),
                CollisionProbeRadius = reader.ReadSingle()
            };
        }
    }
}
