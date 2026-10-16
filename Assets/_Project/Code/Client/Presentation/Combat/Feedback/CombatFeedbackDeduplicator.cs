using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net.Messages;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Не даёт серверному подтверждению повторить уже показанную косметику владельца.</summary>
    /// <remarks>
    /// Предсказание узнаёт множители урона с задержкой сети и на старте бафа может ошибиться в числе.
    /// Тогда подтверждение правит цифру, а не рисует попадание второй раз.
    /// </remarks>
    public sealed class CombatFeedbackDeduplicator
    {
        private const int DEFAULT_CAPACITY = 128;
        private const int MIN_CAPACITY = 1;

        private readonly int _capacity;
        private readonly Dictionary<CombatFeedbackKey, float> _shownAmounts = new Dictionary<CombatFeedbackKey, float>();
        private readonly Queue<CombatFeedbackKey> _order = new Queue<CombatFeedbackKey>();

        public CombatFeedbackDeduplicator(int capacity = DEFAULT_CAPACITY)
        {
            _capacity = Math.Max(MIN_CAPACITY, capacity);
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
}
