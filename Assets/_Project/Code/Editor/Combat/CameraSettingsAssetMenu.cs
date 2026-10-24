using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Editor.Content;
using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    public sealed class CameraSettingsAssetMenu
    {
        private const string SETTINGS_PATH = "Assets/_Project/Settings/Camera/CameraSettings.asset";
        private const string ROOT_FIELD = "_cameraSettings";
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
            using GameplayAssetsAssigner assigner = _gameplayAssetsAssignerLoader.LoadRequired(ROOT_FIELD);

            CameraSettings settings = _contentAssetStore.LoadOrCreate<CameraSettings>(SETTINGS_PATH);
            _addressablesContentMenu.RegisterConfigs();
            assigner.Assign((ROOT_FIELD, settings));

            Selection.activeObject = settings;
        }
    }
}
