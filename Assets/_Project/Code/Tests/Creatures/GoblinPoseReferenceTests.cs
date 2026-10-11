using System.Collections.Generic;
using System.IO;
using _Project.Code.Tests.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Creatures
{
    /// <summary>Кадр гоблина повторяет записанные эталоны поз.</summary>
    /// <remarks>Эталон перезаписывают только пунктом меню и только при намеренной смене вида.</remarks>
    [TestFixture]
    public sealed class GoblinPoseReferenceTests
    {
        private const string REFERENCE_FOLDER = "Assets/_Project/Code/Tests/Creatures/PoseReferences";
        private const string REFERENCE_EXTENSION = ".txt";

        private static IEnumerable<string> ScenarioNames => GoblinPoseScenarios.Names;

        [TestCaseSource(nameof(ScenarioNames))]
        public void Scenario_MatchesTheRecordedPose(string scenario)
        {
            string path = ReferencePathOf(scenario);
            Assert.That(File.Exists(path), Is.True, $"нет эталона {path}: запиши его пунктом меню");

            HumanoidPoseRecording expected = HumanoidPoseRecording.Parse(File.ReadAllText(path));
            HumanoidPoseRecording actual = GoblinPoseScenarios.Record(scenario);
            string difference = actual.FirstDifferenceFrom(expected);

            Assert.That(difference, Is.Null, difference);
        }

        [MenuItem("CubePG/Poses/Record Goblin Pose References")]
        public static void RecordAll()
        {
            Directory.CreateDirectory(REFERENCE_FOLDER);

            foreach (string scenario in GoblinPoseScenarios.Names)
            {
                HumanoidPoseRecording recording = GoblinPoseScenarios.Record(scenario);
                File.WriteAllText(ReferencePathOf(scenario), recording.ToText());
                Debug.Log($"Эталон позы гоблина «{scenario}»: {recording.FrameCount} кадров");
            }

            AssetDatabase.Refresh();
        }

        private static string ReferencePathOf(string scenario)
        {
            return Path.Combine(REFERENCE_FOLDER, scenario + REFERENCE_EXTENSION);
        }
    }
}
