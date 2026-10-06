using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Коробка персонажа против воксельной сетки. Строится вверх от ступней.</summary>
    /// <remarks>Обобщена по способу чтения блоков: те же проверки работают в системах и в задании Burst поиска пути.</remarks>
    public static class VoxelBox
    {
        /// <summary>Диапазон блоков отдаётся, чтобы знать, к какой грани возвращать персонажа.</summary>
        public static bool IsBlocked<TBlocks>(
            in TBlocks world,
            float3 position,
            float halfWidth,
            float height,
            out int3 blockMin,
            out int3 blockMax
        )
            where TBlocks : IBlockReader
        {
            RangeOf(position, halfWidth, height, out blockMin, out blockMax);

            return IsBlockedInRange(world, blockMin, blockMax);
        }

        /// <summary>Коробка короткого перемещения: проверяются и края тела между концами отрезка.</summary>
        /// <remarks>Охватывающий AABB слегка завышает занятое место на диагонали; короткие отрезки ограничивают эту погрешность.</remarks>
        public static bool IsBlockedBetween<TBlocks>(in TBlocks world, float3 from, float3 to, float halfWidth, float height)
            where TBlocks : IBlockReader
        {
            RangeOf(from, halfWidth, height, out int3 fromMin, out int3 fromMax);
            RangeOf(to, halfWidth, height, out int3 toMin, out int3 toMax);

            return IsBlockedInRange(world, math.min(fromMin, toMin), math.max(fromMax, toMax));
        }

        /// <remarks>Щупом вниз: признак из результата перемещения у стоящего персонажа мигал бы через тик.</remarks>
        public static bool IsSupported<TBlocks>(in TBlocks world, float3 position, float halfWidth)
            where TBlocks : IBlockReader
        {
            int probeY = (int)math.floor(position.y - MovementConstants.GROUND_PROBE_DEPTH);
            int minX = (int)math.floor(position.x - halfWidth + MovementConstants.COLLISION_EPSILON);
            int maxX = (int)math.ceil(position.x + halfWidth - MovementConstants.COLLISION_EPSILON) - 1;
            int minZ = (int)math.floor(position.z - halfWidth + MovementConstants.COLLISION_EPSILON);
            int maxZ = (int)math.ceil(position.z + halfWidth - MovementConstants.COLLISION_EPSILON) - 1;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (world.IsSolid(new int3(x, probeY, z)))
                        return true;
                }
            }

            return false;
        }

        private static bool IsBlockedInRange<TBlocks>(in TBlocks world, int3 blockMin, int3 blockMax)
            where TBlocks : IBlockReader
        {
            for (int y = blockMin.y; y <= blockMax.y; y++)
            {
                for (int z = blockMin.z; z <= blockMax.z; z++)
                {
                    for (int x = blockMin.x; x <= blockMax.x; x++)
                    {
                        if (world.IsSolid(new int3(x, y, z)))
                            return true;
                    }
                }
            }

            return false;
        }

        private static void RangeOf(float3 position, float halfWidth, float height, out int3 blockMin, out int3 blockMax)
        {
            float shrink = halfWidth - MovementConstants.COLLISION_EPSILON;
            float3 minimum = new(position.x - shrink, position.y, position.z - shrink);
            float3 maximum = new(position.x + shrink, position.y + height, position.z + shrink);

            blockMin = (int3)math.floor(minimum);
            blockMax = (int3)math.ceil(maximum) - 1;
        }
    }
}
