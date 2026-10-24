using System.Collections.Generic;
using System.IO;

namespace _Project.Code.Editor.Content
{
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
