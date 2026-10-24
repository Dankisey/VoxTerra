using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    public static class VoxParser
    {
        private const int HEADER_SIZE = 8;
        private const int PALETTE_SIZE = 256;
        private const int BYTES_PER_VOXEL = 4;
        private const int BYTES_PER_COLOR = 4;
        private const int SIZE_COMPONENT_COUNT = 3;
        private const string MAGIC = "VOX ";
        private const string MAIN_ID = "MAIN";
        private const string SIZE_ID = "SIZE";
        private const string VOXELS_ID = "XYZI";
        private const string PALETTE_ID = "RGBA";

        private static readonly Color32 White = new(255, 255, 255, 255);
        private static readonly Color32 Empty = new(0, 0, 0, 0);

        public static bool TryParse(byte[] bytes, out VoxModel model, out string error)
        {
            model = null;

            if (TryReadMain(bytes, out VoxChunk main, out error) == false)
                return false;

            int3 size = int3.zero;
            VoxVoxel[] voxels = null;
            Color32[] palette = null;
            int modelCount = 0;
            int offset = main.ChildrenStart;
            int end = ChildrenEndWithinFile(main, bytes.Length);

            while (offset + VoxChunk.HEADER_SIZE <= end)
            {
                VoxChunk chunk = VoxChunk.ReadAt(bytes, offset);

                if (chunk.IsInside(end) == false)
                {
                    error = $"Chunk {chunk.Id} extends beyond the file";

                    return false;
                }

                bool isFirstVoxels = chunk.Id == VOXELS_ID && voxels == null;
                bool isFirstPalette = chunk.Id == PALETTE_ID && palette == null;

                if (chunk.Id == SIZE_ID && TryCountSize(bytes, chunk, ref modelCount, ref size, out error) == false)
                    return false;

                if (isFirstVoxels && TryReadVoxels(bytes, chunk, out voxels, out error) == false)
                    return false;

                if (isFirstPalette && TryReadPalette(bytes, chunk, out palette, out error) == false)
                    return false;

                offset = chunk.NextOffset;
            }

            if (modelCount == 0)
            {
                error = "The file has no SIZE chunk";

                return false;
            }

            if (voxels == null)
            {
                error = "The file has no XYZI chunk";

                return false;
            }

            bool hasPalette = palette != null;
            model = new VoxModel(size, voxels, hasPalette ? palette : WhitePalette(), hasPalette, modelCount);
            error = null;

            return true;
        }

        private static bool TryReadMain(byte[] bytes, out VoxChunk main, out string error)
        {
            main = default;
            bool isLongEnough = bytes != null && bytes.Length >= HEADER_SIZE + VoxChunk.HEADER_SIZE;

            if (isLongEnough == false)
            {
                error = "The file is shorter than the .vox header";

                return false;
            }

            if (VoxByteReader.ReadId(bytes, 0) != MAGIC)
            {
                error = "The file does not start with the VOX signature";

                return false;
            }

            main = VoxChunk.ReadAt(bytes, HEADER_SIZE);

            if (main.Id != MAIN_ID)
            {
                error = "No MAIN chunk after the header";

                return false;
            }

            // Validate MAIN content before locating children; child truncation is checked per chunk.
            bool hasValidSizes = main.ContentSize >= 0 && main.ChildrenSize >= 0;
            bool isContentInside = hasValidSizes && (long)main.ContentStart + main.ContentSize <= bytes.Length;

            if (isContentInside == false)
            {
                error = "MAIN chunk lengths exceed the file size";

                return false;
            }

            error = null;

            return true;
        }

        private static int ChildrenEndWithinFile(VoxChunk main, int fileLength)
        {
            long declaredEnd = (long)main.ChildrenStart + main.ChildrenSize;

            return declaredEnd < fileLength ? (int)declaredEnd : fileLength;
        }

        private static bool TryCountSize(byte[] bytes, VoxChunk chunk, ref int modelCount, ref int3 size, out string error)
        {
            if (chunk.ContentSize < VoxByteReader.INT_SIZE * SIZE_COMPONENT_COUNT)
            {
                error = "The SIZE chunk is shorter than three integers";

                return false;
            }

            modelCount++;

            if (modelCount == 1)
                size = ReadSize(bytes, chunk.ContentStart);

            error = null;

            return true;
        }

        private static bool TryReadVoxels(byte[] bytes, VoxChunk chunk, out VoxVoxel[] voxels, out string error)
        {
            voxels = null;

            if (chunk.ContentSize < VoxByteReader.INT_SIZE)
            {
                error = "The XYZI chunk is shorter than the voxel count";

                return false;
            }

            int count = VoxByteReader.ReadInt(bytes, chunk.ContentStart);
            bool fitsInChunk = count >= 0 && VoxByteReader.INT_SIZE + (long)count * BYTES_PER_VOXEL <= chunk.ContentSize;

            if (fitsInChunk == false)
            {
                error = "The XYZI voxel count does not match the chunk length";

                return false;
            }

            voxels = new VoxVoxel[count];
            int firstVoxel = chunk.ContentStart + VoxByteReader.INT_SIZE;

            for (int i = 0; i < count; i++)
            {
                int at = firstVoxel + i * BYTES_PER_VOXEL;
                voxels[i] = new VoxVoxel(bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]);
            }

            error = null;

            return true;
        }

        private static bool TryReadPalette(byte[] bytes, VoxChunk chunk, out Color32[] palette, out string error)
        {
            palette = null;

            if (chunk.ContentSize < PALETTE_SIZE * BYTES_PER_COLOR)
            {
                error = "The RGBA chunk has fewer than 256 colors";

                return false;
            }

            palette = new Color32[PALETTE_SIZE];
            palette[0] = Empty;

            // RGBA entries precede their voxel color indices; the final entry is unused.
            for (int i = 0; i < PALETTE_SIZE - 1; i++)
            {
                int at = chunk.ContentStart + i * BYTES_PER_COLOR;
                palette[i + 1] = new Color32(bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]);
            }

            error = null;

            return true;
        }

        private static Color32[] WhitePalette()
        {
            Color32[] palette = new Color32[PALETTE_SIZE];
            palette[0] = Empty;

            for (int i = 1; i < PALETTE_SIZE; i++)
                palette[i] = White;

            return palette;
        }

        private static int3 ReadSize(byte[] bytes, int offset)
        {
            int x = VoxByteReader.ReadInt(bytes, offset);
            int y = VoxByteReader.ReadInt(bytes, offset + VoxByteReader.INT_SIZE);
            int z = VoxByteReader.ReadInt(bytes, offset + VoxByteReader.INT_SIZE * 2);

            return new int3(x, y, z);
        }
    }
}
