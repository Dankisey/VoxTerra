using _Project.Code.Shared.Combat.Effects;
using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct CombatFeedbackMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint TargetNetworkId;

        public readonly CombatSourceKind SourceKind;

        public readonly ushort DefinitionId;
        public readonly ushort EffectId;
        public readonly uint FeedbackId;

        public readonly float Amount;

        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly bool CanMatchPrediction;

        public readonly bool IsAtWeakSpot;

        public CombatFeedbackMessage(
            uint sourceNetworkId,
            uint targetNetworkId,
            CombatSourceKind sourceKind,
            ushort definitionId,
            ushort effectId,
            uint feedbackId,
            float amount,
            Vector3 position,
            Vector3 direction,
            bool canMatchPrediction
        )
        {
            SourceNetworkId = sourceNetworkId;
            TargetNetworkId = targetNetworkId;
            SourceKind = sourceKind;
            DefinitionId = definitionId;
            EffectId = effectId;
            FeedbackId = feedbackId;
            Amount = amount;
            Position = position;
            Direction = direction;
            CanMatchPrediction = canMatchPrediction;
            IsAtWeakSpot = false;
        }

        private CombatFeedbackMessage(in CombatFeedbackMessage source, bool isAtWeakSpot)
        {
            this = source;
            IsAtWeakSpot = isAtWeakSpot;
        }

        public CombatFeedbackMessage WithWeakSpot(bool isAtWeakSpot)
        {
            return new CombatFeedbackMessage(this, isAtWeakSpot);
        }
    }
}
