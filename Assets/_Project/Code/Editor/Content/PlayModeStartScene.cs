using UnityEditor;
using UnityEditor.SceneManagement;

namespace _Project.Code.Editor.Content
{
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        static PlayModeStartScene()
        {
            UseBootstrapWhenUnset();
            EditorApplication.playModeStateChanged += OnPlayModeChanging;
        }

        private static void OnPlayModeChanging(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                UseBootstrapWhenUnset();
        }

        private static void UseBootstrapWhenUnset()
        {
            bool hasStartScene = EditorSceneManager.playModeStartScene != null;

            if (hasStartScene)
                return;

            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(AddressablesContentMenu.BOOT_PATH);
        }
    }
}
