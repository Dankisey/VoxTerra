using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Creatures
{
    /// <summary>Общие шаги сборки арта существ: импорт арматуры без аниматора, префаб увеличенной арматуры, меш части.</summary>
    /// <remarks>Статика — команды редактора без состояния; одна копия у всех существ, чтобы импорт не разъехался.</remarks>
    public static class CreatureArtAssets
    {
        /// <remarks>Без аватара и аниматора: с ними на объекте появится <c>Animator</c> и будет спорить с процедурным слоем за кости.</remarks>
        public static void ImportRigModel(string path, string generator)
        {
            AssetDatabase.ImportAsset(path);

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;

            if (importer == null)
                throw new InvalidOperationException("Нет арматуры " + path + ": сначала " + generator + ".");

            importer.animationType = ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.bakeAxisConversion = false;
            importer.useFileScale = true;
            importer.SaveAndReimport();
        }

        /// <summary>Сохраняет арматуру как префаб с равным масштабом по осям: пропорции задают кости, масштаб — только размер.</summary>
        /// <remarks>Временный экземпляр живёт в своей сцене предпросмотра: открытая сцена не меняется.</remarks>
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

        /// <summary>Записывает меш в ассет, сохраняя GUID прежнего: ссылки видов на часть не рвутся.</summary>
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
            // CopySerialized не обновляет уже загруженную в видеокарту геометрию: без перезагрузки редактор рисует старый меш.
            Resources.UnloadAsset(saved);

            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }
    }
}
