using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Перемещает снаряд на один симуляционный тик без PhysX.</summary>
    public static class ProjectileMotion
    {
        private const float MIN_SUBSTEP = 0.0001f;

        /// <summary>Возвращает точку первого воксельного столкновения или переносит снаряд целиком.</summary>
        public static bool MoveThroughVoxels(
            IWorld world,
            ProjectileDefinition definition,
            ref float3 position,
            ref float3 velocity,
            out float3 impactPosition)
        {
            int substeps = PrepareSubsteps(definition, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                if (VoxelRaycast.TryFirstSolid(world, position, substep, substepDistance, out float wallDistance))
                {
                    position += math.normalizesafe(substep) * wallDistance;
                    impactPosition = position;

                    return true;
                }

                position += substep;
            }

            impactPosition = position;

            return false;
        }

        /// <summary>Применяет гравитацию и разбивает смещение на отрезки не длиннее лимита.</summary>
        /// <remarks>
        /// Этим же разбиением пользуются проверки живых и исторических hitbox в системах,
        /// иначе стена была бы защищена от tunnelling, а маленькая цель — нет.
        /// </remarks>
        public static int PrepareSubsteps(
            ProjectileDefinition definition,
            ref float3 velocity,
            out float3 substep,
            out float substepDistance)
        {
            velocity.y += definition.Gravity * SimulationTime.TICK_DELTA;
            float3 displacement = velocity * SimulationTime.TICK_DELTA;
            float distance = math.length(displacement);
            float maximumSubstep = math.max(MIN_SUBSTEP, definition.MaxSubstep);
            int substeps = math.max(1, (int)math.ceil(distance / maximumSubstep));
            substep = displacement / substeps;
            substepDistance = math.length(substep);

            return substeps;
        }
    }
}
