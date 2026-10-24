using _Project.Code.Editor.Poses.Preview;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class StrikeHipsTurnTests
    {
        private const string KATANA_COMBO = "KatanaCombo";
        private const string HIPS_BONE = "Hips";

        private const float MAX_TRACK_TURN_DEGREES = 35f;

        private const float RESTED_TURN_DEGREES = 1f;
        private readonly HumanoidPoseScenarios _humanoidPoseScenarios;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StrikeHipsTurnTests()
        {
            _humanoidPoseScenarios = _testComposition.Get<HumanoidPoseScenarios>();
        }

        [Test]
        public void KatanaCombo_HipsTurnStaysWithinTheTrack_AndComesBackAfterward()
        {
            HipsTurnWatcher watcher = new HipsTurnWatcher();
            _humanoidPoseScenarios.Play(KATANA_COMBO, watcher);

            Assert.That(watcher.LargestTurnDegrees, Is.LessThan(MAX_TRACK_TURN_DEGREES), "pelvis turned beyond track");
            Assert.That(Mathf.Abs(watcher.LastTurnDegrees), Is.LessThan(RESTED_TURN_DEGREES), "pelvis did not return after combo");
        }

        private sealed class HipsTurnWatcher : IPoseFrameWatcher
        {
            private bool _hasStart;
            private Vector3 _startForward;

            public float LargestTurnDegrees { get; private set; }

            public float LastTurnDegrees { get; private set; }

            public void CaptureIfDue(int frame, Transform root)
            {
                Transform hips = FindDeep(root, HIPS_BONE);
                Vector3 forward = Vector3.ProjectOnPlane(hips.parent.InverseTransformDirection(hips.forward), Vector3.up);

                if (_hasStart == false)
                {
                    _startForward = forward;
                    _hasStart = true;
                }

                LastTurnDegrees = Vector3.SignedAngle(_startForward, forward, Vector3.up);
                LargestTurnDegrees = Mathf.Max(LargestTurnDegrees, Mathf.Abs(LastTurnDegrees));
            }

            private Transform FindDeep(Transform parent, string name)
            {
                foreach (Transform child in parent)
                {
                    if (child.name == name)
                        return child;

                    Transform found = FindDeep(child, name);

                    if (found != null)
                        return found;
                }

                return null;
            }
        }
    }
}
