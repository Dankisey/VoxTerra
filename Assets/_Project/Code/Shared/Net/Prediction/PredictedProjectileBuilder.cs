using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Prediction
{
    internal sealed class PredictedProjectileBuilder
    {
        private readonly CombatEffectModules _modules;
        private uint _lastBuiltActionInstance;
        private bool _hasBuiltAny;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly PlayerPlayingAction _playerPlayingAction;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly ProjectileFall _projectileFall;

        public PredictedProjectileBuilder(CombatEffectModules modules,
            ActionTriggerClock actionTriggerClockDependency,
            PlayerPlayingAction playerPlayingActionDependency,
            ProjectilePredictionKey projectilePredictionKeyDependency,
            ProjectileFall projectileFall
        )
        {
            _projectileFall = projectileFall;
            _actionTriggerClock = actionTriggerClockDependency;
            _playerPlayingAction = playerPlayingActionDependency;
            _projectilePredictionKey = projectilePredictionKeyDependency;
            _modules = modules ?? throw new ArgumentNullException(nameof(modules));
        }

        public void Build(
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            AbilitySlots abilities,
            uint sourceNetworkId,
            List<ProjectileVisualMessage> messages
        )
        {
            messages.Clear();

            bool isAlreadyBuilt = _hasBuiltAny && _lastBuiltActionInstance == result.Combat.Action.ActionInstanceId;

            if (isAlreadyBuilt)
                return;

            CombatActionDefinition action = _playerPlayingAction.Of(result.Combat.Action, content.Katana, content.Bow, abilities);

            if (action != null)
                AddFiringProjectiles(action, result, input, world, content, body, sourceNetworkId, messages);

            if (messages.Count == 0)
                return;

            _lastBuiltActionInstance = result.Combat.Action.ActionInstanceId;
            _hasBuiltAny = true;
        }

        private void AddFiringProjectiles(
            CombatActionDefinition action,
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId,
            List<ProjectileVisualMessage> messages
        )
        {
            int serverProjectileIndex = 0;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                bool firesNow = instruction != null
                    && _actionTriggerClock.FiresAt(instruction.Trigger, action, result.Combat.Action, input.ClaimedTick);

                if (firesNow == false)
                    continue;

                ProjectilePredictionContext context = new ProjectilePredictionContext(
                    world,
                    content.Aim,
                    action,
                    result.Combat.Action,
                    instruction.Targeting,
                    result.Movement.Position,
                    body.Height,
                    input
                );

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect == null)
                        continue;

                    bool hasModule = _modules.TryGet(effect.GetType(), out CombatEffectModule module);
                    ProjectileDefinition projectile = null;
                    bool isLaunch = hasModule && module.TryGetProjectile(effect, out projectile);

                    if (isLaunch == false)
                        continue;

                    if (module.TryPredictLaunch(effect, context, out ProjectileLaunch launch))
                    {
                        uint predictionKey = _projectilePredictionKey.OfAction(result.Combat.Action.ActionInstanceId, serverProjectileIndex);
                        messages.Add(MessageOf(sourceNetworkId, predictionKey, projectile, launch));
                    }

                    serverProjectileIndex++;
                }
            }
        }

        private ProjectileVisualMessage MessageOf(
            uint sourceNetworkId,
            uint predictionKey,
            ProjectileDefinition projectile,
            ProjectileLaunch launch
        )
        {
            float lifetimeSeconds = projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            int straightTicks = _projectileFall.StraightTicksOf(projectile, math.length(launch.Velocity));

            return new ProjectileVisualMessage(
                sourceNetworkId,
                predictionKey,
                projectile.Id,
                launch.Position,
                launch.Velocity,
                projectile.Gravity,
                lifetimeSeconds,
                straightTicks: straightTicks
            );
        }
    }
}
