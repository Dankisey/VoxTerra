using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Останавливает визуал снаряда в подтверждённой сервером точке контакта.</summary>
    public readonly struct ProjectileRestMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint PredictionKey;
        public readonly ushort DefinitionId;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly uint UntilTick;
        public readonly uint SurfaceNetworkId;
        public readonly Vector3 LocalPosition;
        public readonly Vector3 LocalDirection;

        public ProjectileRestMessage(
            uint sourceNetworkId,
            uint predictionKey,
            ushort definitionId,
            Vector3 position,
            Vector3 direction,
            uint untilTick,
            uint surfaceNetworkId,
            Vector3 localPosition,
            Vector3 localDirection
        )
        {
            SourceNetworkId = sourceNetworkId;
            PredictionKey = predictionKey;
            DefinitionId = definitionId;
            Position = position;
            Direction = direction;
            UntilTick = untilTick;
            SurfaceNetworkId = surfaceNetworkId;
            LocalPosition = localPosition;
            LocalDirection = localDirection;
        }
    }
}
