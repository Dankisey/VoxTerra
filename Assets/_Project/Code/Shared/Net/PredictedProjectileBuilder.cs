using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Net
{
    /// <summary>Собирает владельцу снаряды, которые он видит до ответа сервера: стрелу, нож, дротик.</summary>
    /// <remarks>
    /// Вылет считает тот же <see cref="ProjectileLaunch"/>, что и у сервера, из той же команды,
    /// а ключ — тот же <see cref="ProjectilePredictionKey"/>, поэтому серверное сообщение находит
    /// показанный снаряд и не уводит его на другую траекторию. Одно действие строится один раз:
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

            if (IsBowRelease(result, content))
                messages.Add(ArrowOf(result, input, world, content, body, sourceNetworkId));
            else if (TryGetCombatAction(result, content, abilities, out CombatActionDefinition action))
                AddFiringProjectiles(action, result, input, world, content, body, sourceNetworkId, messages);

            if (messages.Count == 0)
                return;

            _lastBuiltActionInstance = result.Action.ActionInstanceId;
            _hasBuiltAny = true;
        }

        private static bool IsBowRelease(PlayerSimulationState result, BridgeCombatContent content)
        {
            bool isRelease = result.Action.ActionId == (ushort)CombatActionId.Bow
                && result.Action.PhaseIndex == (byte)CombatActionPhase.Release;
            bool hasBowContent = content.Projectile != null && content.Bow != null;

            return isRelease && hasBowContent;
        }

        /// <summary>Боевое действие, которое сейчас играет владелец: удар связки или способность из слота.</summary>
        /// <remarks>Шаг владельца видит своё оружие и свои слоты, а не каталог, — по ним и ищется.</remarks>
        private static bool TryGetCombatAction(
            PlayerSimulationState result,
            BridgeCombatContent content,
            AbilitySlots abilities,
            out CombatActionDefinition action
        )
        {
            switch ((CombatActionId)result.Action.ActionId)
            {
                case CombatActionId.Ability:
                    action = abilities.At(result.Action.ComboIndex);
                    break;

                case CombatActionId.Katana:
                    action = content.Katana == null ? null : content.Katana.StrikeActionAt(result.Action.ComboIndex);
                    break;

                default:
                    action = null;
                    break;
            }

            return action != null;
        }

        private static ProjectileVisualMessage ArrowOf(
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId
        )
        {
            ProjectileLaunch launch = ProjectileLaunch.OfArrow(
                world,
                content.Aim,
                content.Bow,
                content.Projectile,
                result.Movement.Position,
                body.Height,
                result.Action.ClaimedTick,
                input
            );
            uint predictionKey = ProjectilePredictionKey.OfBowArrow(result.Action.ActionInstanceId);

            return MessageOf(sourceNetworkId, predictionKey, content.Projectile, launch);
        }

        /// <remarks>
        /// Снаряды тех инструкций, что срабатывают в тик этой команды — тот же момент, в который
        /// сервер их выпускает (<see cref="ActionTriggerClock"/>). Номер снаряда в действии — его место
        /// среди снарядов этих инструкций в порядке их эффектов, как у сервера.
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
                    && ActionTriggerClock.FiresAt(instruction.Trigger, action, result.Action.ActionStartedAtTick, input.ClaimedTick);

                if (firesNow == false)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (ActionProjectiles.IsProjectileLaunch(effect) == false)
                        continue;

                    ProjectileDefinition projectile = ((SpawnProjectileCombatEffectData)effect).Projectile;
                    ProjectileShot shot = new ProjectileShot(instruction.Targeting, projectile, ordinal);
                    TryAddActionProjectile(shot, result, input, world, content, body, sourceNetworkId, messages);
                    ordinal++;
                }
            }
        }

        private static void TryAddActionProjectile(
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

            return new ProjectileVisualMessage(
                sourceNetworkId,
                predictionKey,
                projectile.Id,
                launch.Position,
                launch.Velocity,
                projectile.Gravity,
                lifetimeSeconds
            );
        }

        /// <summary>Один снаряд инструкции: откуда её прицел, что летит и каким по счёту.</summary>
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
