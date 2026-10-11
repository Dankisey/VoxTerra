using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <remarks>
    /// Вылет и ключ считаются той же формулой, что у сервера, из той же команды: серверное сообщение
    /// находит показанный снаряд и не уводит его на другую траекторию. Одно действие строится один раз:
    /// переигрывание его второй раз не покажет.
    /// </remarks>
    internal sealed class PredictedProjectileBuilder
    {
        private uint _lastBuiltActionInstance;
        private bool _hasBuiltAny;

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
        private static void AddFiringProjectiles(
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

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (ActionProjectiles.IsProjectileLaunch(effect) == false)
                        continue;

                    if (effect is ChargedShotCombatEffectData chargedShot)
                    {
                        messages.Add(ChargedShotOf(chargedShot, ordinal, action, result, input, world, content, body, sourceNetworkId));
                    }
                    else
                    {
                        ProjectileDefinition projectile = ((SpawnProjectileCombatEffectData)effect).Projectile;
                        ProjectileShot shot = new ProjectileShot(instruction.Targeting, projectile, ordinal);
                        AddActionProjectileIfAimed(shot, result, input, world, content, body, sourceNetworkId, messages);
                    }

                    ordinal++;
                }
            }
        }

        private static ProjectileVisualMessage ChargedShotOf(
            ChargedShotCombatEffectData shot,
            int ordinal,
            CombatActionDefinition action,
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId
        )
        {
            float charge = ChargedShots.ChargeAtRelease(action, result.Action);
            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(
                world,
                content.Aim,
                shot,
                charge,
                result.Movement.Position,
                body.Height,
                input
            );
            uint predictionKey = ProjectilePredictionKey.OfAction(result.Action.ActionInstanceId, ordinal);

            return MessageOf(sourceNetworkId, predictionKey, shot.Projectile, launch);
        }

        private static void AddActionProjectileIfAimed(
            ProjectileShot shot,
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId,
            List<ProjectileVisualMessage> messages
        )
        {
            bool isLaunched = ProjectileLaunch.TryOfAction(
                world,
                content.Aim,
                shot.Targeting,
                shot.Projectile,
                result.Movement.Position,
                body.Height,
                result.Action.LockedYaw,
                input,
                out ProjectileLaunch launch
            );

            if (isLaunched == false)
                return;

            uint predictionKey = ProjectilePredictionKey.OfAction(result.Action.ActionInstanceId, shot.Ordinal);
            messages.Add(MessageOf(sourceNetworkId, predictionKey, shot.Projectile, launch));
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

        private readonly struct ProjectileShot
        {
            public readonly CombatTargetingData Targeting;
            public readonly ProjectileDefinition Projectile;
            public readonly int Ordinal;

            public ProjectileShot(CombatTargetingData targeting, ProjectileDefinition projectile, int ordinal)
            {
                Targeting = targeting;
                Projectile = projectile;
                Ordinal = ordinal;
            }
        }
    }
}
