using _Project.Code.Shared.Net.Replication;
using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Shared.Net.Bridges
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityReplicator))]
    public sealed class MobNetworkBridge : NetworkBehaviour
    {
        public bool NeedsOwnSmoothing => IsServerStarted;
    }
}
