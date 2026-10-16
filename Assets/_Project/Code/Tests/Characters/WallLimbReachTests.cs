using _Project.Code.Client.Presentation.Characters.Climb;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WallLimbReachTests
    {
        private const float REACH = 0.6f;
        private const float TOLERANCE = 0.0001f;

        private static readonly float3 ToWall = new float3(0f, 0f, 1f);

        [Test]
        public void JointFarBehindTheTargetPlane_StaysFiniteAndWithinReach()
        {
            float3 joint = new float3(0f, 1f, 1.5f);
            float3 target = new float3(0.2f, 1.8f, 0.4f);

            float3 limited = WallLimbReach.OnWallWithinReach(target, joint, REACH, ToWall);

            Assert.That(math.all(math.isfinite(limited)), Is.True, $"получено {limited}");
            Assert.That(math.distance(limited, joint), Is.LessThanOrEqualTo(REACH + TOLERANCE));
        }

        [Test]
        public void TargetOutOfReachAlongTheWall_StaysOnTheWallPlane()
        {
            float3 joint = new float3(0f, 1f, 0f);
            float3 target = new float3(0f, 2f, 0.3f);

            float3 limited = WallLimbReach.OnWallWithinReach(target, joint, REACH, ToWall);

            Assert.That(limited.z, Is.EqualTo(target.z).Within(TOLERANCE), "конечность не отрывается от стены");
            Assert.That(math.distance(limited, joint), Is.EqualTo(REACH).Within(TOLERANCE));
        }
    }
}
