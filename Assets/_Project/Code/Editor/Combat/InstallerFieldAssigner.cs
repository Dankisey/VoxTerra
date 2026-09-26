using System;
using _Project.Code.EntryPoint.Installers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Проставляет ассет в поле <see cref="GameplayInstaller"/> открытой сцены и сохраняет её.</summary>
    public static class InstallerFieldAssigner
    {
        /// <remarks>Изменённую сцену не трогает: сохранение прихватило бы чужие правки.</remarks>
        public static void RequireCleanScene()
        {
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Сцена изменена. Сначала сохрани или отмени чужие правки.");
        }

        public static void Assign(string fieldName, Object asset)
        {
            GameplayInstaller installer = Object.FindFirstObjectByType<GameplayInstaller>();

            if (installer == null)
                throw new InvalidOperationException("В открытой сцене нет GameplayInstaller.");

            SerializedObject serializedInstaller = new(installer);
            SerializedProperty field = serializedInstaller.FindProperty(fieldName);

            if (field == null)
                throw new InvalidOperationException($"GameplayInstaller не содержит поле {fieldName}.");

            field.objectReferenceValue = asset;
            serializedInstaller.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
