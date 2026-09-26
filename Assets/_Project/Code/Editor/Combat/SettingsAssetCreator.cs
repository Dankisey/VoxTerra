using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    public static class SettingsAssetCreator
    {
        private const string SETTINGS_DIRECTORY = "Assets/_Project/Settings";

        public static T LoadOrCreate<T>(string folderName, string fileName) where T : ScriptableObject
        {
            string folder = SETTINGS_DIRECTORY + "/" + folderName;
            string path = folder + "/" + fileName;

            if (AssetDatabase.IsValidFolder(folder) == false)
                AssetDatabase.CreateFolder(SETTINGS_DIRECTORY, folderName);

            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);

            return asset;
        }
    }
}
