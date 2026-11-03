using System.IO;
using _Project.Code.Shared.Characters;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    [ScriptedImporter(IMPORTER_VERSION, EXTENSION)]
    public sealed class VoxImporter : ScriptedImporter
    {
        private const int IMPORTER_VERSION = 5;
        private const string EXTENSION = "vox";
        private const string MESH_ID = "mesh";

        [SerializeField] private VoxDetail _detail = VoxDetail.Base;
        [SerializeField] private VoxPivot _pivot = VoxPivot.BottomCenter;
        [SerializeField] private Vector3 _customPivotVoxels;

        [Tooltip("Palette rows mark character color groups: each row of 32 colors is one CharacterColorGroup value.")]
        [SerializeField] private bool _hasColorGroups;
        private readonly VoxMeshBuilder _voxMeshBuilder = new VoxMeshBuilder();
        private readonly VoxParser _voxParser = new VoxParser();
        private readonly VoxSizeCalculator _voxSizeCalculator = new VoxSizeCalculator();
        public float VoxelSize => _voxSizeCalculator.VoxelSizeOf(_detail);

        public bool ApplyColorGroupsForAuthoring(bool enabled)
        {
            if (_hasColorGroups == enabled)
                return false;

            _hasColorGroups = enabled;

            return true;
        }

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

        public override void OnImportAsset(AssetImportContext context)
        {
            byte[] bytes = File.ReadAllBytes(context.assetPath);

            if (_voxParser.TryParse(bytes, out VoxModel model, out string error) == false)
            {
                context.LogImportError(error);

                return;
            }

            WarnAboutSimplifications(model, context);

            string name = Path.GetFileNameWithoutExtension(context.assetPath);
            Vector3 pivot = _voxMeshBuilder.PivotOf(model, _pivot, _customPivotVoxels);
            Mesh mesh = _voxMeshBuilder.Build(model, VoxelSize, pivot, name, _hasColorGroups);

            context.AddObjectToAsset(MESH_ID, mesh);
            context.SetMainObject(mesh);
        }

        private void WarnAboutSimplifications(VoxModel model, AssetImportContext context)
        {
            if (model.ModelCount > 1)
                context.LogImportWarning("The file has multiple models; imported the first");

            if (model.HasPalette == false)
                context.LogImportWarning("The file has no palette; imported all voxels as white");
        }
    }
}
