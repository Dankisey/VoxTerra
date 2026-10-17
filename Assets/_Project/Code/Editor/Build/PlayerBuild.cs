using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

namespace _Project.Code.Editor.Build
{
    /// <summary>Отдельные Windows-сборки игры и выделенного сервера.</summary>
    /// <remarks>Статические точки входа нужны меню Unity. Используются включённые сцены Build Settings.</remarks>
    public static class PlayerBuild
    {
        private const string PLAYER_OUTPUT_PATH = "Builds/CubePG.exe";
        private const string SERVER_OUTPUT_PATH = "Builds/Server/CubePGServer.exe";

        [MenuItem("_Project/Build Windows Player")]
        public static void BuildWindows()
        {
            Build(PLAYER_OUTPUT_PATH, StandaloneBuildSubtarget.Player);
        }

        [MenuItem("_Project/Build Windows Dedicated Server")]
        public static void BuildWindowsServer()
        {
            Build(SERVER_OUTPUT_PATH, StandaloneBuildSubtarget.Server);
        }

        /// <remarks>
        /// Сборка сервера переключает редактор на подцель Server, и он остаётся с UNITY_SERVER: в Play mode
        /// клиентский инсталлер не ставится и игра не стартует. Поэтому прежняя подцель возвращается всегда.
        /// </remarks>
        private static void Build(string outputPath, StandaloneBuildSubtarget subtarget)
        {
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = ScenePaths(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)subtarget,
                options = BuildOptions.Development
            };

            StandaloneBuildSubtarget editorSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
            BuildSummary summary;

            try
            {
                summary = BuildPipeline.BuildPlayer(options).summary;
            }
            finally
            {
                RestoreSubtarget(editorSubtarget);
            }

            if (summary.result != BuildResult.Succeeded)
            {
                string failureMessage = $"[PlayerBuild] failed with {summary.result}";
                throw new Exception(failureMessage);
            }

            string successMessage = $"[PlayerBuild] succeeded: {summary.totalSize} bytes at {outputPath}";
            Debug.Log(successMessage);
        }

        /// <remarks>Сама подцель скрипты не пересобирает: без запроса редактор оставался бы со старыми определениями.</remarks>
        private static void RestoreSubtarget(StandaloneBuildSubtarget subtarget)
        {
            if (EditorUserBuildSettings.standaloneBuildSubtarget == subtarget)
                return;

            EditorUserBuildSettings.standaloneBuildSubtarget = subtarget;
            CompilationPipeline.RequestScriptCompilation();
        }

        private static string[] ScenePaths()
        {
            List<string> paths = new List<string>();

            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                    paths.Add(scene.path);
            }

            return paths.ToArray();
        }
    }
}
