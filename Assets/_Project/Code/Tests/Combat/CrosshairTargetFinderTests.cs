using System.Collections.Generic;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Что клиент кладёт в команду как точку под перекрестием.</summary>
    [TestFixture]
    public sealed class CrosshairTargetFinderTests
    {
        private const float RADIUS = 0.4f;
        private const float HEIGHT = 1.9375f;
        private const float RANGE = 64f;
        private const float TOLERANCE = 0.0001f;

        private static readonly CombatAimRay _forwardRay = new CombatAimRay(new float3(0.5f, 1.5f, 0f), new float3(0f, 0f, 1f));

        [Test]
        public void Crosshair_StopsAtTheNearestVisibleCharacter_AndNamesIt()
        {
            List<VisibleCharacter> characters = new List<VisibleCharacter>
            {
                Standing(7u, new float3(0.5f, 0f, 10f)),
                Standing(3u, new float3(0.5f, 0f, 5f))
            };

            CrosshairAim aim = CrosshairTargetFinder.Find(new TestWorld(), _forwardRay, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(3u));
            Assert.That(aim.Point.z, Is.EqualTo(5f - RADIUS).Within(TOLERANCE));
        }

        [Test]
        public void Crosshair_BlockInFrontOfACharacter_HidesIt()
        {
            List<VisibleCharacter> characters = new List<VisibleCharacter>
            {
                Standing(3u, new float3(0.5f, 0f, 5f))
            };

            CrosshairAim aim = CrosshairTargetFinder.Find(new TestWorld(new int3(0, 1, 3)), _forwardRay, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
            Assert.That(aim.Point.z, Is.EqualTo(3f).Within(TOLERANCE));
        }

        [Test]
        public void Crosshair_WithNothingAhead_EndsAtItsRange()
        {
            CrosshairAim aim = CrosshairTargetFinder.Find(new TestWorld(), _forwardRay, RANGE, new List<VisibleCharacter>());

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
            Assert.That(aim.Point.z, Is.EqualTo(RANGE).Within(TOLERANCE));
        }

        private sealed class TestWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public TestWorld()
            {
                _hasSolid = false;
            }

            public TestWorld(int3 solid)
            {
                _hasSolid = true;
                _solid = solid;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _hasSolid && math.all(worldPosition == _solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }

        private static VisibleCharacter Standing(uint networkId, float3 feet)
        {
            BodyHitbox.Standing(RADIUS, HEIGHT).BoundsOf(feet, quaternion.identity, out float3 minimum, out float3 maximum);

            return new VisibleCharacter(networkId, minimum, maximum);
        }
    }
}
