using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    /// <summary>Загрузка и создание ассетов для команд-генераторов контента.</summary>
    /// <remarks>
    /// Генератор сначала проверяет все внешние зависимости, а потом пишет: отсутствующая зависимость —
    /// исключение с путём и подсказкой, что собрать раньше, а не наполовину записанный контент.
    /// Статика: обёртка над глобальным AssetDatabase, состояния нет.
    /// </remarks>
    public static class ContentAssetStore
    {
        private const char PATH_SEPARATOR = '/';

        /// <param name="hint">Что это за ассет или какой командой его собрать.</param>
        public static T LoadRequired<T>(string path, string hint) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset == null)
                throw new InvalidOperationException("Нет ассета " + path + ": " + hint + ".");

            return asset;
        }

        /// <remarks>Существующий ассет возвращается как есть: его GUID и авторские значения сохраняются.</remarks>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset != null)
                return asset;

            EnsureFolder(path.Substring(0, path.LastIndexOf(PATH_SEPARATOR)));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);

            return asset;
        }

        /// <summary>Копия ассета по новому пути: свои настройки вида, начатые с общих.</summary>
        public static T CopyOf<T>(T source, string path) where T : Object
        {
            if (AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path) == false)
                throw new InvalidOperationException("Не удалось скопировать " + source.name + " в " + path + ".");

            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int lastSlash = path.LastIndexOf(PATH_SEPARATOR);
            string parent = path.Substring(0, lastSlash);
            string name = path.Substring(lastSlash + 1);

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
