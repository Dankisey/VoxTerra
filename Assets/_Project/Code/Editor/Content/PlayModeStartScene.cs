using UnityEditor;
using UnityEditor.SceneManagement;

namespace _Project.Code.Editor.Content
{
    [InitializeOnLoad]
    public sealed class PlayModeStartScene
    {
        static PlayModeStartScene()
        {
            PlayModeStartScene startup = new PlayModeStartScene();
            startup.UseBootstrapWhenUnset();
            EditorApplication.playModeStateChanged += startup.OnPlayModeChanging;
        }

        private void OnPlayModeChanging(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                UseBootstrapWhenUnset();
        }

        private void UseBootstrapWhenUnset()
        {
            bool hasStartScene = EditorSceneManager.playModeStartScene != null;

            if (hasStartScene)
                return;

            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(AddressablesContentMenu.BOOT_PATH);
        }
    }
}
