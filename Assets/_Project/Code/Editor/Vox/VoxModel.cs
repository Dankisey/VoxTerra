using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    /// <summary>
    /// Разобранное содержимое файла <c>.vox</c>: габариты первой модели, её воксели и палитра.
    /// </summary>
    /// <remarks>
    /// <see cref="Size"/> — в осях файла (вверх смотрит Z). <see cref="Palette"/> индексируется
    /// <b>индексом цвета вокселя напрямую</b>: нулевая запись не используется, потому что
    /// в формате индекс цвета начинается с единицы.
    /// </remarks>
    public sealed class VoxModel
    {
        public readonly int3 Size;
        public readonly VoxVoxel[] Voxels;
        public readonly Color32[] Palette;
        public readonly bool HasPalette;
        public readonly int ModelCount;

        public VoxModel(int3 size, VoxVoxel[] voxels, Color32[] palette, bool hasPalette, int modelCount)
        {
            Size = size;
            Voxels = voxels;
            Palette = palette;
            HasPalette = hasPalette;
            ModelCount = modelCount;
        }
    }
}
