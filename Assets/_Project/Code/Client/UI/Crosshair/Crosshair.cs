using System;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation.Characters;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Client.UI.Crosshair
{
    public sealed class Crosshair : IInitializable, IDisposable, ITickable
    {
        private const string OBJECT_NAME = "Crosshair";

        private readonly NetworkManager _network;
        private readonly PlayerPresentationReader _localPlayer;

        private CrosshairView _view;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatModeRules _combatModeRules;
        private readonly CrosshairViewFactory _crosshairViewFactory;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
        private readonly CursorLock _cursor;

        public Crosshair(NetworkManager network, Contexts contexts, CursorLock cursor,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            CombatModeRules combatModeRulesDependency,
            CrosshairViewFactory crosshairViewFactoryDependency,
            PlayerEntityStateCopier playerEntityStateCopierDependency
        )
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _combatModeRules = combatModeRulesDependency;
            _crosshairViewFactory = crosshairViewFactoryDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _network = network;
            _cursor = cursor;
            _localPlayer = new PlayerPresentationReader(new LocalPlayerEntity(contexts.game), null,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                combatActionStateMachineDependency: _combatActionStateMachine,
                combatModeRulesDependency: _combatModeRules,
                playerEntityStateCopierDependency: _playerEntityStateCopier
            );
        }

        public void Initialize()
        {
            _view = _crosshairViewFactory.Create(OBJECT_NAME);
        }

        public void Dispose()
        {
            if (_view == null)
                return;

            Object.Destroy(_view.gameObject);
            _view = null;
        }

        public void Tick()
        {
            if (_view != null)
                _view.IsVisible = _cursor.IsCaptured && IsOwnerReadyToAim();
        }

        private bool IsOwnerReadyToAim()
        {
            bool hasClock = _network != null && _network.TimeManager != null;
            bool isInCombatMode = hasClock && _localPlayer.IsInCombatMode(_network.TimeManager.Tick);

            return isInCombatMode && _localPlayer.CanPerformCombatActions;
        }
    }
}
