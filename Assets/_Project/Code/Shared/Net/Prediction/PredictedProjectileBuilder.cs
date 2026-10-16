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
    /// <remarks>
    /// Вылет и ключ считаются той же формулой, что у сервера, из той же команды: серверное сообщение
    /// находит показанный снаряд и не уводит его на другую траекторию. Одно действие строится один раз:
    /// переигрывание его второй раз не покажет.
    /// </remarks>
    internal sealed class PredictedProjectileBuilder
    {
        private readonly CombatEffectModules _modules;
        private uint _lastBuiltActionInstance;
        private bool _hasBuiltAny;

        public PredictedProjectileBuilder(CombatEffectModules modules)
        {
            _modules = modules ?? throw new ArgumentNullException(nameof(modules));
        }

        /// <param name="messages">Сюда кладутся снаряды этого тика; список очищается.</param>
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

            bool isAlreadyBuilt = _hasBuiltAny && _lastBuiltActionInstance == result.Action.ActionInstanceId;

            if (isAlreadyBuilt)
                return;

            CombatActionDefinition action = PlayerPlayingAction.Of(result.Action, content.Katana, content.Bow, abilities);

            if (action != null)
                AddFiringProjectiles(action, result, input, world, content, body, sourceNetworkId, messages);

            if (messages.Count == 0)
                return;

            _lastBuiltActionInstance = result.Action.ActionInstanceId;
            _hasBuiltAny = true;
        }

        /// <remarks>
        /// Номер снаряда в действии — его место среди снарядов срабатывающих инструкций в порядке их эффектов,
        /// как у сервера: по нему серверный ключ совпадает с предсказанным.
        /// </remarks>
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
            int ordinal = 0;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                bool firesNow = instruction != null
                    && ActionTriggerClock.FiresAt(instruction.Trigger, action, result.Action, input.ClaimedTick);

                if (firesNow == false)
                    continue;

                ProjectilePredictionContext context = new ProjectilePredictionContext(
                    world,
                    content.Aim,
                    action,
                    result.Action,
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
                        uint predictionKey = ProjectilePredictionKey.OfAction(result.Action.ActionInstanceId, ordinal);
                        messages.Add(MessageOf(sourceNetworkId, predictionKey, projectile, launch));
                    }

                    // Сервер нумерует и те выпуски, чью цель владелец предсказать не может.
                    ordinal++;
                }
            }
        }

        private static ProjectileVisualMessage MessageOf(
            uint sourceNetworkId,
            uint predictionKey,
            ProjectileDefinition projectile,
            ProjectileLaunch launch
        )
        {
            float lifetimeSeconds = projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            int straightTicks = ProjectileFall.StraightTicksOf(projectile, math.length(launch.Velocity));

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
