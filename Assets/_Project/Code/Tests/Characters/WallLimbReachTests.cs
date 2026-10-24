using _Project.Code.Client.Presentation.Characters.Climb;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WallLimbReachTests
    {
        private const float REACH = 0.6f;
        private const float TOLERANCE = 0.0001f;

        private readonly float3 _toWall = new float3(0f, 0f, 1f);
        private readonly WallLimbReach _wallLimbReach;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public WallLimbReachTests()
        {
            _wallLimbReach = _testComposition.Get<WallLimbReach>();
        }

        [Test]
        public void JointFarBehindTheTargetPlane_StaysFiniteAndWithinReach()
        {
            float3 joint = new float3(0f, 1f, 1.5f);
            float3 target = new float3(0.2f, 1.8f, 0.4f);

            float3 limited = _wallLimbReach.OnWallWithinReach(target, joint, REACH, _toWall);

            Assert.That(math.all(math.isfinite(limited)), Is.True, $"got {limited}");
            Assert.That(math.distance(limited, joint), Is.LessThanOrEqualTo(REACH + TOLERANCE));
        }

        [Test]
        public void TargetOutOfReachAlongTheWall_StaysOnTheWallPlane()
        {
            float3 joint = new float3(0f, 1f, 0f);
            float3 target = new float3(0f, 2f, 0.3f);

            float3 limited = _wallLimbReach.OnWallWithinReach(target, joint, REACH, _toWall);

            Assert.That(limited.z, Is.EqualTo(target.z).Within(TOLERANCE), "limb stays on wall");
            Assert.That(math.distance(limited, joint), Is.EqualTo(REACH).Within(TOLERANCE));
        }
    }
}
