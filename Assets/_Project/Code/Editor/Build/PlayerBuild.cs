using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

namespace _Project.Code.Editor.Build
{
    public sealed class PlayerBuild
    {
        private const string PLAYER_OUTPUT_PATH = "Builds/VoxTerra.exe";
        private const string SERVER_OUTPUT_PATH = "Builds/Server/VoxTerraServer.exe";
        private const string RELEASE_FOLDER = "ReleaseBuilds/VoxTerra";
        private const string RELEASE_OUTPUT_PATH = RELEASE_FOLDER + "/VoxTerra.exe";

        [MenuItem("_Project/Build Windows Player")]
        public static void BuildWindows()
        {
            new PlayerBuild().RunBuildWindows();
        }

        [MenuItem("_Project/Build Windows Release")]
        public static void BuildWindowsRelease()
        {
            new PlayerBuild().RunBuildWindowsRelease();
        }

        [MenuItem("_Project/Build Windows Dedicated Server")]
        public static void BuildWindowsServer()
        {
            new PlayerBuild().RunBuildWindowsServer();
        }

        public void RunBuildWindows()
        {
            Build(PLAYER_OUTPUT_PATH, StandaloneBuildSubtarget.Player, BuildOptions.Development);
        }

        // A release for other players starts from an empty folder, so no logs or files of an older build remain.
        public void RunBuildWindowsRelease()
        {
            if (Directory.Exists(RELEASE_FOLDER))
                Directory.Delete(RELEASE_FOLDER, recursive: true);

            Build(RELEASE_OUTPUT_PATH, StandaloneBuildSubtarget.Player, BuildOptions.None);
        }

        public void RunBuildWindowsServer()
        {
            Build(SERVER_OUTPUT_PATH, StandaloneBuildSubtarget.Server, BuildOptions.Development);
        }

        private void Build(string outputPath, StandaloneBuildSubtarget subtarget, BuildOptions buildOptions)
        {
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = ScenePaths(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                subtarget = (int)subtarget,
                options = buildOptions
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

        // Changing the subtarget does not recompile scripts automatically.
        private void RestoreSubtarget(StandaloneBuildSubtarget subtarget)
        {
            if (EditorUserBuildSettings.standaloneBuildSubtarget == subtarget)
                return;

            EditorUserBuildSettings.standaloneBuildSubtarget = subtarget;
            CompilationPipeline.RequestScriptCompilation();
        }

        private string[] ScenePaths()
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
