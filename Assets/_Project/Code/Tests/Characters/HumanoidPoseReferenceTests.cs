using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HumanoidPoseReferenceTests
    {
        private const string REFERENCE_FOLDER = "Assets/_Project/Code/Tests/Characters/PoseReferences";
        private const string REFERENCE_EXTENSION = ".txt";

        private readonly HumanoidPoseScenarios _humanoidPoseScenarios;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public HumanoidPoseReferenceTests()
        {
            _humanoidPoseScenarios = _testComposition.Get<HumanoidPoseScenarios>();
        }

        private static IEnumerable<string> ScenarioNames => new AuthoringComposition().Get<HumanoidPoseScenarios>().Names;

        [TestCaseSource(nameof(ScenarioNames))]
        public void Scenario_MatchesTheRecordedPose(string scenario)
        {
            string path = ReferencePathOf(scenario);
            Assert.That(File.Exists(path), Is.True, $"missing reference {path}: record it using the menu");

            HumanoidPoseRecording expected = new HumanoidPoseRecording(File.ReadAllText(path));
            HumanoidPoseRecording actual = _humanoidPoseScenarios.Record(scenario);
            string difference = actual.FirstDifferenceFrom(expected);

            Assert.That(difference, Is.Null, difference);
        }

        [MenuItem("VoxTerra/Poses/Record Humanoid Pose References")]
        public static void RecordAll()
        {
            new HumanoidPoseReferenceTests().RecordAllCore();
        }

        private string ReferencePathOf(string scenario)
        {
            return Path.Combine(REFERENCE_FOLDER, scenario + REFERENCE_EXTENSION);
        }

        private void RecordAllCore()
        {
            Directory.CreateDirectory(REFERENCE_FOLDER);

            foreach (string scenario in new AuthoringComposition().Get<HumanoidPoseScenarios>().Names)
            {
                HumanoidPoseRecording recording = new AuthoringComposition().Get<HumanoidPoseScenarios>().Record(scenario);
                File.WriteAllText(ReferencePathOf(scenario), recording.ToText());
                Debug.Log($"Pose reference «{scenario}»: {recording.FrameCount} frames");
            }

            AssetDatabase.Refresh();
        }
    }
    }
