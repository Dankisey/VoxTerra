using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Editor.Content;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Подключает настройки камеры к корню контента, сохраняя существующие значения.</summary>
    public static class CameraSettingsAssetMenu
    {
        private const string FOLDER_NAME = "Camera";
        private const string FILE_NAME = "CameraSettings.asset";
        private const string ROOT_FIELD = "_cameraSettings";

        [MenuItem("CubePG/Camera/Create or Link Settings")]
        public static void CreateOrLink()
        {
            using GameplayAssetsAssigner assigner = GameplayAssetsAssigner.LoadRequired(ROOT_FIELD);

            CameraSettings settings = SettingsAssetCreator.LoadOrCreate<CameraSettings>(FOLDER_NAME, FILE_NAME);
            AddressablesContentMenu.RegisterConfigs();
            assigner.Assign((ROOT_FIELD, settings));

            Selection.activeObject = settings;
        }
    }
}
