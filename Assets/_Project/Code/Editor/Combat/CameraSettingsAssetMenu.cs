using _Project.Code.Client.Presentation.Camera;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Создаёт стартовые настройки камеры и назначает их <c>GameplayInstaller</c> открытой сцены.</summary>
    public static class CameraSettingsAssetMenu
    {
        private const string FOLDER_NAME = "Camera";
        private const string FILE_NAME = "CameraSettings.asset";
        private const string INSTALLER_FIELD = "_cameraSettings";

        [MenuItem("Tools/CubePG/Combat/Install M5 Camera Settings")]
        public static void InstallM5CameraSettings()
        {
            InstallerFieldAssigner.RequireCleanScene();

            CameraSettings settings = SettingsAssetCreator.LoadOrCreate<CameraSettings>(FOLDER_NAME, FILE_NAME);
            InstallerFieldAssigner.Assign(INSTALLER_FIELD, settings);

            Selection.activeObject = settings;
        }
    }
}
