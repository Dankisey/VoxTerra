using UnityEditor;
using UnityEditor.SceneManagement;

namespace _Project.Code.Editor.Content
{
    /// <summary>Возвращает Bootstrap сценой старта Play после каждого запуска редактора.</summary>
    /// <remarks>
    /// Gameplay не запускается сама: её SceneContext ждёт ContentStartup из Bootstrap. Unity не хранит
    /// сцену старта между запусками редактора, и Play из открытой Gameplay давал мёртвую сцену — H не поднимал хост
    /// (отзыв 2026-10-08). Назначение повторяется и перед входом в Play: delayCall в фоновом редакторе не срабатывает.
    /// Чужую выбранную сцену старта не трогает.
    /// </remarks>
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
