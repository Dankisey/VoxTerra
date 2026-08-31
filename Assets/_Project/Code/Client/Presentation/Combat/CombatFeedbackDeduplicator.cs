using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Не даёт серверному подтверждению повторить уже показанную косметику владельца.</summary>
    public sealed class CombatFeedbackDeduplicator
    {
        private const int DEFAULT_CAPACITY = 128;

        private readonly int _capacity;
        private readonly HashSet<CombatFeedbackKey> _seen = new HashSet<CombatFeedbackKey>();
        private readonly Queue<CombatFeedbackKey> _order = new Queue<CombatFeedbackKey>();

        public CombatFeedbackDeduplicator(int capacity = DEFAULT_CAPACITY)
        {
            _capacity = Math.Max(1, capacity);
        }

        /// <summary>Возвращает <c>true</c>, если событие надо показать впервые.</summary>
        public bool ShouldPresent(CombatFeedbackMessage message)
        {
            if (message.CanMatchPrediction == false)
                return true;

            CombatFeedbackKey key = new CombatFeedbackKey(message);

            if (_seen.Add(key) == false)
                return false;

            _order.Enqueue(key);
            Trim();

            return true;
        }

        public void Clear()
        {
            _seen.Clear();
            _order.Clear();
        }

        private void Trim()
        {
            while (_order.Count > _capacity)
                _seen.Remove(_order.Dequeue());
        }
    }

    /// <summary>Один damage effect одного действия по одной сетевой цели.</summary>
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
