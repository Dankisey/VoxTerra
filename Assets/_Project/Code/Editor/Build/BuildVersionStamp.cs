using System;
using System.Diagnostics;
using System.IO;
using _Project.Code.Shared.Net.Session;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace _Project.Code.Editor.Build
{
    // Editor Play and a build made from the same commit must report the same version, or they refuse each other.
    [InitializeOnLoad]
    public sealed class BuildVersionStamp : IPreprocessBuildWithReport
    {
        public const string STAMP_PATH = "Assets/_Project/Resources/" + BuildVersionReader.RESOURCE_NAME + ".txt";

        private const string GIT = "git";
        private const string GIT_ARGUMENTS = "rev-parse --short HEAD";
        private const string VERSION_SEPARATOR = "+";
        private const int GIT_TIMEOUT_MILLISECONDS = 5000;

        static BuildVersionStamp()
        {
            new BuildVersionStamp().Write();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Write();
        }

        public void Write()
        {
            string version = CurrentVersion();
            bool isUnchanged = File.Exists(STAMP_PATH) && File.ReadAllText(STAMP_PATH) == version;

            if (isUnchanged)
                return;

            File.WriteAllText(STAMP_PATH, version);
            AssetDatabase.ImportAsset(STAMP_PATH, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                new BuildVersionStamp().Write();
        }

        private string CurrentVersion()
        {
            string commit = ShortCommit();

            return commit.Length > 0 ? Application.version + VERSION_SEPARATOR + commit : Application.version;
        }

        private string ShortCommit()
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo(GIT, GIT_ARGUMENTS)
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Directory.GetCurrentDirectory()
                };

                using (Process git = Process.Start(start))
                {
                    string output = git.StandardOutput.ReadToEnd().Trim();
                    bool hasExited = git.WaitForExit(GIT_TIMEOUT_MILLISECONDS);

                    return hasExited && git.ExitCode == 0 ? output : string.Empty;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[BuildVersion] git is unavailable, the version has no commit: " + exception.Message);

                return string.Empty;
            }
        }
    }
}
