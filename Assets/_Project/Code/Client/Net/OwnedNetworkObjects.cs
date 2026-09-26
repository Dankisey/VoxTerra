using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Client.Net
{
    /// <remarks>
    /// Свой объект появляется на клиенте не при подключении, а когда доедет спавн,
    /// поэтому ввод и камера ищут его, пока не найдут.
    /// </remarks>
    public static class OwnedNetworkObjects
    {
        public static bool TryFind<TComponent>(NetworkManager network, out TComponent component)
            where TComponent : Component
        {
            component = null;
            bool isClientStarted = network != null && network.ClientManager.Started;
            NetworkConnection connection = isClientStarted ? network.ClientManager.Connection : null;

            if (connection == null)
                return false;

            foreach (NetworkObject networkObject in connection.Objects)
            {
                if (networkObject != null && networkObject.TryGetComponent(out component))
                    return true;
            }

            component = null;

            return false;
        }
    }
}
