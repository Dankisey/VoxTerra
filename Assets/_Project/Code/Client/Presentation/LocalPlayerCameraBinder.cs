using _Project.Code.Client.Net;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Наводит камеру на своего игрока, как только тот приезжает от сервера, и сообщает ей боевой режим.
    /// </summary>
    public sealed class LocalPlayerCameraBinder : ITickable
    {
        private readonly NetworkManager _network;
        private readonly FollowCamera _camera;
        private readonly CombatCameraInputState _combatCamera;

        private PlayerNetworkBridge _bridge;
        private CreatureRigView _rig;

        public LocalPlayerCameraBinder(NetworkManager network, FollowCamera camera, CombatCameraInputState combatCamera)
        {
            _network = network;
            _camera = camera;
            _combatCamera = combatCamera;
        }

        public void Tick()
        {
            bool hasBridge = _bridge != null || OwnedNetworkObjects.TryFind(_network, out _bridge);

            if (hasBridge == false)
                return;

            UpdateCombatMode();

            if (_rig == null)
                TryBindCamera();
        }

        /// <remarks>
        /// На стене камера всегда свободная: боевая у плеча мешает видеть стену над собой.
        /// На планере тоже: боя в полёте нет, а свободная камера даёт оглядеться, не меняя курса.
        /// </remarks>
        private void UpdateCombatMode()
        {
            uint tick = _network.TimeManager.Tick;
            float tickPercent = (float)_network.TimeManager.GetTickPercentAsDouble();
            bool isOnWall = PlayerClimbing.IsOnWall(_bridge.Climb);
            bool isGliding = _bridge.Glide.IsOpen;
            bool isCombatMode = _bridge.CombatModeUntilTick > tick && isOnWall == false && isGliding == false;

            _combatCamera.SetMode(isCombatMode, tick, tickPercent);
        }

        private void TryBindCamera()
        {
            _rig = _bridge.GetComponentInChildren<CreatureRigView>();

            if (_rig != null)
                _camera.SetTarget(_rig.transform);
        }
    }
}
