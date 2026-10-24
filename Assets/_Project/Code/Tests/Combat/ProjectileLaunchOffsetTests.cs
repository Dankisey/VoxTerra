using _Project.Code.Client.Presentation.Combat.Projectiles;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileLaunchOffsetTests
    {
        private const float TOLERANCE = 0.0001f;
        private const float CATCH_UP_SECONDS = 0.18f;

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
        }

        [Test]
        public void LaunchOffset_ShrinksFastestInTheFirstFrames()
        {
            ProjectileLaunchOffset offset = new ProjectileLaunchOffset(_handBehindTheArc, CATCH_UP_SECONDS);
            float quarter = CATCH_UP_SECONDS * 0.25f;

            float firstQuarter = (offset.At(0f) - offset.At(quarter)).magnitude;
            float lastQuarter = (offset.At(CATCH_UP_SECONDS - quarter) - offset.At(CATCH_UP_SECONDS)).magnitude;

            Assert.Greater(firstQuarter, lastQuarter * 2f, "Projectile must catch up with the arc in the first frames rather than at the end");
        }

        [Test]
        public void NoLaunchOffset_DrawsTheProjectileOnTheArc()
        {
            ProjectileLaunchOffset offset = ProjectileLaunchOffset.None;

            AssertNear(Vector3.zero, offset.At(0f));
        }

        private static void AssertNear(Vector3 expected, Vector3 actual)
        {
            float distance = (expected - actual).magnitude;

            Assert.LessOrEqual(distance, TOLERANCE, $"Expected {expected}, got {actual}");
        }
    }
}
