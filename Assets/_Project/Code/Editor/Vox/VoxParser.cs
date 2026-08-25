using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    /// <summary>
    /// Разбирает байты файла MagicaVoxel <c>.vox</c>: габариты, воксели и палитру первой модели.
    /// </summary>
    /// <remarks>
    /// Формат — контейнер вида RIFF: заголовок <c>VOX </c> плюс версия, дальше чанки
    /// «идентификатор, длина содержимого, длина детей». Все интересные чанки лежат прямыми
    /// детьми <c>MAIN</c>, поэтому обход тут линейный, а не рекурсивный: у чанка с непустыми
    /// детьми содержимое и дети просто пропускаются целиком.
    ///
    /// Ловушки формата, каждая из которых стоит дня отладки:
    /// <list type="bullet">
    /// <item>индекс цвета вокселя начинается с единицы, а чанк <c>RGBA</c> читается с нуля —
    /// поэтому запись <c>i</c> палитры файла кладётся в <c>Palette[i + 1]</c>;</item>
    /// <item>в файле может быть несколько моделей (чанк <c>PACK</c>); берём первую пару
    /// <c>SIZE</c>/<c>XYZI</c>, остальные считаем и отдаём числом наружу, чтобы импортёр
    /// мог предупредить;</item>
    /// <item>чанка <c>RGBA</c> может не быть вовсе. Палитру по умолчанию из спецификации
    /// мы <b>не воспроизводим</b>: наш арт-пайплайн красит часть тонировкой, а белый воксель
    /// даёт ровно цвет тонировки — то есть белая заливка тут не заглушка, а рабочий результат.
    /// Импортёр про это предупреждает.</item>
    /// </list>
    /// </remarks>
    public static class VoxParser
    {
        private const int HEADER_SIZE = 8;
        private const int CHUNK_HEADER_SIZE = 12;
        private const int PALETTE_SIZE = 256;
        private const int BYTES_PER_INT = 4;
        private const int BYTES_PER_VOXEL = 4;
        private const int BYTES_PER_COLOR = 4;
        private const int SIZE_COMPONENT_COUNT = 3;
        private const string MAGIC = "VOX ";
        private const string MAIN_ID = "MAIN";
        private const string SIZE_ID = "SIZE";
        private const string VOXELS_ID = "XYZI";
        private const string PALETTE_ID = "RGBA";

        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Color32 Empty = new Color32(0, 0, 0, 0);

        /// <summary>Разбирает файл целиком. Возвращает <c>false</c> и текст ошибки, если байты не похожи на <c>.vox</c>.</summary>
        public static bool TryParse(byte[] bytes, out VoxModel model, out string error)
        {
            model = null;

            if (bytes == null || bytes.Length < HEADER_SIZE + CHUNK_HEADER_SIZE)
            {
                error = "Файл короче заголовка .vox";

                return false;
            }

            if (ReadId(bytes, 0) != MAGIC)
            {
                error = "Файл не начинается с сигнатуры VOX";

                return false;
            }

            if (ReadId(bytes, HEADER_SIZE) != MAIN_ID)
            {
                error = "После заголовка нет чанка MAIN";

                return false;
            }

            int mainContentSize = ReadInt(bytes, HEADER_SIZE + BYTES_PER_INT);
            int mainChildrenSize = ReadInt(bytes, HEADER_SIZE + BYTES_PER_INT * 2);
            int offset = HEADER_SIZE + CHUNK_HEADER_SIZE + mainContentSize;
            int end = math.min(bytes.Length, offset + mainChildrenSize);

            int3 size = int3.zero;
            VoxVoxel[] voxels = null;
            Color32[] palette = null;
            int modelCount = 0;

            while (offset + CHUNK_HEADER_SIZE <= end)
            {
                string id = ReadId(bytes, offset);
                int contentSize = ReadInt(bytes, offset + BYTES_PER_INT);
                int childrenSize = ReadInt(bytes, offset + BYTES_PER_INT * 2);
                int content = offset + CHUNK_HEADER_SIZE;

                if (contentSize < 0 || childrenSize < 0 || content + contentSize > end)
                {
                    error = "Чанк " + id + " выходит за границы файла";

                    return false;
                }

                if (id == SIZE_ID)
                {
                    if (contentSize < BYTES_PER_INT * SIZE_COMPONENT_COUNT)
                    {
                        error = "Чанк SIZE короче трёх целых";

                        return false;
                    }

                    modelCount++;

                    if (modelCount == 1)
                        size = ReadSize(bytes, content);
                }

                if (id == VOXELS_ID && voxels == null)
                {
                    if (TryReadVoxels(bytes, content, contentSize, out voxels, out error) == false)
                        return false;
                }

                if (id == PALETTE_ID && palette == null)
                {
                    if (TryReadPalette(bytes, content, contentSize, out palette, out error) == false)
                        return false;
                }

                offset = content + contentSize + childrenSize;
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

        private static bool TryReadVoxels(byte[] bytes, int content, int contentSize, out VoxVoxel[] voxels, out string error)
        {
            voxels = null;

            if (contentSize < BYTES_PER_INT)
            {
                error = "Чанк XYZI короче счётчика вокселей";

                return false;
            }

            int count = ReadInt(bytes, content);

            if (count < 0 || BYTES_PER_INT + count * BYTES_PER_VOXEL > contentSize)
            {
                error = "Счётчик вокселей в XYZI не сходится с длиной чанка";

                return false;
            }

            voxels = new VoxVoxel[count];

            for (int i = 0; i < count; i++)
            {
                int at = content + BYTES_PER_INT + i * BYTES_PER_VOXEL;

                voxels[i] = new VoxVoxel(bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]);
            }

            error = null;

            return true;
        }

        private static bool TryReadPalette(byte[] bytes, int content, int contentSize, out Color32[] palette, out string error)
        {
            palette = null;

            if (contentSize < PALETTE_SIZE * BYTES_PER_COLOR)
            {
                error = "Чанк RGBA короче 256 цветов";

                return false;
            }

            palette = new Color32[PALETTE_SIZE];
            palette[0] = Empty;

            // Запись i файла — это цвет с индексом i + 1. Последняя, 256-я, никому не принадлежит.
            for (int i = 0; i < PALETTE_SIZE - 1; i++)
            {
                int at = content + i * BYTES_PER_COLOR;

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
            return new int3(
                ReadInt(bytes, offset),
                ReadInt(bytes, offset + BYTES_PER_INT),
                ReadInt(bytes, offset + BYTES_PER_INT * 2));
        }

        private static string ReadId(byte[] bytes, int offset)
        {
            char[] id = new char[BYTES_PER_INT];

            for (int i = 0; i < BYTES_PER_INT; i++)
                id[i] = (char)bytes[offset + i];

            return new string(id);
        }

        /// <summary>Читает целое из четырёх байт в порядке от младшего — как записано в формате.</summary>
        private static int ReadInt(byte[] bytes, int offset)
        {
            return bytes[offset]
                   | bytes[offset + 1] << 8
                   | bytes[offset + 2] << 16
                   | bytes[offset + 3] << 24;
        }
    }
}
