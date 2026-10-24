using System;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Content
{
    public static class ContentAuthoringGuard
    {
        public static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before editing content.");
        }

        public static void RequireCleanScene()
        {
            RequireEditMode();

            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("The scene has unsaved changes. Save or discard other edits first.");
        }
    }
}
