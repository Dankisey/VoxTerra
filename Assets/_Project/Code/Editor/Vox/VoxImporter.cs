using System.IO;
using _Project.Code.Shared.Characters;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    /// <summary>Импортирует MagicaVoxel <c>.vox</c> как меш части персонажа.</summary>
    /// <remarks>
    /// Меняешь результат разбора или сборки меша — подними <see cref="IMPORTER_VERSION"/>,
    /// иначе Unity оставит в кэше старый меш.
    /// </remarks>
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

        /// <summary>Задаёт кратность и точку крепления кодом — так их ставит команда контента по таблице генератора.</summary>
        /// <returns><c>true</c>, если что-то поменялось и часть надо переимпортировать.</returns>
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
                context.LogImportWarning("В файле несколько моделей, импортирована первая");

            if (model.HasPalette == false)
                context.LogImportWarning("В файле нет палитры, все воксели импортированы белыми");
        }
    }
}
