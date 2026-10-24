using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class FlyingSpawnPlacement
    {
        private readonly MovementStep _movementStep;

        public FlyingSpawnPlacement(MovementStep movementStepDependency)
        {
            _movementStep = movementStepDependency;
        }

        public float3 FindAtHeight(
            float3 surfaceFeet,
            float wantedHeight,
            MovementBody body,
            IWorld world,
            MovementSettings settings
        )
        {
            float3 position = surfaceFeet;
            float rise = math.max(wantedHeight - surfaceFeet.y, 0f);
            float3 velocity = new float3(0f, rise / SimulationTime.TICK_DELTA, 0f);
            _movementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref position, ref velocity);

            return position;
        }
    }
}
