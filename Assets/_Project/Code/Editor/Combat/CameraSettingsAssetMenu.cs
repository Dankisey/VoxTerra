using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Editor.Content;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Подключает настройки камеры к корню контента, сохраняя существующие значения.</summary>
    public static class CameraSettingsAssetMenu
    {
        private const string SETTINGS_PATH = "Assets/_Project/Settings/Camera/CameraSettings.asset";
        private const string ROOT_FIELD = "_cameraSettings";

        [MenuItem("CubePG/Camera/Create or Link Settings")]
        public static void CreateOrLink()
        {
            using GameplayAssetsAssigner assigner = GameplayAssetsAssigner.LoadRequired(ROOT_FIELD);

            CameraSettings settings = ContentAssetStore.LoadOrCreate<CameraSettings>(SETTINGS_PATH);
            AddressablesContentMenu.RegisterConfigs();
            assigner.Assign((ROOT_FIELD, settings));

            Selection.activeObject = settings;
        }
    }
}
