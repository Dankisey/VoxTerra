using System.Collections.Generic;
using System.IO;
using _Project.Code.Tests.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class GoblinPoseReferenceTests
    {
        private const string REFERENCE_FOLDER = "Assets/_Project/Code/Tests/Creatures/PoseReferences";
        private const string REFERENCE_EXTENSION = ".txt";

        private readonly GoblinPoseScenarios _goblinPoseScenarios;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GoblinPoseReferenceTests()
        {
            _goblinPoseScenarios = _testComposition.Get<GoblinPoseScenarios>();
        }

        private static IEnumerable<string> ScenarioNames => new AuthoringComposition().Get<GoblinPoseScenarios>().Names;

        [TestCaseSource(nameof(ScenarioNames))]
        public void Scenario_MatchesTheRecordedPose(string scenario)
        {
            string path = ReferencePathOf(scenario);
            Assert.That(File.Exists(path), Is.True, $"missing reference {path}: record it using the menu");

            HumanoidPoseRecording expected = new HumanoidPoseRecording(File.ReadAllText(path));
            HumanoidPoseRecording actual = _goblinPoseScenarios.Record(scenario);
            string difference = actual.FirstDifferenceFrom(expected);

            Assert.That(difference, Is.Null, difference);
        }

        [MenuItem("VoxTerra/Poses/Record Goblin Pose References")]
        public static void RecordAll()
        {
            new GoblinPoseReferenceTests().RecordAllCore();
        }

        private string ReferencePathOf(string scenario)
        {
            return Path.Combine(REFERENCE_FOLDER, scenario + REFERENCE_EXTENSION);
        }

        private void RecordAllCore()
        {
            Directory.CreateDirectory(REFERENCE_FOLDER);

            foreach (string scenario in new AuthoringComposition().Get<GoblinPoseScenarios>().Names)
            {
                HumanoidPoseRecording recording = new AuthoringComposition().Get<GoblinPoseScenarios>().Record(scenario);
                File.WriteAllText(ReferencePathOf(scenario), recording.ToText());
                Debug.Log($"Goblin pose reference «{scenario}»: {recording.FrameCount} frames");
            }

            AssetDatabase.Refresh();
        }
    }
    }
