using System;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Content
{
    public sealed class ContentAuthoringGuard
    {
        public void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before editing content.");
        }

        public void RequireCleanScene()
        {
            RequireEditMode();

            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("The scene has unsaved changes. Save or discard other edits first.");
        }
    }
}
