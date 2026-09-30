using _Project.Code.Shared.Combat;
using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Подтверждённое сервером попадание только для клиентского отображения.</summary>
    /// <remarks>
    /// Урон уже применён общей симуляцией. Сообщение не даёт клиенту права менять здоровье:
    /// оно лишь несёт достаточно данных для числа, отдачи камеры и реакции жертвы.
    /// <c>FeedbackId</c> совпадает с тиком, в котором сработала задевшая инструкция (для удара —
    /// тик его шага), поэтому владелец может
    /// подавить позднее подтверждение уже показанной предсказанной косметики — а если число
    /// разошлось, поправить только цифру.
    /// </remarks>
    public readonly struct CombatFeedbackMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint TargetNetworkId;

        /// <summary>Вид источника: без него номер действия неотличим от номера снаряда.</summary>
        public readonly CombatSourceKind SourceKind;

        public readonly ushort DefinitionId;
        public readonly ushort EffectId;
        public readonly uint FeedbackId;

        /// <summary>Полная сила удара с множителями, без обрезки по остатку здоровья цели.</summary>
        public readonly float Amount;

        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly bool CanMatchPrediction;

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
        }
    }
}
