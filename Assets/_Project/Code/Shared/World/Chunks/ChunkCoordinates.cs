using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>
    /// Перевод между мировой координатой блока и адресом «чанк плюс локальная координата».
    /// </summary>
    /// <remarks>
    /// Координата чанка берётся арифметическим сдвигом, а не делением. Деление в C#
    /// округляет к нулю, поэтому <c>-1 / 32</c> даёт <c>0</c>, а нужен <c>-1</c>:
    /// иначе весь ряд чанков в отрицательных координатах съезжает на один.
    /// Работает это только потому, что сторона чанка — степень двойки.
    /// </remarks>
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
