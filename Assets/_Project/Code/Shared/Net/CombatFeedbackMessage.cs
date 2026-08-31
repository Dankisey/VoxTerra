using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Подтверждённое сервером попадание только для клиентского отображения.</summary>
    /// <remarks>
    /// Урон уже применён общей симуляцией. Сообщение не даёт клиенту права менять здоровье:
    /// оно лишь несёт достаточно данных для числа, отдачи камеры и реакции жертвы.
    /// <c>FeedbackId</c> совпадает с заявленным тиком действия, поэтому владелец может
    /// подавить позднее подтверждение уже показанной предсказанной косметики.
    /// </remarks>
    public readonly struct CombatFeedbackMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint TargetNetworkId;
        public readonly ushort DefinitionId;
        public readonly ushort EffectId;
        public readonly uint FeedbackId;
        public readonly float Amount;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly bool CanMatchPrediction;

        public CombatFeedbackMessage(
            uint sourceNetworkId,
            uint targetNetworkId,
            ushort definitionId,
            ushort effectId,
            uint feedbackId,
            float amount,
            Vector3 position,
            Vector3 direction,
            bool canMatchPrediction)
        {
            SourceNetworkId = sourceNetworkId;
            TargetNetworkId = targetNetworkId;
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
