using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace _Project.Code.Editor.Build
{
    /// <summary>Windows-билд одной командой: второй участник проверки запускается билдом.</summary>
    /// <remarks>Сцены берутся из Build Settings, чтобы не разъехаться с редактором.</remarks>
    public static class PlayerBuild
    {
        private const string OUTPUT_PATH = "Builds/CubePG.exe";

        [MenuItem("_Project/Build Windows Player")]
        public static void BuildWindows()
        {
            BuildPlayerOptions options = new()
            {
                scenes = ScenePaths(),
                locationPathName = OUTPUT_PATH,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;

            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"[PlayerBuild] failed with {summary.result}");

            Debug.Log($"[PlayerBuild] succeeded: {summary.totalSize} bytes at {OUTPUT_PATH}");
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
