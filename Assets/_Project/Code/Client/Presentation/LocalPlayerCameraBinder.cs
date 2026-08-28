using _Project.Code.Client.Net;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation.Characters;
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
        private readonly CombatCameraInputState _combatCamera;

        private PlayerNetworkBridge _bridge;
        private CharacterRigView _rig;

        public LocalPlayerCameraBinder(
            NetworkManager network,
            FollowCamera camera,
            CombatCameraInputState combatCamera)
        {
            _network = network;
            _camera = camera;
            _combatCamera = combatCamera;
        }

        public void Tick()
        {
            uint tick = _network.TimeManager.LocalTick;

            if (_bridge == null && OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return;

            _combatCamera.SetMode(
                _bridge.CombatModeUntilTick > tick,
                tick,
                (float)_network.TimeManager.GetTickPercentAsDouble());

            if (_rig != null)
                return;

            _rig = _bridge.GetComponentInChildren<CharacterRigView>();

            if (_rig != null)
                _camera.SetTarget(_rig.transform);
        }
    }
}
