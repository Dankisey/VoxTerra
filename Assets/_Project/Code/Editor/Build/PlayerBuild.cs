using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace _Project.Code.Editor.Build
{
    /// <summary>Сборка Windows-билда одной командой из терминала.</summary>
    /// <remarks>
    /// Нужна затем, что почти всё в этом проекте проверяется двумя процессами: хост в
    /// редакторе, второй участник билдом. Без такой точки входа билд собирается только
    /// руками через окно Build Settings, и агент не может отдать проверку готовой.
    ///
    /// Список сцен берётся из Build Settings, а не задаётся здесь: иначе он разъедется
    /// с тем, что открывает редактор.
    /// </remarks>
    public static class PlayerBuild
    {
        private const string OUTPUT_PATH = "Builds/CubePG.exe";

        [MenuItem("_Project/Build Windows Player")]
        public static void BuildWindows()
        {
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = ScenePaths(),
                locationPathName = OUTPUT_PATH,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[PlayerBuild] succeeded: {report.summary.totalSize} bytes at {OUTPUT_PATH}");

                return;
            }

            throw new Exception($"[PlayerBuild] failed with {report.summary.result}");
        }

        private static string[] ScenePaths()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            string[] paths = new string[scenes.Length];

            for (int index = 0; index < scenes.Length; index++)
                paths[index] = scenes[index].path;

            return paths;
        }
    }
}
