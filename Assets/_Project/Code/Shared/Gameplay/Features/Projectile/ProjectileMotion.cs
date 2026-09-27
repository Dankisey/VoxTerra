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

        /// <summary>Переносит снаряд на тик целиком или останавливает у первого твёрдого блока.</summary>
        /// <returns><c>true</c>, если снаряд упёрся в блок; точка упора — в <paramref name="impactPosition"/>.</returns>
        public static bool MoveThroughVoxels(
            IWorld world,
            ProjectileDefinition definition,
            ref float3 position,
            ref float3 velocity,
            out float3 impactPosition
        )
        {
            int substeps = PrepareSubsteps(definition, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                bool hasMovedFreely = TryMoveFreely(world, ref position, substep, substepDistance);

                if (hasMovedFreely == false)
                {
                    impactPosition = position;

                    return true;
                }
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
            out float substepDistance
        )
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

        /// <summary>Сдвигает снаряд на один подшаг, если на пути нет твёрдого блока.</summary>
        /// <returns><c>false</c>, если блок встал на пути: тогда снаряд остановлен вплотную к нему.</returns>
        public static bool TryMoveFreely(IWorld world, ref float3 position, float3 substep, float substepDistance)
        {
            bool hasHitWall = VoxelRaycast.TryFirstSolid(world, position, substep, substepDistance, out float wallDistance);

            if (hasHitWall)
            {
                position += math.normalizesafe(substep) * wallDistance;

                return false;
            }

            position += substep;

            return true;
        }
    }
}
