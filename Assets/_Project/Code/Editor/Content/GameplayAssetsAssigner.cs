using System;
using System.Reflection;
using _Project.Code.EntryPoint.Content;
using UnityEditor;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    public sealed class GameplayAssetsAssigner : IDisposable
    {
        private readonly SerializedObject _assets;

        public GameplayAssetsAssigner(SerializedObject assets)
        {
            if (assets.targetObject is GameplayAssets == false)
                throw new ArgumentException("GameplayAssets is required.", nameof(assets));

            _assets = assets;
        }

        public void Assign(params (string FieldName, Object Asset)[] references)
        {
            _assets.Update();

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

        internal void RequireField(string fieldName)
        {
            SerializedProperty field = _assets.FindProperty(fieldName);
            bool isReference = field != null && field.propertyType == SerializedPropertyType.ObjectReference;

            if (isReference == false)
                throw new InvalidOperationException($"GameplayAssets has no asset reference field {fieldName}.");
        }
    }
}
