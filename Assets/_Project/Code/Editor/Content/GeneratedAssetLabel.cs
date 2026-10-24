using System;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    public static class GeneratedAssetLabel
    {
        public const string LABEL = "VoxTerraGenerated";

        public static bool IsAppliedTo(Object asset)
        {
            return AssetDatabase.GetLabels(asset).Contains(LABEL);
        }

        public static void ApplyTo(Object asset)
        {
            string[] labels = AssetDatabase.GetLabels(asset);

            if (labels.Contains(LABEL))
                return;

            string[] withGenerated = labels.Append(LABEL).ToArray();
            AssetDatabase.SetLabels(asset, withGenerated);
        }

        public static bool IsAppliedTo(string path)
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);

            if (asset == null)
                throw new ArgumentException("No asset at " + path, nameof(path));

            return IsAppliedTo(asset);
        }
    }
}
