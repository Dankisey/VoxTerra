using System;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    public static class GeneratedAssetLabel
    {
        public const string LABEL = "CubePGGenerated";

        public static bool IsOn(Object asset)
        {
            return AssetDatabase.GetLabels(asset).Contains(LABEL);
        }

        public static void PutOn(Object asset)
        {
            string[] labels = AssetDatabase.GetLabels(asset);

            if (labels.Contains(LABEL))
                return;

            string[] withGenerated = labels.Append(LABEL).ToArray();
            AssetDatabase.SetLabels(asset, withGenerated);
        }

        public static bool IsOn(string path)
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);

            if (asset == null)
                throw new ArgumentException("No asset at " + path, nameof(path));

            return IsOn(asset);
        }
    }
}
