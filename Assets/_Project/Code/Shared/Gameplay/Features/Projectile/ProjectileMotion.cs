using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileMotion
    {
        private const float MIN_SUBSTEP = 0.0001f;
        private const float MAX_SUBSTEP = 0.9f;
        private readonly ProjectileAirflow _projectileAirflow;
        private readonly VoxelRaycast _voxelRaycast;

        public ProjectileMotion(ProjectileAirflow projectileAirflowDependency, VoxelRaycast voxelRaycastDependency)
        {
            _projectileAirflow = projectileAirflowDependency;
            _voxelRaycast = voxelRaycastDependency;
        }

        public bool MoveThroughVoxels(
            IWorld world,
            ProjectileDefinition definition,
            bool isFalling,
            ref float3 position,
            ref float3 velocity,
            out float3 impactPosition
        )
        {
            bool isInWater = IsInWater(world, position);
            int substeps = BeginSubsteps(definition, isInWater, isFalling, ref velocity, out float substepTickFraction);

            for (int index = 0; index < substeps; index++)
            {
                float3 substep = CalculateSubstep(world, position, definition, ref velocity, substepTickFraction);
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

        public int BeginSubsteps(
            ProjectileDefinition definition,
            bool isInWater,
            bool isFalling,
            ref float3 velocity,
            out float substepTickFraction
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
            substepTickFraction = 1f / substeps;

            return substeps;
        }

        public float3 CalculateSubstep(
            IWorld world,
            float3 position,
            ProjectileDefinition definition,
            ref float3 velocity,
            float substepTickFraction
        )
        {
            _projectileAirflow.Apply(world, position, definition, ref velocity, substepTickFraction);

            return velocity * (substepTickFraction * SimulationTime.TICK_DELTA);
        }

        public bool IsInWater(IWorld world, float3 position)
        {
            return world.GetBlock((int3)math.floor(position)) == BlockType.Water;
        }

        public bool TryMoveFreely(IWorld world, ref float3 position, float3 substep, float substepDistance)
        {
            bool hasHitWall = _voxelRaycast.TryFirstSolid(world, position, substep, substepDistance, out float wallDistance);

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
