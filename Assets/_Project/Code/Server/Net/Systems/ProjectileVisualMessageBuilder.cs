using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Messages;
using Unity.Mathematics;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Снимает готовую серверную позу снаряда для обычной рассылки и досылки новичку.</summary>
    /// <remarks>Чистое преобразование компонентов в сообщения; своей симуляции или памяти нет.</remarks>
    public static class ProjectileVisualMessageBuilder
    {
        public static ProjectileVisualMessage Build(GameEntity projectile, CombatCatalog catalog, uint tick)
        {
            ProjectileComponent state = projectile.projectile;
            ProjectileDefinition definition = catalog.Definitions.ProjectileById(state.DefinitionId);
            uint endsAtTick = projectile.hasProjectileResting
                ? projectile.projectileResting.UntilTick
                : state.LifetimeEndsAtTick;
            float gravity = definition?.Gravity ?? 0f;
            float lifetimeSeconds = endsAtTick > tick ? (endsAtTick - tick) * SimulationTime.TICK_DELTA : 0f;
            int straightTicks = StraightTicksAfter(definition, projectile, tick);

            return new ProjectileVisualMessage(
                state.SourceNetworkId,
                state.PredictionKey,
                state.DefinitionId,
                projectile.position.Value,
                projectile.velocity.Value,
                gravity,
                lifetimeSeconds,
                projectile.isProjectileReflected,
                straightTicks
            );
        }

        /// <remarks>Снимок сделан после полёта этого тика: следующий шаг дуги клиента — уже тик <c>tick + 1</c>.</remarks>
        private static int StraightTicksAfter(ProjectileDefinition definition, GameEntity projectile, uint tick)
        {
            if (definition == null)
                return 0;

            uint nextTick = tick + 1u;
            uint fallStartTick = ProjectileFall.StartTickOf(definition, projectile);

            return fallStartTick > nextTick ? (int)(fallStartTick - nextTick) : 0;
        }

        public static bool TryBuildRest(GameContext game, GameEntity projectile, uint tick, out ProjectileRestMessage message)
        {
            message = default;

            if (projectile.hasProjectileResting == false)
                return false;

            ProjectileRestingComponent rest = projectile.projectileResting;

            if (rest.UntilTick <= tick)
                return false;

            float3 contact = rest.LocalPosition;
            float3 direction = rest.LocalDirection;

            if (rest.SurfaceNetworkId != 0u)
            {
                GameEntity surface = game.GetEntityWithNetworkId(rest.SurfaceNetworkId);
                bool hasPose = surface != null && surface.isEnabled && surface.hasPosition && surface.hasRotation;

                if (hasPose == false)
                    return false;

                quaternion rotation = surface.rotation.Value;
                contact = surface.position.Value + math.mul(rotation, rest.LocalPosition);
                direction = math.mul(rotation, rest.LocalDirection);
            }

            ProjectileComponent state = projectile.projectile;
            message = new ProjectileRestMessage(
                state.SourceNetworkId,
                state.PredictionKey,
                state.DefinitionId,
                contact,
                direction,
                rest.UntilTick,
                rest.SurfaceNetworkId,
                rest.LocalPosition,
                rest.LocalDirection
            );

            return true;
        }

        public static int CompareKeys(GameEntity left, GameEntity right)
        {
            ProjectileComponent leftState = left.projectile;
            ProjectileComponent rightState = right.projectile;
            int bySource = leftState.SourceNetworkId.CompareTo(rightState.SourceNetworkId);

            return bySource != 0 ? bySource : leftState.PredictionKey.CompareTo(rightState.PredictionKey);
        }
    }
}
