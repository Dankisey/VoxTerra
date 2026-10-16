using System.Collections.Generic;
using _Project.Code.Shared.Net.Messages;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Не даёт серверному подтверждению повторить вспышку, которую владелец уже предсказал.</summary>
    /// <remarks>
    /// Ключ — кто парировал, кто бил и тик удара. Тик берётся из удара, а не из момента доставки,
    /// поэтому предсказание и подтверждение сходятся.
    /// </remarks>
    public sealed class ParryDeduplicator
    {
        private const int CAPACITY = 64;
        private const int TARGET_SHIFT = 40;
        private const int SOURCE_SHIFT = 20;

        private readonly HashSet<long> _shown = new HashSet<long>();
        private readonly Queue<long> _order = new Queue<long>();

        public bool IsNew(CombatParryMessage message)
        {
            long key = KeyOf(message);

            if (_shown.Add(key) == false)
                return false;

            _order.Enqueue(key);

            while (_order.Count > CAPACITY)
                _shown.Remove(_order.Dequeue());

            return true;
        }

        public void Clear()
        {
            _shown.Clear();
            _order.Clear();
        }

        private static long KeyOf(CombatParryMessage message)
        {
            return ((long)message.ParrierNetworkId << TARGET_SHIFT)
                ^ ((long)message.SourceNetworkId << SOURCE_SHIFT)
                ^ message.OriginalTick;
        }
    }
}
