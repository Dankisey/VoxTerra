using _Project.Code.Client.Net;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Наводит камеру на объект игрока, как только тот приезжает от сервера.
    /// </summary>
    /// <remarks>
    /// Отдельный класс, а не поле камеры: камера не должна знать про сеть, её дело —
    /// следовать за целью. А цель на клиенте появляется не сразу и может смениться,
    /// когда объект пересоздадут.
    /// </remarks>
    public sealed class LocalPlayerCameraBinder : ITickable
    {
        private readonly NetworkManager _network;
        private readonly FollowCamera _camera;

        private PlayerNetworkBridge _bridge;

        public LocalPlayerCameraBinder(NetworkManager network, FollowCamera camera)
        {
            _network = network;
            _camera = camera;
        }

        public void Tick()
        {
            if (_bridge != null)
                return;

            if (OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return;

            _camera.SetTarget(_bridge.transform);
        }
    }
}
