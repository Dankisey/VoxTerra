using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Creatures
{
    public static class CreatureArtAssets
    {
        public static void ImportRigModel(string path, string generator)
        {
            AssetDatabase.ImportAsset(path);

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;

            if (importer == null)
                throw new InvalidOperationException("Missing rig " + path + ": first run " + generator + ".");

            importer.animationType = ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.bakeAxisConversion = false;
            importer.useFileScale = true;
            importer.SaveAndReimport();
        }

        public static GameObject SaveScaledRig(GameObject source, string prefabPath, string name, float scale)
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;

            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(source, previewScene);
                instance.name = name;
                instance.transform.localScale = Vector3.one * scale;

                return PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            }
            finally
            {
                if (instance != null)
                    Object.DestroyImmediate(instance);

                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        public static Mesh SaveMesh(Mesh built, string path)
        {
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (saved == null)
            {
                AssetDatabase.CreateAsset(built, path);

                return built;
            }

            EditorUtility.CopySerialized(built, saved);
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
            // Reload to refresh GPU geometry after CopySerialized.
            Resources.UnloadAsset(saved);

            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }
    }
}
