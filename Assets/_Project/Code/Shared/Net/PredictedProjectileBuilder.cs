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
            else if (TryGetStartedAbility(result, input, abilities, out AbilityDefinition ability))
                AddAbilityProjectiles(ability, result, input, world, content, body, sourceNetworkId, messages);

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

        /// <remarks>Тот же тик, в который сервер заводит запрос способности: начало её активной фазы.</remarks>
        private static bool TryGetStartedAbility(
            PlayerSimulationState result,
            InputCommand input,
            AbilitySlots abilities,
            out AbilityDefinition ability
        )
        {
            ability = null;

            if (result.Action.ActionId != (ushort)CombatActionId.Ability)
                return false;

            ability = abilities.At(result.Action.ComboIndex);

            if (ability == null)
                return false;

            return AbilityRules.ActiveStartTickOf(result.Action.ActionStartedAtTick, ability) == input.ClaimedTick;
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

        /// <remarks>Номер снаряда в действии — его место среди снарядов в эффектах способности, как у сервера.</remarks>
        private static void AddAbilityProjectiles(
            AbilityDefinition ability,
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

            foreach (CombatEffectData effect in ability.Effects)
            {
                if (AbilityProjectiles.IsProjectileLaunch(effect) == false)
                    continue;

                ProjectileDefinition projectile = ((SpawnProjectileCombatEffectData)effect).Projectile;
                TryAddAbilityProjectile(ability, projectile, ordinal, result, input, world, content, body, sourceNetworkId, messages);
                ordinal++;
            }
        }

        private static void TryAddAbilityProjectile(
            AbilityDefinition ability,
            ProjectileDefinition projectile,
            int ordinal,
            PlayerSimulationState result,
            InputCommand input,
            IWorld world,
            BridgeCombatContent content,
            MovementBody body,
            uint sourceNetworkId,
            List<ProjectileVisualMessage> messages
        )
        {
            bool isLaunched = ProjectileLaunch.TryOfAbility(
                world,
                content.Aim,
                ability,
                projectile,
                result.Movement.Position,
                body.Height,
                result.Action.LockedYaw,
                input,
                out ProjectileLaunch launch
            );

            if (isLaunched == false)
                return;

            uint predictionKey = ProjectilePredictionKey.OfAction(result.Action.ActionInstanceId, ordinal);
            messages.Add(MessageOf(sourceNetworkId, predictionKey, projectile, launch));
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
    }
}
