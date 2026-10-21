using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{

    public static class ChunkCoordinates
    {
        public static int3 ToChunk(int3 worldPosition)
        {
            return worldPosition >> WorldConstants.CHUNK_SIZE_SHIFT;
        }

        public static int3 ToLocal(int3 worldPosition)
        {
            return worldPosition & WorldConstants.CHUNK_SIZE_MASK;
        }

        public static int3 ToWorldOrigin(int3 chunkCoordinate)
        {
            return chunkCoordinate * WorldConstants.CHUNK_SIZE;
        }
    }
}
