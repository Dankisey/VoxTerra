using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Перемещает снаряд на один симуляционный тик без PhysX.</summary>
    /// <remarks>
    /// Вода гасит снаряд, как в Minecraft: каждый тик в ней от скорости остаётся доля, гравитация та же,
    /// поэтому стрела почти сразу останавливается и тонет, а медленное попадание слабое (<see cref="ProjectileDamage"/>). Доля — у определения
    /// снаряда; гарпун их не имеет. Те же правила у живого полёта, догона и клиентской дуги.
    /// </remarks>
    public static class ProjectileMotion
    {
        private const float MIN_SUBSTEP = 0.0001f;
        private const float MAX_SUBSTEP = 0.9f;

        /// <summary>Переносит снаряд на тик целиком или останавливает у первого твёрдого блока.</summary>
        /// <param name="isFalling">Действует ли в этом тике тяжесть (<see cref="ProjectileFall"/>).</param>
        /// <returns><c>true</c>, если снаряд упёрся в блок; точка упора — в <paramref name="impactPosition"/>.</returns>
        public static bool MoveThroughVoxels(
            IWorld world,
            ProjectileDefinition definition,
            bool isFalling,
            ref float3 position,
            ref float3 velocity,
            out float3 impactPosition
        )
        {
            bool isInWater = IsInWater(world, position);
            int substeps = BeginSubsteps(definition, isInWater, isFalling, ref velocity, out float substepTicks);

            for (int index = 0; index < substeps; index++)
            {
                float3 substep = CalculateSubstep(world, position, definition, ref velocity, substepTicks);
                float substepDistance = math.length(substep);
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

        /// <summary>Начинает целый симуляционный тик: вода и гравитация, затем безопасное разбиение времени полёта.</summary>
        /// <param name="isFalling">Кончился ли прямой участок полёта или снаряд в воде (<see cref="ProjectileFall.IsFallingAt"/>).</param>
        /// <param name="substepTicks">Доля одного тика на подшаг, не секунды.</param>
        /// <remarks>
        /// Верхняя граница скорости учитывает весь возможный подъём внутри потока за этот тик.
        /// Поэтому последующее ускорение не удлиняет сдвиг сверх настройки; чтений мира столько,
        /// сколько коротких подшагов, без отдельного поиска столбцов воздуха.
        /// </remarks>
        public static int BeginSubsteps(
            ProjectileDefinition definition,
            bool isInWater,
            bool isFalling,
            ref float3 velocity,
            out float substepTicks
        )
        {
            if (isInWater)
                velocity *= definition.WaterSpeedKeptPerTick;

            if (isFalling)
                velocity.y += definition.Gravity * SimulationTime.TICK_DELTA;

            float possibleChange = definition.UpdraftAcceleration * SimulationTime.TICK_DELTA;
            float possibleVerticalSpeed = math.clamp(definition.UpdraftRiseSpeed, velocity.y - possibleChange, velocity.y + possibleChange);
            float3 speedBound = velocity;
            speedBound.y = math.max(math.abs(velocity.y), math.abs(possibleVerticalSpeed));
            float distanceBound = math.length(speedBound) * SimulationTime.TICK_DELTA;
            float maximumSubstep = math.clamp(definition.MaxSubstep, MIN_SUBSTEP, MAX_SUBSTEP);
            int substeps = math.max(1, (int)math.ceil(distanceBound / maximumSubstep));
            substepTicks = 1f / substeps;

            return substeps;
        }

        /// <summary>Спрашивает поток в нынешней точке и получает сдвиг одного короткого подшага.</summary>
        /// <param name="substepTicks">Доля симуляционного тика из <see cref="BeginSubsteps"/>, не секунды.</param>
        /// <remarks>Один и тот же цикл нужен живому полёту, догону и клиентскому отображению.</remarks>
        public static float3 CalculateSubstep(
            IWorld world,
            float3 position,
            ProjectileDefinition definition,
            ref float3 velocity,
            float substepTicks
        )
        {
            ProjectileAirflow.Apply(world, position, definition, ref velocity, substepTicks);

            return velocity * (substepTicks * SimulationTime.TICK_DELTA);
        }

        public static bool IsInWater(IWorld world, float3 position)
        {
            return world.GetBlock((int3)math.floor(position)) == BlockType.Water;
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
