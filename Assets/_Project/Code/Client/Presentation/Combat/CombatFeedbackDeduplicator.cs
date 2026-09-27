using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Что делать с пришедшим попаданием.</summary>
    public enum CombatFeedbackDecision
    {
        /// <summary>Показать целиком: цифру, вспышку, hit-stop и отдачу.</summary>
        Present,

        /// <summary>Уже показано ровно с этим числом.</summary>
        Skip,

        /// <summary>Уже показано, но с другим числом: поправить только цифру.</summary>
        CorrectAmount
    }

    /// <summary>Не даёт серверному подтверждению повторить уже показанную косметику владельца.</summary>
    /// <remarks>
    /// Предсказание знает множители урона с задержкой сети и на старте бафа может ошибиться в числе.
    /// Тогда подтверждение правит цифру, а не рисует попадание второй раз.
    /// </remarks>
    public sealed class CombatFeedbackDeduplicator
    {
        private const int DEFAULT_CAPACITY = 128;

        private readonly int _capacity;
        private readonly Dictionary<CombatFeedbackKey, float> _shownAmounts = new Dictionary<CombatFeedbackKey, float>();
        private readonly Queue<CombatFeedbackKey> _order = new Queue<CombatFeedbackKey>();

        public CombatFeedbackDeduplicator(int capacity = DEFAULT_CAPACITY)
        {
            _capacity = Math.Max(1, capacity);
        }

        public CombatFeedbackDecision Decide(CombatFeedbackMessage message)
        {
            if (message.CanMatchPrediction == false)
                return CombatFeedbackDecision.Present;

            CombatFeedbackKey key = new CombatFeedbackKey(message);

            if (_shownAmounts.TryGetValue(key, out float shownAmount) == false)
            {
                Remember(key, message.Amount);

                return CombatFeedbackDecision.Present;
            }

            bool isSameAmount = shownAmount == message.Amount;

            if (isSameAmount)
                return CombatFeedbackDecision.Skip;

            _shownAmounts[key] = message.Amount;

            return CombatFeedbackDecision.CorrectAmount;
        }

        public void Clear()
        {
            _shownAmounts.Clear();
            _order.Clear();
        }

        private void Remember(CombatFeedbackKey key, float amount)
        {
            _shownAmounts.Add(key, amount);
            _order.Enqueue(key);

            while (_order.Count > _capacity)
                _shownAmounts.Remove(_order.Dequeue());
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
