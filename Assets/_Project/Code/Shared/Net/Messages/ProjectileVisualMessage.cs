using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct ProjectileVisualMessage : IBroadcast
    {
        public readonly uint SourceNetworkId;
        public readonly uint PredictionKey;

        public readonly ushort DefinitionId;
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly float Gravity;
        public readonly float LifetimeSeconds;

        public readonly bool StartsAtContact;

        public readonly int StraightTicks;

        public ProjectileVisualMessage(
            uint sourceNetworkId,
            uint predictionKey,
            ushort definitionId,
            Vector3 position,
            Vector3 velocity,
            float gravity,
            float lifetimeSeconds,
            bool startsAtContact = false,
            int straightTicks = 0
        )
        {
            SourceNetworkId = sourceNetworkId;
            PredictionKey = predictionKey;
            DefinitionId = definitionId;
            Position = position;
            Velocity = velocity;
            Gravity = gravity;
            LifetimeSeconds = lifetimeSeconds;
            StartsAtContact = startsAtContact;
            StraightTicks = straightTicks;
        }
    }
}
