using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    public sealed class CameraSettingsAssetMenu
    {
        private const string SETTINGS_PATH = "Assets/_Project/Settings/Camera/CameraSettings.asset";
        private readonly AddressablesContentMenu _addressablesContentMenu = new AddressablesContentMenu();
        private readonly ContentAssetStore _contentAssetStore = new ContentAssetStore();
        private readonly GameplayAssetsAssignerLoader _gameplayAssetsAssignerLoader = new GameplayAssetsAssignerLoader();
        [MenuItem("VoxTerra/Camera/Create or Link Settings")]
        public static void CreateOrLink()
        {
            new CameraSettingsAssetMenu().RunCreateOrLink();
        }

        public void RunCreateOrLink()
        {
            using GameplayAssetsAssigner assigner = _gameplayAssetsAssignerLoader.LoadRequired(GameplayAssets.CAMERA_SETTINGS_FIELD);

            CameraSettings settings = _contentAssetStore.LoadOrCreate<CameraSettings>(SETTINGS_PATH);
            _addressablesContentMenu.RegisterConfigs();
            assigner.Assign((GameplayAssets.CAMERA_SETTINGS_FIELD, settings));

            Selection.activeObject = settings;
        }
    }
}
