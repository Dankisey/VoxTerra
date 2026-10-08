using System;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Content
{
    /// <summary>Проверяет условия безопасного запуска команд авторинга.</summary>
    /// <remarks>Статика — проверки для входов Unity MenuItem и batch executeMethod.</remarks>
    public static class ContentAuthoringGuard
    {
        public static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before editing content.");
        }

        /// <remarks>Изменённую сцену не трогает: сохранение прихватило бы чужие правки.</remarks>
        public static void RequireCleanScene()
        {
            RequireEditMode();

            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Сцена изменена. Сначала сохрани или отмени чужие правки.");
        }
    }
}
