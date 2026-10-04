using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Перемещает снаряд на один симуляционный тик без PhysX.</summary>
    /// <remarks>
    /// Вода снаряд гасит: влетев в неё, он теряет долю скорости, в ней падает круче, а попадание из неё
    /// слабее. Доли — у определения снаряда; гарпун их не имеет. Те же правила у живого полёта и догона.
    /// </remarks>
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
            bool isInWater = IsInWater(world, position);
            int substeps = PrepareSubsteps(definition, isInWater, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                bool hasMovedFreely = TryMoveFreely(world, ref position, substep, substepDistance);

                if (hasMovedFreely == false)
                {
                    impactPosition = position;

                    return true;
                }

                SlowDownOnEnteringWater(world, definition, position, ref isInWater, ref velocity, ref substep, ref substepDistance);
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
            bool isInWater,
            ref float3 velocity,
            out float3 substep,
            out float substepDistance
        )
        {
            float gravity = isInWater ? definition.Gravity * definition.WaterGravityScale : definition.Gravity;
            velocity.y += gravity * SimulationTime.TICK_DELTA;
            float3 displacement = velocity * SimulationTime.TICK_DELTA;
            float distance = math.length(displacement);
            float maximumSubstep = math.max(MIN_SUBSTEP, definition.MaxSubstep);
            int substeps = math.max(1, (int)math.ceil(distance / maximumSubstep));
            substep = displacement / substeps;
            substepDistance = math.length(substep);

            return substeps;
        }

        public static bool IsInWater(IWorld world, float3 position)
        {
            return world.GetBlock((int3)math.floor(position)) == BlockType.Water;
        }

        /// <summary>Доля урона попадания из этой точки: в воде — водная доля снаряда.</summary>
        public static float DamageShareAt(IWorld world, ProjectileDefinition definition, float3 position)
        {
            return IsInWater(world, position) ? definition.WaterDamageShare : 1f;
        }

        /// <summary>Влетевший в воду снаряд один раз теряет долю скорости — и остаток подшагов тика тоже.</summary>
        public static void SlowDownOnEnteringWater(
            IWorld world,
            ProjectileDefinition definition,
            float3 position,
            ref bool isInWater,
            ref float3 velocity,
            ref float3 substep,
            ref float substepDistance
        )
        {
            bool hasEnteredWater = isInWater == false && IsInWater(world, position);

            if (hasEnteredWater == false)
                return;

            isInWater = true;
            velocity *= definition.WaterSpeedShare;
            substep *= definition.WaterSpeedShare;
            substepDistance *= definition.WaterSpeedShare;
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
