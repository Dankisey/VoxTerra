using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Server.Net
{
    public sealed class NetworkObjectRegistry
    {
        private readonly Dictionary<uint, Transform> _transformsByNetworkId = new();
        private readonly Dictionary<uint, NetworkBehaviour> _bridgesByNetworkId = new();

        public void Register(uint networkId, Transform objectTransform, NetworkBehaviour bridge)
        {
            _transformsByNetworkId[networkId] = objectTransform;
            _bridgesByNetworkId[networkId] = bridge;
        }

        public void Unregister(uint networkId)
        {
            _transformsByNetworkId.Remove(networkId);
            _bridgesByNetworkId.Remove(networkId);
        }

        public void Clear()
        {
            _transformsByNetworkId.Clear();
            _bridgesByNetworkId.Clear();
        }

        public void CopyNetworkIdsTo(List<uint> networkIds)
        {
            networkIds.Clear();
            networkIds.AddRange(_transformsByNetworkId.Keys);
        }

        public bool TryGet(uint networkId, out Transform objectTransform)
        {
            return _transformsByNetworkId.TryGetValue(networkId, out objectTransform);
        }

        public bool TryGetBridge<TBridge>(uint networkId, out TBridge bridge) where TBridge : NetworkBehaviour
        {
            bool isRegistered = _bridgesByNetworkId.TryGetValue(networkId, out NetworkBehaviour registered);
            bridge = isRegistered ? registered as TBridge : null;

            return bridge != null;
        }
    }
}
