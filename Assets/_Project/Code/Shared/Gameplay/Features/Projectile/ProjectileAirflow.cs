using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ProjectileAirflow
    {
        public static void Apply(
            IWorld world,
            float3 position,
            ProjectileDefinition definition,
            ref float3 velocity,
            float elapsedTicks
        )
        {
            bool isInUpdraft = world.GetBlock((int3)math.floor(position)) == BlockType.Updraft;

            if (isInUpdraft == false)
                return;

            float change = definition.UpdraftAcceleration * elapsedTicks * SimulationTime.TICK_DELTA;
            velocity.y = math.clamp(definition.UpdraftRiseSpeed, velocity.y - change, velocity.y + change);
        }
    }
}
