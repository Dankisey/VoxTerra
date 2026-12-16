using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Net.Prediction
{
    internal sealed class PlayerPredictionRunner
    {
        private readonly PredictedProjectileBuilder _predictedProjectile;
        private readonly List<ProjectileVisualMessage> _predictedProjectiles = new List<ProjectileVisualMessage>();
        private readonly GameEntity _entity;
        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly BridgeCombatContent _content;
        private readonly EntityAimTargetFilter _aimTargets;
        private readonly PlayerStartingStateWriter _startingState;

        private readonly RemoteStepInputPicker _remoteStepInputPicker;
        private LastKnownInput _lastKnownInput;
        private readonly AbilityRules _abilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly MobFactionRules _mobFactionRules;
        private readonly MovementBodyReader _movementBodyReader;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
        private readonly PlayerInteraction _playerInteraction;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly TeamRelation _teamRelation;
        private readonly MovementStep _movementStep;

        public PlayerPredictionRunner(
            GameEntity entity,
            GameContext game,
            IWorld world,
            MovementSettings settings,
            CombatCatalog catalog,
            AbilityRules abilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            LivingEntityFinder livingEntityFinderDependency,
            MobFactionRules mobFactionRulesDependency,
            MovementBodyReader movementBodyReaderDependency,
            PlayerEntityStateCopier playerEntityStateCopierDependency,
            PlayerInteraction playerInteractionDependency,
            PlayerSimulationStep playerSimulationStepDependency,
            TeamRelation teamRelationDependency,
            PredictedProjectileBuilder predictedProjectile,
            RemoteStepInputPicker remoteStepInputPicker,
            MovementStep movementStep
        )
        {
            _remoteStepInputPicker = remoteStepInputPicker;
            _movementStep = movementStep;
            _abilityRules = abilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _mobFactionRules = mobFactionRulesDependency;
            _movementBodyReader = movementBodyReaderDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _playerInteraction = playerInteractionDependency;
            _playerSimulationStep = playerSimulationStepDependency;
            _teamRelation = teamRelationDependency;
            _predictedProjectile = predictedProjectile;
            _entity = entity;
            _world = world;
            _settings = settings;
            _content = new BridgeCombatContent(catalog);
            _aimTargets = new EntityAimTargetFilter(game, entity,
                livingEntityFinderDependency: _livingEntityFinder,
                mobFactionRulesDependency: _mobFactionRules,
                playerInteractionDependency: _playerInteraction,
                teamRelationDependency: _teamRelation
            );
            _startingState = new PlayerStartingStateWriter(catalog.Definitions,
                abilityRulesDependency: _abilityRules,
                combatActionStateMachineDependency: _combatActionStateMachine,
                movementStep: _movementStep
            );
        }

        public bool CanStep => IsEntityLive && _entity.isPredictedMovement && HasBody;

        public PlayerSimulationState State => _playerEntityStateCopier.Read(_entity);

        public bool HasRemoteLook => _remoteStepInputPicker.HasRealCommand;

        private bool IsEntityLive => _entity != null && _entity.isEnabled;

        private bool HasBody => _entity.hasCapsuleShape
            && _entity.capsuleShape.Height > 0f
            && _entity.hasStepHeight
            && _entity.hasJumpSpeed;

        private bool IsOwnMirrorReady => IsEntityLive
            && _entity.isPredictedMovement == false
            && HasBody
            && _entity.hasCombatStats
            && _entity.hasAbilityLoadout;

        public InputCommand WithKnownLook(InputCommand input, bool isNewCommand)
        {
            if (isNewCommand)
            {
                _lastKnownInput.Remember(input);

                return input;
            }

            return _lastKnownInput.Filled(input);
        }

        public void ReceiveRemoteCommand(InputCommand input, bool isRealCommand)
        {
            _remoteStepInputPicker.Receive(input, isRealCommand);
        }

        public InputCommand TakeRemoteStepInput(uint serverTick)
        {
            return _remoteStepInputPicker.TakeStepInput(serverTick);
        }

        public PlayerSimulationState Step(InputCommand input)
        {
            _entity.ReplaceInput(input);

            PlayerSimulationState current = _playerEntityStateCopier.Read(_entity);
            PlayerCombatContent combatContent = _content.CreatePlayerContent(_entity, _aimTargets);

            PlayerSimulationState result = _playerSimulationStep.Execute(
                current,
                input, _movementBodyReader.Read(_entity),
                _world,
                _settings,
                combatContent
            );
            _playerEntityStateCopier.Write(_entity, result);

            return result;
        }

        public void Restore(PlayerSimulationState state)
        {
            _playerEntityStateCopier.Write(_entity, state);
        }

        public void WriteLookForViewers(InputCommand input)
        {
            _entity.ReplaceLook(new float2(input.Yaw, input.Pitch));
        }

        public IReadOnlyList<ProjectileVisualMessage> PredictProjectiles(PlayerSimulationState result, InputCommand input)
        {
            _predictedProjectile.Build(
                result,
                input,
                _world,
                _content,
                _movementBodyReader.Read(_entity),
                _content.AbilitiesOf(_entity),
                _entity.hasNetworkId ? _entity.networkId.Value : 0u,
                _predictedProjectiles
            );

            return _predictedProjectiles;
        }

        public void CompleteOwnMirrorIfReady(float3 position, quaternion rotation)
        {
            if (IsOwnMirrorReady == false)
                return;

            _startingState.Write(_entity, position, rotation);
            _entity.isLocalPlayer = true;
        }

        // Presentation finds the local character through this flag; on a host the server entity is the local one.
        public void MarkLocalPlayer()
        {
            if (IsEntityLive)
                _entity.isLocalPlayer = true;
        }
    }
}
