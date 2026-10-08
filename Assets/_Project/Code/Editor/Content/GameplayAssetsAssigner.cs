using System;
using System.Reflection;
using _Project.Code.EntryPoint.Content;
using UnityEditor;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    /// <summary>Назначает ссылки корню контента после проверки всего набора полей.</summary>
    public sealed class GameplayAssetsAssigner : IDisposable
    {
        private readonly SerializedObject _assets;

        public GameplayAssetsAssigner(SerializedObject assets)
        {
            if (assets.targetObject is GameplayAssets == false)
                throw new ArgumentException("GameplayAssets is required.", nameof(assets));

            _assets = assets;
        }

        /// <remarks>Статический вход для команд Unity MenuItem и batch executeMethod.</remarks>
        public static GameplayAssetsAssigner LoadRequired(params string[] fieldNames)
        {
            ContentAuthoringGuard.RequireEditMode();
            GameplayAssets assets = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);

            if (assets == null)
                throw new InvalidOperationException("GameplayAssets is missing. Run CubePG > Content > Configure Addressables first.");

            AddressablesContentMenu.RequireConfiguredContent();
            GameplayAssetsAssigner assigner = new GameplayAssetsAssigner(new SerializedObject(assets));

            try
            {
                foreach (string fieldName in fieldNames)
                    assigner.RequireField(fieldName);

                return assigner;
            }
            catch
            {
                assigner.Dispose();
                throw;
            }
        }

        public void Assign(params (string FieldName, Object Asset)[] references)
        {
            _assets.Update();

            // Сначала проверяется весь набор: опечатка в последнем поле не оставит первые назначенными.
            foreach ((string fieldName, Object asset) in references)
            {
                RequireField(fieldName);
                FieldInfo field = typeof(GameplayAssets).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                bool hasCompatibleAsset = asset != null && field != null && field.FieldType.IsInstanceOfType(asset);

                if (hasCompatibleAsset == false)
                    throw new InvalidOperationException($"Incompatible asset for GameplayAssets.{fieldName}.");
            }

            foreach ((string fieldName, Object asset) in references)
                _assets.FindProperty(fieldName).objectReferenceValue = asset;

            bool changed = _assets.ApplyModifiedProperties();
            bool shouldSave = changed && EditorUtility.IsPersistent(_assets.targetObject);

            if (shouldSave)
                AssetDatabase.SaveAssetIfDirty(_assets.targetObject);
        }

        public void Dispose()
        {
            _assets.Dispose();
        }

        private void RequireField(string fieldName)
        {
            SerializedProperty field = _assets.FindProperty(fieldName);
            bool isReference = field != null && field.propertyType == SerializedPropertyType.ObjectReference;

            if (isReference == false)
                throw new InvalidOperationException($"GameplayAssets has no asset reference field {fieldName}.");
        }
    }
}
