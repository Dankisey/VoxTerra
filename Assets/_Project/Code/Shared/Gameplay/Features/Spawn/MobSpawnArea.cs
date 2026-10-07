using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Серверная область населения: полные вертикальные столбцы вокруг всех игроков.</summary>
    /// <remarks>Чистая формула. Визуальные резиденты хоста не расширяют область симуляции мобов.</remarks>
    public static class MobSpawnArea
    {
        public static int2 ColumnAt(float3 feet)
        {
            int3 chunk = ChunkCoordinates.ToChunk((int3)math.floor(feet));

            return chunk.xz;
        }

        public static bool IsWithinRadius(float3 feet, IReadOnlyList<GameEntity> players, int radiusChunks)
        {
            int2 column = ColumnAt(feet);

            foreach (GameEntity player in players)
            {
                int2 difference = math.abs(column - ColumnAt(player.position.Value));
                bool isInside = difference.x <= radiusChunks && difference.y <= radiusChunks;

                if (isInside)
                    return true;
            }

            return false;
        }

        public static bool HasBodyResidents(IWorld world, float3 feet, float radius, float height)
        {
            int3 first = ChunkCoordinates.ToChunk((int3)math.floor(feet - new float3(radius, 0f, radius)));
            int3 last = ChunkCoordinates.ToChunk((int3)math.floor(feet + new float3(radius, height, radius)));

            for (int y = first.y; y <= last.y; y++)
            {
                for (int z = first.z; z <= last.z; z++)
                {
                    for (int x = first.x; x <= last.x; x++)
                    {
                        if (world.IsResident(new int3(x, y, z)) == false)
                            return false;
                    }
                }
            }

            return true;
        }
    }
}
