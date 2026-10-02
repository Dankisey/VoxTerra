using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Поднимает место появления от поверхности к высоте полёта тем же проходом по вокселям.</summary>
    public static class FlyingSpawnPlacement
    {
        public static float3 FindAtHeight(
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

            MovementStep.MoveThroughVoxels(world, settings, body.Radius, body.Height, ref position, ref velocity);

            return position;
        }
    }
}
