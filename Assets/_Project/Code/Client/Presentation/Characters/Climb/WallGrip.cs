using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public static class WallGrip
    {
        private const float INTO_THE_WALL = 0.15f;

        public static bool HasWallBehind(IWorld world, Vector3 point, Vector3 toWall)
        {
            Vector3 inside = point + toWall * INTO_THE_WALL;
            int3 block = (int3)math.floor((float3)inside);

            return world.IsSolid(block);
        }
    }
}
