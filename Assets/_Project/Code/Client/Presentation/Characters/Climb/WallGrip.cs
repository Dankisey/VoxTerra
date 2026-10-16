using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Есть ли за точкой на стене настоящий блок: стопа при подтягивании не упирается в воздух.</summary>
    /// <remarks>Опоры лазания ищет <see cref="ClimbHoldFinder"/>; здесь — только проверка одной точки.</remarks>
    public static class WallGrip
    {
        /// <summary>Насколько за точку на стене заглядывать в поисках блока, в метрах.</summary>
        private const float INTO_THE_WALL = 0.15f;

        public static bool HasWallBehind(IWorld world, Vector3 point, Vector3 toWall)
        {
            Vector3 inside = point + toWall * INTO_THE_WALL;
            int3 block = (int3)math.floor((float3)inside);

            return world.IsSolid(block);
        }
    }
}
