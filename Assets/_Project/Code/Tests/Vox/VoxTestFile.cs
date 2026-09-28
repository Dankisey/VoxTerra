using System.IO;
using _Project.Code.Editor.Vox;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Vox
{
    /// <summary>
    /// Собирает байты файла <c>.vox</c> для тестов: заголовок, <c>MAIN</c> и его дети.
    /// </summary>
    /// <remarks>
    /// Файл строится здесь, а не кладётся в репозиторий бинарником: только так видно,
    /// какие именно байты проверяет тест. Двоичный ассет в тестах пришлось бы открывать
    /// в MagicaVoxel, чтобы понять, что он вообще содержит.
    /// </remarks>
    public static class VoxTestFile
    {
        public const int PALETTE_SIZE = 256;

        private const int VERSION = 150;

        /// <summary>Файл с чанками <c>SIZE</c>, <c>XYZI</c> и, если палитра задана, <c>RGBA</c>.</summary>
        public static byte[] Build(int3 size, VoxVoxel[] voxels, Color32[] palette = null)
        {
            MemoryStream children = new MemoryStream();
            BinaryWriter childrenWriter = new BinaryWriter(children);

            WriteSize(childrenWriter, size);
            WriteVoxels(childrenWriter, voxels);

            if (palette != null)
                WritePalette(childrenWriter, palette);

            childrenWriter.Flush();

            byte[] childrenBytes = children.ToArray();

            MemoryStream file = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(file);

            writer.Write(new[] { 'V', 'O', 'X', ' ' });
            writer.Write(VERSION);
            WriteChunkHeader(writer, "MAIN", 0, childrenBytes.Length);
            writer.Write(childrenBytes);
            writer.Flush();

            return file.ToArray();
        }

        /// <summary>Палитра, в которой все цвета белые, кроме одного — на заданном индексе цвета.</summary>
        public static Color32[] PaletteWith(int colorIndex, Color32 color)
        {
            Color32[] palette = new Color32[PALETTE_SIZE];

            for (int entry = 0; entry < PALETTE_SIZE; entry++)
                palette[entry] = new Color32(255, 255, 255, 255);

            palette[colorIndex] = color;

            return palette;
        }

        private static void WriteSize(BinaryWriter writer, int3 size)
        {
            const int SIZE_CONTENT = 12;

            WriteChunkHeader(writer, "SIZE", SIZE_CONTENT, 0);
            writer.Write(size.x);
            writer.Write(size.y);
            writer.Write(size.z);
        }

        private static void WriteVoxels(BinaryWriter writer, VoxVoxel[] voxels)
        {
            const int BYTES_PER_VOXEL = 4;
            const int COUNTER_SIZE = 4;

            WriteChunkHeader(writer, "XYZI", COUNTER_SIZE + voxels.Length * BYTES_PER_VOXEL, 0);
            writer.Write(voxels.Length);

            foreach (VoxVoxel voxel in voxels)
            {
                writer.Write(voxel.X);
                writer.Write(voxel.Y);
                writer.Write(voxel.Z);
                writer.Write(voxel.ColorIndex);
            }
        }

        /// <summary>
        /// Пишет палитру так, как её пишет сам формат: запись <c>i</c> файла — это цвет
        /// с индексом <c>i + 1</c>, поэтому нулевая запись массива в файл не попадает.
        /// </summary>
        private static void WritePalette(BinaryWriter writer, Color32[] palette)
        {
            const int BYTES_PER_COLOR = 4;

            WriteChunkHeader(writer, "RGBA", PALETTE_SIZE * BYTES_PER_COLOR, 0);

            for (int colorIndex = 0; colorIndex < PALETTE_SIZE; colorIndex++)
            {
                Color32 color = colorIndex + 1 < PALETTE_SIZE ? palette[colorIndex + 1] : new Color32(0, 0, 0, 0);

                writer.Write(color.r);
                writer.Write(color.g);
                writer.Write(color.b);
                writer.Write(color.a);
            }
        }

        private static void WriteChunkHeader(BinaryWriter writer, string id, int contentSize, int childrenSize)
        {
            writer.Write(id.ToCharArray());
            writer.Write(contentSize);
            writer.Write(childrenSize);
        }
    }
}
