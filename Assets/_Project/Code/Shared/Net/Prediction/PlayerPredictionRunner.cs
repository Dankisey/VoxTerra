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

namespace _Project.Code.Shared.Net.Prediction
{
    internal sealed class PlayerPredictionRunner
    {
        private readonly PredictedProjectileBuilder _predictedProjectile = new PredictedProjectileBuilder(CombatEffectModules.Default);
        private readonly List<ProjectileVisualMessage> _predictedProjectiles = new List<ProjectileVisualMessage>();
        private readonly GameEntity _entity;
        private readonly IWorld _world;
        private readonly MovementSettings _settings;
        private readonly BridgeCombatContent _content;
        private readonly EntityAimTargetFilter _aimTargets;
        private readonly PlayerStartingStateWriter _startingState;

        private LastKnownInput _lastKnownInput;

        public PlayerPredictionRunner(
            GameEntity entity,
            GameContext game,
            IWorld world,
            MovementSettings settings,
            CombatCatalog catalog
        )
        {
            _entity = entity;
            _world = world;
            _settings = settings;
            _content = new BridgeCombatContent(catalog);
            _aimTargets = new EntityAimTargetFilter(game, entity);
            _startingState = new PlayerStartingStateWriter(catalog.Definitions);
        }

        public bool CanStep => IsEntityLive && _entity.isPredictedMovement && HasBody;

        public PlayerSimulationState State => PlayerEntityStateCopier.Read(_entity);

        private bool IsEntityLive => _entity != null && _entity.isEnabled;

        private bool HasBody => _entity.hasCapsuleShape
            && _entity.capsuleShape.Height > 0f
            && _entity.hasStepUp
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

        public PlayerSimulationState Step(InputCommand input)
        {
            _entity.ReplaceInput(input);

            PlayerSimulationState current = PlayerEntityStateCopier.Read(_entity);
            PlayerCombatContent combatContent = _content.CreatePlayerContent(_entity, _aimTargets);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                current,
                input,
                MovementBodyReader.Read(_entity),
                _world,
                _settings,
                combatContent
            );

            PlayerEntityStateCopier.Write(_entity, result);

            return result;
        }

        public void Restore(PlayerSimulationState state)
        {
            PlayerEntityStateCopier.Write(_entity, state);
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
                MovementBodyReader.Read(_entity),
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
