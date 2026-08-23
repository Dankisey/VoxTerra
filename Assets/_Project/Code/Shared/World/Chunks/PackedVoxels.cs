using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>
    /// Упаковка вокселей чанка по четыре бита на индекс палитры.
    /// </summary>
    /// <remarks>
    /// Это единственное место в проекте, где живёт битовая арифметика вокселей.
    /// Размазанная по коду, она даёт ошибки, которые проявляются как случайные блоки
    /// не того типа ровно на чётных или ровно на нечётных индексах, и ищутся долго.
    ///
    /// Порядок индексации внутри чанка выбран так, чтобы <c>x</c> шёл подряд в памяти:
    /// по нему бежит внутренний цикл и генератора, и мешера.
    /// </remarks>
    public static class PackedVoxels
    {
        private const int LOW_NIBBLE_MASK = 0x0F;
        private const int HIGH_NIBBLE_MASK = 0xF0;
        private const int NIBBLE_BITS = 4;

        public static int IndexOf(int x, int y, int z)
        {
            return (y * WorldConstants.CHUNK_SIZE + z) * WorldConstants.CHUNK_SIZE + x;
        }

        public static int IndexOf(int3 localPosition)
        {
            return IndexOf(localPosition.x, localPosition.y, localPosition.z);
        }

        public static byte Read(NativeArray<byte> packed, int chunkByteOffset, int voxelIndex)
        {
            int byteIndex = chunkByteOffset + (voxelIndex >> 1);
            int shift = (voxelIndex & 1) << 2;

            return (byte)((packed[byteIndex] >> shift) & LOW_NIBBLE_MASK);
        }

        public static void Write(NativeArray<byte> packed, int chunkByteOffset, int voxelIndex, byte value)
        {
            int byteIndex = chunkByteOffset + (voxelIndex >> 1);
            bool isLowNibble = (voxelIndex & 1) == 0;
            int cleared = packed[byteIndex] & (isLowNibble ? HIGH_NIBBLE_MASK : LOW_NIBBLE_MASK);
            int shifted = (value & LOW_NIBBLE_MASK) << (isLowNibble ? 0 : NIBBLE_BITS);

            packed[byteIndex] = (byte)(cleared | shifted);
        }
    }
}
