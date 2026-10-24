using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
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
