using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <remarks>Сдвиг, а не деление: деление в C# округляет к нулю, и <c>-1 / CHUNK_SIZE</c> даёт <c>0</c> вместо <c>-1</c>.</remarks>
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
