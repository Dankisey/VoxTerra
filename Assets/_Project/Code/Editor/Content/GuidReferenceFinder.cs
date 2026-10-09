using System.Collections.Generic;
using System.IO;

namespace _Project.Code.Editor.Content
{
    /// <summary>Находит файлы проекта, которые ссылаются на ассет по его GUID.</summary>
    /// <remarks>
    /// Unity хранит ссылку на ассет как его GUID в тексте сцены, префаба или другого ассета.
    /// Поиск идёт по тексту файлов, поэтому находит и ссылки из незагруженных ассетов.
    /// Статика: чистое чтение файлов, состояния нет.
    /// </remarks>
    public static class GuidReferenceFinder
    {
        private const string SEARCH_ROOT = "Assets/_Project";

        private static readonly string[] _textAssetPatterns = { "*.asset", "*.prefab", "*.unity", "*.mat" };

        public static List<string> FilesReferencing(string guid)
        {
            List<string> files = new List<string>();

            foreach (string pattern in _textAssetPatterns)
            {
                foreach (string file in Directory.GetFiles(SEARCH_ROOT, pattern, SearchOption.AllDirectories))
                {
                    if (File.ReadAllText(file).Contains(guid))
                        files.Add(file.Replace('\\', '/'));
                }
            }

            return files;
        }
    }
}
