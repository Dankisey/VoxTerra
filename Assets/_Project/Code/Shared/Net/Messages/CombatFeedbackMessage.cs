using _Project.Code.Shared.Combat.Effects;
using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    /// <summary>Подтверждённое сервером попадание только для клиентского отображения.</summary>
    /// <remarks>
    /// <c>FeedbackId</c> — тик, в котором сработала задевшая инструкция: по нему владелец гасит позднее
    /// подтверждение уже показанной косметики, а если число разошлось, правит только цифру.
    /// </remarks>
    public readonly struct CombatFeedbackMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint TargetNetworkId;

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
