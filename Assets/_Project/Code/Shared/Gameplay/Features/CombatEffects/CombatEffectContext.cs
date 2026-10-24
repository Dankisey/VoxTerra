using _Project.Code.Shared.Combat.Effects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    public readonly struct CombatEffectContext
    {
        public readonly uint SourceNetworkId;

        public readonly CombatSourceKind SourceKind;

        public readonly ushort DefinitionId;
        public readonly uint BatchId;
        public readonly uint Tick;
        public readonly float Potency;
        public readonly float3 Origin;
        public readonly float3 Direction;

        public readonly bool IsHistoricallyValidated;

        public readonly bool IsAtWeakSpot;

        public CombatEffectContext(
            uint sourceNetworkId,
            CombatSourceKind sourceKind,
            ushort definitionId,
            uint batchId,
            uint tick,
            float potency,
            float3 origin,
            float3 direction,
            bool isHistoricallyValidated = false
        )
        {
            SourceNetworkId = sourceNetworkId;
            SourceKind = sourceKind;
            DefinitionId = definitionId;
            BatchId = batchId;
            Tick = tick;
            Potency = potency;
            Origin = origin;
            Direction = direction;
            IsHistoricallyValidated = isHistoricallyValidated;
            IsAtWeakSpot = false;
        }

        private CombatEffectContext(in CombatEffectContext source, bool isAtWeakSpot)
        {
            this = source;
            IsAtWeakSpot = isAtWeakSpot;
        }

        public CombatEffectContext WithWeakSpot(bool isAtWeakSpot)
        {
            return new CombatEffectContext(this, isAtWeakSpot);
        }
    }
}
