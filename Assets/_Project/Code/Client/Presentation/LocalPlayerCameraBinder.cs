using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Client.Presentation
{
    public sealed class LocalPlayerCameraBinder : ITickable
    {
        private readonly NetworkManager _network;
        private readonly FollowCamera _camera;
        private readonly CombatCameraInputState _combatCamera;
        private readonly CharacterViewRegistry _characters;
        private readonly PlayerPresentationReader _localPlayer;

        private CharacterView _boundView;

        public LocalPlayerCameraBinder(
            NetworkManager network,
            FollowCamera camera,
            CombatCameraInputState combatCamera,
            CharacterViewRegistry characters,
            Contexts contexts
        )
        {
            _network = network;
            _camera = camera;
            _combatCamera = combatCamera;
            _characters = characters;
            _localPlayer = new PlayerPresentationReader(new LocalPlayerEntity(contexts.game), null);
        }

        public void Tick()
        {
            if (_localPlayer.HasEntity == false)
                return;

            UpdateCombatMode();
            BindCameraToOwnRigIfChanged();
        }

        private void UpdateCombatMode()
        {
            uint tick = _network.TimeManager.Tick;
            float tickPercent = (float)_network.TimeManager.GetTickPercentAsDouble();
            bool isOnWall = PlayerClimbing.IsOnWall(_localPlayer.Climb);
            bool isGliding = _localPlayer.Glide.IsOpen;
            bool isCombatMode = _localPlayer.CombatModeUntilTick > tick && isOnWall == false && isGliding == false;
            bool isAiming = isCombatMode && BowDrawRule.IsDrawn(_localPlayer.ActionState);

            _combatCamera.SetMode(isCombatMode, isAiming, tick, tickPercent);
        }

        private void BindCameraToOwnRigIfChanged()
        {
            bool isStillBound = _boundView != null && _boundView.ExistsInScene;

            if (isStillBound)
                return;

            foreach (CharacterView view in _characters.Views)
            {
                if (view.IsOwner == false || view.Rig == null)
                    continue;

                _boundView = view;
                _camera.SetTarget(view.Rig.transform);

                return;
            }
        }
    }
}
