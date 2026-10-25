using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace _Project.Code.Editor.UI.Fonts
{
    // Overwrites an existing asset in place so its GUID, and every reference to it, stays the same.
    public sealed class FontAssetFile
    {
        public void Save(FontAsset font, string path)
        {
            FontAsset existing = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            bool hasExisting = existing != null;

            if (hasExisting == false)
            {
                AssetDatabase.CreateAsset(font, path);
                AddUnsavedParts(font, font);

                return;
            }

            RemoveSubAssets(path);
            EditorUtility.CopySerialized(font, existing);
            AddUnsavedParts(font, existing);
            EditorUtility.SetDirty(existing);
            DestroyBuiltCopy(font);
        }

        // A font asset destroys its atlas and material with itself; those now belong to the saved asset.
        private void DestroyBuiltCopy(FontAsset font)
        {
            font.atlasTextures = new Texture2D[0];
            font.material = null;
            Object.DestroyImmediate(font);
        }

        private void AddUnsavedParts(FontAsset source, FontAsset target)
        {
            AddIfUnsaved(source.material, target);

            foreach (Texture2D atlas in source.atlasTextures)
                AddIfUnsaved(atlas, target);
        }

        private void AddIfUnsaved(Object part, FontAsset target)
        {
            bool isUnsaved = part != null && EditorUtility.IsPersistent(part) == false;

            if (isUnsaved)
                AssetDatabase.AddObjectToAsset(part, target);
        }

        private void RemoveSubAssets(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (AssetDatabase.IsSubAsset(asset))
                    Object.DestroyImmediate(asset, true);
            }
        }
    }
}
