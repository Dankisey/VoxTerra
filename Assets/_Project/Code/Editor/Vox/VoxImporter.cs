using System.IO;
using _Project.Code.Shared.Characters;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    [ScriptedImporter(IMPORTER_VERSION, EXTENSION)]
    public sealed class VoxImporter : ScriptedImporter
    {
        private const int IMPORTER_VERSION = 2;
        private const string EXTENSION = "vox";
        private const string MESH_ID = "mesh";

        [SerializeField] private VoxDetail _detail = VoxDetail.Base;
        [SerializeField] private VoxPivot _pivot = VoxPivot.BottomCenter;
        [SerializeField] private Vector3 _customPivotVoxels;

        public float VoxelSize => VoxelSizeOf(_detail);

        public bool ApplyForAuthoring(VoxDetail detail, VoxPivot pivot, Vector3 customPivotVoxels)
        {
            bool isSame = _detail == detail && _pivot == pivot && _customPivotVoxels == customPivotVoxels;

            if (isSame)
                return false;

            _detail = detail;
            _pivot = pivot;
            _customPivotVoxels = customPivotVoxels;

            return true;
        }

        public static float VoxelSizeOf(VoxDetail detail)
        {
            return CharacterCatalogLimits.ART_VOXEL_SIZE / (int)detail;
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            byte[] bytes = File.ReadAllBytes(context.assetPath);

            if (VoxParser.TryParse(bytes, out VoxModel model, out string error) == false)
            {
                context.LogImportError(error);

                return;
            }

            WarnAboutSimplifications(model, context);

            string name = Path.GetFileNameWithoutExtension(context.assetPath);
            Vector3 pivot = VoxMeshBuilder.PivotOf(model, _pivot, _customPivotVoxels);
            Mesh mesh = VoxMeshBuilder.Build(model, VoxelSize, pivot, name);

            context.AddObjectToAsset(MESH_ID, mesh);
            context.SetMainObject(mesh);
        }

        private static void WarnAboutSimplifications(VoxModel model, AssetImportContext context)
        {
            if (model.ModelCount > 1)
                context.LogImportWarning("The file has multiple models; imported the first");

            if (model.HasPalette == false)
                context.LogImportWarning("The file has no palette; imported all voxels as white");
        }
    }
}
