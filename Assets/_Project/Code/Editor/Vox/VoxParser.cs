using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    /// <summary>Разбирает байты MagicaVoxel <c>.vox</c>: габариты, воксели и палитру первой модели.</summary>
    /// <remarks>
    /// Все нужные чанки — прямые дети <c>MAIN</c>, поэтому обход линейный. Ловушки формата:
    /// индекс цвета вокселя начинается с единицы, а <c>RGBA</c> — с нуля; моделей может быть
    /// несколько (берём первую); палитры может не быть — тогда воксели белые, и это рабочий
    /// результат, потому что цвет части задаёт тонировка.
    /// </remarks>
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
            int end = ChildrenEndOf(main, bytes.Length);

            while (offset + VoxChunk.HEADER_SIZE <= end)
            {
                VoxChunk chunk = VoxChunk.ReadAt(bytes, offset);

                if (chunk.IsInside(end) == false)
                {
                    error = $"Чанк {chunk.Id} выходит за границы файла";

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
                error = "В файле нет чанка SIZE";

                return false;
            }

            if (voxels == null)
            {
                error = "В файле нет чанка XYZI";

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
                error = "Файл короче заголовка .vox";

                return false;
            }

            if (VoxByteReader.ReadId(bytes, 0) != MAGIC)
            {
                error = "Файл не начинается с сигнатуры VOX";

                return false;
            }

            main = VoxChunk.ReadAt(bytes, HEADER_SIZE);

            if (main.Id != MAIN_ID)
            {
                error = "После заголовка нет чанка MAIN";

                return false;
            }

            // Дети MAIN могут обрываться раньше заявленного — это ловит проверка каждого чанка, — но
            // его собственное содержимое обязано помещаться в файл, иначе начало детей неизвестно.
            bool hasValidSizes = main.ContentSize >= 0 && main.ChildrenSize >= 0;
            bool isContentInside = hasValidSizes && (long)main.ContentStart + main.ContentSize <= bytes.Length;

            if (isContentInside == false)
            {
                error = "Длины чанка MAIN не помещаются в файл";

                return false;
            }

            error = null;

            return true;
        }

        /// <remarks>Конец считается в long: заявленная длина детей из файла может быть любой.</remarks>
        private static int ChildrenEndOf(VoxChunk main, int fileLength)
        {
            long declaredEnd = (long)main.ChildrenStart + main.ChildrenSize;

            return declaredEnd < fileLength ? (int)declaredEnd : fileLength;
        }

        private static bool TryCountSize(byte[] bytes, VoxChunk chunk, ref int modelCount, ref int3 size, out string error)
        {
            if (chunk.ContentSize < VoxByteReader.INT_SIZE * SIZE_COMPONENT_COUNT)
            {
                error = "Чанк SIZE короче трёх целых";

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
                error = "Чанк XYZI короче счётчика вокселей";

                return false;
            }

            int count = VoxByteReader.ReadInt(bytes, chunk.ContentStart);
            // Произведение в long: счётчик из файла, и в int оно переполнилось бы до малого числа.
            bool fitsInChunk = count >= 0 && VoxByteReader.INT_SIZE + (long)count * BYTES_PER_VOXEL <= chunk.ContentSize;

            if (fitsInChunk == false)
            {
                error = "Счётчик вокселей в XYZI не сходится с длиной чанка";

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
                error = "Чанк RGBA короче 256 цветов";

                return false;
            }

            palette = new Color32[PALETTE_SIZE];
            palette[0] = Empty;

            // Запись i файла — это цвет с индексом i + 1. Последняя, 256-я, никому не принадлежит.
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
