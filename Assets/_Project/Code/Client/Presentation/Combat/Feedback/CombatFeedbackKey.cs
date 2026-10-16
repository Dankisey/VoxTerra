using System;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Net.Messages;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Один эффект урона одного действия по одной цели.</summary>
    public readonly struct CombatFeedbackKey : IEquatable<CombatFeedbackKey>
    {
        private const int HASH_MULTIPLIER = 397;

        private readonly uint _sourceNetworkId;
        private readonly uint _targetNetworkId;
        private readonly CombatSourceKind _sourceKind;
        private readonly ushort _definitionId;
        private readonly ushort _effectId;
        private readonly uint _feedbackId;

        public CombatFeedbackKey(CombatFeedbackMessage message)
        {
            _sourceNetworkId = message.SourceNetworkId;
            _targetNetworkId = message.TargetNetworkId;
            _sourceKind = message.SourceKind;
            _definitionId = message.DefinitionId;
            _effectId = message.EffectId;
            _feedbackId = message.FeedbackId;
        }

        public bool Equals(CombatFeedbackKey other)
        {
            return _sourceNetworkId == other._sourceNetworkId
                && _targetNetworkId == other._targetNetworkId
                && _sourceKind == other._sourceKind
                && _definitionId == other._definitionId
                && _effectId == other._effectId
                && _feedbackId == other._feedbackId;
        }

        public override bool Equals(object obj)
        {
            return obj is CombatFeedbackKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)_sourceNetworkId;
                hash = (hash * HASH_MULTIPLIER) ^ (int)_targetNetworkId;
                hash = (hash * HASH_MULTIPLIER) ^ (byte)_sourceKind;
                hash = (hash * HASH_MULTIPLIER) ^ _definitionId;
                hash = (hash * HASH_MULTIPLIER) ^ _effectId;
                hash = (hash * HASH_MULTIPLIER) ^ (int)_feedbackId;

                return hash;
            }
        }
    }
}
