using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public readonly struct MobSpawnBounds
    {
        private const int LAST_BLOCK_OFFSET = 1;

        public readonly int3 MinChunk;
        public readonly int3 MaxChunk;

        public MobSpawnBounds(int3 minChunk, int3 maxChunk)
        {
            MinChunk = minChunk;
            MaxChunk = maxChunk;
        }

        public MobSpawnBounds(float3 feet, MovementBody body)
        {
            float3 minimum = feet - new float3(body.Radius, 0f, body.Radius);
            float3 maximum = feet + new float3(body.Radius, body.Height, body.Radius);
            int3 minBlock = (int3)math.floor(minimum);
            int3 maxBlock = (int3)math.ceil(maximum) - LAST_BLOCK_OFFSET;
            MinChunk = default(ChunkCoordinates).ToChunk(minBlock);
            MaxChunk = default(ChunkCoordinates).ToChunk(maxBlock);
        }

        public MobSpawnBounds Encapsulate(MobSpawnBounds other)
        {
            return new MobSpawnBounds(math.min(MinChunk, other.MinChunk), math.max(MaxChunk, other.MaxChunk));
        }

        public bool Contains(float3 feet, int marginChunks)
        {
            int3 playerChunk = default(ChunkCoordinates).ToChunk((int3)math.floor(feet));
            int3 minimum = MinChunk - marginChunks;
            int3 maximum = MaxChunk + marginChunks;
            bool isInside = math.all(playerChunk >= minimum) && math.all(playerChunk <= maximum);

            return isInside;
        }

        public bool IsNearPlayers(IReadOnlyList<GameEntity> players, int marginChunks)
        {
            for (int index = 0; index < players.Count; index++)
            {
                if (Contains(players[index].position.Value, marginChunks))
                    return true;
            }

            return false;
        }
    }
}
