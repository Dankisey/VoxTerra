using System;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    /// <summary>Метка Unity на ассете, который создала команда-генератор, а не человек.</summary>
    /// <remarks>
    /// Генератор вправе удалить только свой ассет: файл без метки мог создать кто-то руками, и
    /// молча стереть его — потерять работу. Метка хранится в .meta и едет через git вместе с ассетом.
    /// Статика: это обёртка над глобальным AssetDatabase, состояния у неё нет.
    /// </remarks>
    public static class GeneratedAssetLabel
    {
        public const string LABEL = "CubePGGenerated";

        public static bool IsOn(Object asset)
        {
            return AssetDatabase.GetLabels(asset).Contains(LABEL);
        }

        /// <remarks>Чужие метки ассета сохраняются.</remarks>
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
