using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Размещает наземное тело над исходной опорой, проверяя всю коробку.</summary>
    /// <remarks>
    /// Чистый расчёт над IWorld, без состояния сущности. Исправляет только начальное погружение
    /// в рельеф; отдельный потолок над свободным слоем ступней не пересекает.
    /// </remarks>
    public static class GroundSpawnPlacement
    {
        private const float MAX_INITIAL_RAISE = 8f;
        private const int FEET_ABOVE_BLOCK = 1;

        public static bool TryAt(IWorld world, float3 feet, MovementBody body, out float3 safeFeet)
        {
            safeFeet = feet;
            float3 candidate = feet;
            float highestFeet = feet.y + MAX_INITIAL_RAISE;

            while (candidate.y <= highestFeet)
            {
                bool isBlocked = VoxelBox.IsBlocked(world, candidate, body.Radius, body.Height, out int3 blockMin, out int3 blockMax);

                if (HasResidents(world, candidate, body, blockMin, blockMax) == false)
                    return false;

                if (isBlocked == false)
                {
                    if (VoxelBox.IsSupported(world, candidate, body.Radius) == false)
                        return false;

                    safeFeet = candidate;

                    return true;
                }

                if (HasSolidFeetRow(world, blockMin, blockMax) == false)
                    return false;

                candidate.y = blockMin.y + FEET_ABOVE_BLOCK;
            }

            return false;
        }

        private static bool HasResidents(IWorld world, float3 feet, MovementBody body, int3 blockMin, int3 blockMax)
        {
            int probeY = (int)math.floor(feet.y - MovementConstants.GROUND_PROBE_DEPTH);
            int3 supportMin = new int3(
                (int)math.floor(feet.x - body.Radius + MovementConstants.COLLISION_EPSILON),
                probeY,
                (int)math.floor(feet.z - body.Radius + MovementConstants.COLLISION_EPSILON)
            );
            int3 supportMax = new int3(
                (int)math.ceil(feet.x + body.Radius - MovementConstants.COLLISION_EPSILON) - FEET_ABOVE_BLOCK,
                probeY,
                (int)math.ceil(feet.z + body.Radius - MovementConstants.COLLISION_EPSILON) - FEET_ABOVE_BLOCK
            );
            int3 chunkMin = ChunkCoordinates.ToChunk(math.min(blockMin, supportMin));
            int3 chunkMax = ChunkCoordinates.ToChunk(math.max(blockMax, supportMax));

            for (int y = chunkMin.y; y <= chunkMax.y; y++)
            {
                for (int z = chunkMin.z; z <= chunkMax.z; z++)
                {
                    for (int x = chunkMin.x; x <= chunkMax.x; x++)
                    {
                        if (world.IsResident(new int3(x, y, z)) == false)
                            return false;
                    }
                }
            }

            return true;
        }

        private static bool HasSolidFeetRow(IWorld world, int3 blockMin, int3 blockMax)
        {
            for (int z = blockMin.z; z <= blockMax.z; z++)
            {
                for (int x = blockMin.x; x <= blockMax.x; x++)
                {
                    if (world.IsSolid(new int3(x, blockMin.y, z)))
                        return true;
                }
            }

            return false;
        }
    }
}
