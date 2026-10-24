using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct ZoneVisualMessage : IBroadcast
    {
        public readonly uint Key;

        public readonly ushort DefinitionId;

        public readonly Vector3 Position;

        public readonly float Radius;
        public readonly float Height;
        public readonly float LifetimeSeconds;

        public ZoneVisualMessage(
            uint key,
            ushort definitionId,
            Vector3 position,
            float radius,
            float height,
            float lifetimeSeconds
        )
        {
            Key = key;
            DefinitionId = definitionId;
            Position = position;
            Radius = radius;
            Height = height;
            LifetimeSeconds = lifetimeSeconds;
        }
    }
}
