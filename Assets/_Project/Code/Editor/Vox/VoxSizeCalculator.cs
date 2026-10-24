using System.IO;
using _Project.Code.Shared.Characters;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    public sealed class VoxSizeCalculator
    {
        public float VoxelSizeOf(VoxDetail detail)
        {
            return CharacterCatalogLimits.ART_VOXEL_SIZE / (int)detail;
        }
    }
}
