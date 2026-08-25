using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace _Project.Code.Editor.Vox
{
    /// <summary>
    /// Импортирует файл MagicaVoxel <c>.vox</c> как <see cref="Mesh"/> части персонажа.
    /// </summary>
    /// <remarks>
    /// Результат импорта — сам меш, он же главный объект ассета: каталог частей ссылается
    /// прямо на него, без промежуточного префаба.
    ///
    /// Меняешь код разбора или сборки меша — <b>подними <see cref="IMPORTER_VERSION"/></b>,
    /// иначе Unity оставит в кэше старый результат и правка не поедет.
    /// </remarks>
    [ScriptedImporter(IMPORTER_VERSION, EXTENSION)]
    public sealed class VoxImporter : ScriptedImporter
    {
        /// <summary>Арт-воксель персонажа: 1/16 блока мира.</summary>
        public const float ART_VOXEL_SIZE = 0.0625f;

        private const int IMPORTER_VERSION = 1;
        private const string EXTENSION = "vox";
        private const string MESH_ID = "mesh";

        [SerializeField] private float _voxelSize = ART_VOXEL_SIZE;
        [SerializeField] private VoxPivot _pivot = VoxPivot.BottomCenter;
        [SerializeField] private Vector3 _customPivotVoxels;

        public override void OnImportAsset(AssetImportContext context)
        {
            byte[] bytes = File.ReadAllBytes(context.assetPath);

            if (VoxParser.TryParse(bytes, out VoxModel model, out string error) == false)
            {
                context.LogImportError(error);

                return;
            }

            if (model.ModelCount > 1)
                context.LogImportWarning("В файле несколько моделей, импортирована первая");

            if (model.HasPalette == false)
                context.LogImportWarning("В файле нет палитры, все воксели импортированы белыми");

            string name = Path.GetFileNameWithoutExtension(context.assetPath);
            Vector3 pivot = VoxMeshBuilder.PivotOf(model, _pivot, _customPivotVoxels);
            Mesh mesh = VoxMeshBuilder.Build(model, _voxelSize, pivot, name);

            context.AddObjectToAsset(MESH_ID, mesh);
            context.SetMainObject(mesh);
        }
    }
}
