using System;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.EntryPoint.Installers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Однократно создаёт стартовые настройки камеры M5 и назначает их текущему GameplayInstaller.</summary>
    public static class CameraSettingsAssetMenu
    {
        private const string SETTINGS_DIRECTORY = "Assets/_Project/Settings";
        private const string CAMERA_DIRECTORY_NAME = "Camera";
        private const string CAMERA_DIRECTORY = SETTINGS_DIRECTORY + "/" + CAMERA_DIRECTORY_NAME;
        private const string SETTINGS_PATH = CAMERA_DIRECTORY + "/CameraSettings.asset";

        [MenuItem("Tools/CubePG/Combat/Install M5 Camera Settings")]
        public static void InstallM5CameraSettings()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.isDirty)
                throw new InvalidOperationException("Сцена изменена. Сначала сохрани или отмени чужие правки, затем установи CameraSettings.");

            EnsureCameraDirectory();

            CameraSettings settings = AssetDatabase.LoadAssetAtPath<CameraSettings>(SETTINGS_PATH);

            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<CameraSettings>();
                AssetDatabase.CreateAsset(settings, SETTINGS_PATH);
            }

            GameplayInstaller installer = UnityEngine.Object.FindFirstObjectByType<GameplayInstaller>();

            if (installer == null)
                throw new InvalidOperationException("В открытой сцене нет GameplayInstaller.");

            SerializedObject serializedInstaller = new SerializedObject(installer);
            SerializedProperty settingsProperty = serializedInstaller.FindProperty("_cameraSettings");

            if (settingsProperty == null)
                throw new InvalidOperationException("GameplayInstaller не содержит поле _cameraSettings.");

            settingsProperty.objectReferenceValue = settings;
            serializedInstaller.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);

            Selection.activeObject = settings;
        }

        private static void EnsureCameraDirectory()
        {
            if (AssetDatabase.IsValidFolder(CAMERA_DIRECTORY))
                return;

            AssetDatabase.CreateFolder(SETTINGS_DIRECTORY, CAMERA_DIRECTORY_NAME);
        }
    }
}
