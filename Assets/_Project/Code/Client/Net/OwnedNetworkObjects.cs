using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Client.Net
{
    /// <summary>
    /// Поиск сетевого объекта, которым владеет этот клиент.
    /// </summary>
    /// <remarks>
    /// Нужен потому, что объект игрока создаёт сервер, и на клиенте он появляется не в момент
    /// подключения, а когда доедет спавн. Ждать его приходится и вводу, и камере, поэтому
    /// поиск вынесен в одно место. Состояния здесь нет: это чистая функция над списком
    /// объектов соединения, который ведёт FishNet.
    /// </remarks>
    public static class OwnedNetworkObjects
    {
        public static bool TryFind<TComponent>(NetworkManager network, out TComponent component)
            where TComponent : Component
        {
            component = null;

            if (network == null || network.ClientManager.Started == false)
                return false;

            NetworkConnection connection = network.ClientManager.Connection;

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
