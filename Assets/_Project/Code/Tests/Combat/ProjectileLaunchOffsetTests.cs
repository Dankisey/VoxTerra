using _Project.Code.Client.Presentation.Combat;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileLaunchOffsetTests
    {
        private const float TOLERANCE = 0.0001f;
        private const float CATCH_UP_SECONDS = 0.18f;
        private const float SMALL_STEP_SECONDS = 0.001f;
        private const float VELOCITY_TOLERANCE = 0.01f;

        private static readonly Vector3 _handBehindTheArc = new Vector3(0.3f, -0.2f, -5f);

        [Test]
        public void LaunchOffset_StartsAtTheVisibleOrigin()
        {
            ProjectileLaunchOffset offset = new ProjectileLaunchOffset(_handBehindTheArc, CATCH_UP_SECONDS);

            AssertNear(_handBehindTheArc, offset.At(0f));
        }

        [Test]
        public void LaunchOffset_IsGoneOnceCaughtUp()
        {
            ProjectileLaunchOffset offset = new ProjectileLaunchOffset(_handBehindTheArc, CATCH_UP_SECONDS);

            AssertNear(Vector3.zero, offset.At(CATCH_UP_SECONDS));
            AssertNear(Vector3.zero, offset.At(CATCH_UP_SECONDS * 3f));
            AssertNear(Vector3.zero, offset.VelocityAt(CATCH_UP_SECONDS));
        }

        [Test]
        public void LaunchOffset_ShrinksFastestInTheFirstFrames()
        {
            ProjectileLaunchOffset offset = new ProjectileLaunchOffset(_handBehindTheArc, CATCH_UP_SECONDS);
            float quarter = CATCH_UP_SECONDS * 0.25f;

            float firstQuarter = (offset.At(0f) - offset.At(quarter)).magnitude;
            float lastQuarter = (offset.At(CATCH_UP_SECONDS - quarter) - offset.At(CATCH_UP_SECONDS)).magnitude;

            Assert.Greater(firstQuarter, lastQuarter * 2f, "снаряд должен догонять дугу в первые кадры, а не в конце");
        }

        [Test]
        public void LaunchOffset_VelocityMatchesHowTheOffsetChanges()
        {
            ProjectileLaunchOffset offset = new ProjectileLaunchOffset(_handBehindTheArc, CATCH_UP_SECONDS);
            float moment = CATCH_UP_SECONDS * 0.4f;

            Vector3 change = offset.At(moment + SMALL_STEP_SECONDS) - offset.At(moment - SMALL_STEP_SECONDS);
            Vector3 measuredVelocity = change / (SMALL_STEP_SECONDS * 2f);

            AssertNear(measuredVelocity, offset.VelocityAt(moment), VELOCITY_TOLERANCE);
        }

        [Test]
        public void NoLaunchOffset_DrawsTheProjectileOnTheArc()
        {
            ProjectileLaunchOffset offset = ProjectileLaunchOffset.None;

            AssertNear(Vector3.zero, offset.At(0f));
            AssertNear(Vector3.zero, offset.VelocityAt(0f));
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = TOLERANCE)
        {
            float distance = (expected - actual).magnitude;

            Assert.LessOrEqual(distance, tolerance, $"ожидалось {expected}, получено {actual}");
        }
    }
}
