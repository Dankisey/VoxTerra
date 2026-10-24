using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HumanoidPoseReferenceTests
    {
        private const string REFERENCE_FOLDER = "Assets/_Project/Code/Tests/Characters/PoseReferences";
        private const string REFERENCE_EXTENSION = ".txt";

        private static IEnumerable<string> ScenarioNames => HumanoidPoseScenarios.Names;

        [TestCaseSource(nameof(ScenarioNames))]
        public void Scenario_MatchesTheRecordedPose(string scenario)
        {
            string path = ReferencePathOf(scenario);
            Assert.That(File.Exists(path), Is.True, $"missing reference {path}: record it using the menu");

            HumanoidPoseRecording expected = HumanoidPoseRecording.Parse(File.ReadAllText(path));
            HumanoidPoseRecording actual = HumanoidPoseScenarios.Record(scenario);
            string difference = actual.FirstDifferenceFrom(expected);

            Assert.That(difference, Is.Null, difference);
        }

        [MenuItem("VoxTerra/Poses/Record Humanoid Pose References")]
        public static void RecordAll()
        {
            Directory.CreateDirectory(REFERENCE_FOLDER);

            foreach (string scenario in HumanoidPoseScenarios.Names)
            {
                HumanoidPoseRecording recording = HumanoidPoseScenarios.Record(scenario);
                File.WriteAllText(ReferencePathOf(scenario), recording.ToText());
                Debug.Log($"Pose reference «{scenario}»: {recording.FrameCount} frames");
            }

            AssetDatabase.Refresh();
        }

        private static string ReferencePathOf(string scenario)
        {
            return Path.Combine(REFERENCE_FOLDER, scenario + REFERENCE_EXTENSION);
        }
    }
}
