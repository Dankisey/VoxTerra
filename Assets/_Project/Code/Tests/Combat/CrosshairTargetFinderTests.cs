using System.Collections.Generic;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CrosshairTargetFinderTests
    {
        private const float RADIUS = 0.4f;
        private const float HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float RANGE = 64f;
        private const float TOLERANCE = 0.0001f;

        private readonly float3 _turnedHalf = new float3(0.3f, 0.9f, 0.3f);
        private readonly float3 _turnedFeet = new float3(0f, 0f, 5f);

        private readonly CombatAimRay _forwardRay = new CombatAimRay(new float3(0.5f, 1.5f, 0f), new float3(0f, 0f, 1f));
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CrosshairTargetFinderTests()
        {
            _claimedAimPoint = _testComposition.Get<ClaimedAimPoint>();
        }

        [Test]
        public void Crosshair_StopsAtTheNearestVisibleCharacter_AndNamesIt()
        {
            List<VisibleCharacter> characters = new List<VisibleCharacter>
            {
                Standing(7u, new float3(0.5f, 0f, 10f)),
                Standing(3u, new float3(0.5f, 0f, 5f))
            };

            CrosshairAim aim = new CrosshairTargetFinder(combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>()).Find(new TestWorld(), _forwardRay, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(3u));
            float expectedRayPathMiddleZ = 5f;
            Assert.That(aim.Point.z, Is.EqualTo(expectedRayPathMiddleZ).Within(TOLERANCE), "Midpoint of the ray through the nearer box");
        }

        [Test]
        public void Crosshair_BlockInFrontOfACharacter_HidesIt()
        {
            List<VisibleCharacter> characters = new List<VisibleCharacter>
            {
                Standing(3u, new float3(0.5f, 0f, 5f))
            };

            CrosshairAim aim = new CrosshairTargetFinder(combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>()).Find(new TestWorld(new int3(0, 1, 3)), _forwardRay, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
            Assert.That(aim.Point.z, Is.EqualTo(3f).Within(TOLERANCE));
        }

        [Test]
        public void Crosshair_WithNothingAhead_EndsAtItsRange()
        {
            CrosshairAim aim = new CrosshairTargetFinder(combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>()).Find(new TestWorld(), _forwardRay, RANGE, new List<VisibleCharacter>());

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
            Assert.That(aim.Point.z, Is.EqualTo(RANGE).Within(TOLERANCE));
        }

        [Test]
        public void Crosshair_RayThroughTheEmptyCornerOfATurnedBody_MissesIt()
        {
            float3 direction = math.normalize(new float3(1f, 0f, 1f));
            float3 corner = _turnedFeet + new float3(0.4f, 0.9f, -0.4f);
            CombatAimRay ray = new CombatAimRay(corner - direction * 5f, direction);
            List<VisibleCharacter> characters = new List<VisibleCharacter> { Turned(3u, _turnedFeet) };

            CrosshairAim aim = new CrosshairTargetFinder(combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>()).Find(new TestWorld(), ray, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
        }

        [Test]
        public void Crosshair_PointLiesInsideTheTurnedBox_InTheMiddleOfTheRayPathThroughIt()
        {
            CombatAimRay ray = new CombatAimRay(new float3(0.1f, 1f, 0f), new float3(0f, 0f, 1f));
            List<VisibleCharacter> characters = new List<VisibleCharacter> { Turned(3u, _turnedFeet) };

            CrosshairAim aim = new CrosshairTargetFinder(combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>()).Find(new TestWorld(), ray, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(3u));
            Assert.That(IsInsideTurnedBox(aim.Point, _turnedFeet), Is.True, "Point " + aim.Point + " floats in empty space");
            Assert.That(aim.Point.z, Is.EqualTo(5f).Within(TOLERANCE));
        }

        [Test]
        public void Crosshair_PointInsideTheBox_IsAcceptedByTheServerRayCheck()
        {
            CombatAimRay ray = new CombatAimRay(new float3(0.1f, 1.2f, -3f), math.normalize(new float3(0.02f, -0.03f, 1f)));
            List<VisibleCharacter> characters = new List<VisibleCharacter> { Turned(3u, _turnedFeet) };
            CrosshairAim aim = new CrosshairTargetFinder(combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>()).Find(new TestWorld(), ray, RANGE, characters);

            float3 resolved = _claimedAimPoint.Resolve(new TestWorld(), ray, RANGE, aim.Point);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(3u));
            Assert.That(math.distance(resolved, aim.Point), Is.LessThan(0.001f));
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

        private VisibleCharacter Standing(uint networkId, float3 feet)
        {
            return new VisibleCharacter(networkId, new BodyHitbox(RADIUS, HEIGHT), feet, quaternion.identity);
        }

        private VisibleCharacter Turned(uint networkId, float3 feet)
        {
            BodyBox torso = new BodyBox(new float3(0f, _turnedHalf.y, 0f), _turnedHalf * 2f);
            BodyHitbox hitbox = new BodyHitbox(torso, default);

            return new VisibleCharacter(networkId, hitbox, feet, quaternion.RotateY(math.radians(45f)));
        }

        private bool IsInsideTurnedBox(float3 point, float3 feet)
        {
            float3 local = math.mul(quaternion.RotateY(-math.radians(45f)), point - feet) - new float3(0f, _turnedHalf.y, 0f);

            return math.all(math.abs(local) <= _turnedHalf + TOLERANCE);
        }
    }
}
