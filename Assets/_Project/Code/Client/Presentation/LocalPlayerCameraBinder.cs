using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using FishNet.Managing;
using Zenject;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Prediction;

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
        private readonly BowDrawRule _bowDrawRule;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatModeRules _combatModeRules;
        private readonly PlayerClimbing _playerClimbing;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;

        public LocalPlayerCameraBinder(
            NetworkManager network,
            FollowCamera camera,
            CombatCameraInputState combatCamera,
            CharacterViewRegistry characters,
            Contexts contexts,
            BowDrawRule bowDrawRuleDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            CombatModeRules combatModeRulesDependency,
            PlayerClimbing playerClimbingDependency,
            PlayerEntityStateCopier playerEntityStateCopierDependency
        )
        {
            _bowDrawRule = bowDrawRuleDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _combatModeRules = combatModeRulesDependency;
            _playerClimbing = playerClimbingDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _network = network;
            _camera = camera;
            _combatCamera = combatCamera;
            _characters = characters;
            _localPlayer = new PlayerPresentationReader(new LocalPlayerEntity(contexts.game), null,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                combatActionStateMachineDependency: _combatActionStateMachine,
                combatModeRulesDependency: _combatModeRules,
                playerEntityStateCopierDependency: _playerEntityStateCopier
            );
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
            bool isOnWall = _playerClimbing.IsOnWall(_localPlayer.Climb);
            bool isGliding = _localPlayer.Glide.IsOpen;
            bool isCombatMode = _localPlayer.CombatModeUntilTick > tick && isOnWall == false && isGliding == false;
            bool isAiming = isCombatMode && _bowDrawRule.IsDrawn(_localPlayer.ActionState);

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
