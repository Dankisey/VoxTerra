using System.Collections.Generic;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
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

        private static readonly float3 _turnedHalf = new float3(0.3f, 0.9f, 0.3f);
        private static readonly float3 _turnedFeet = new float3(0f, 0f, 5f);

        private static readonly CombatAimRay _forwardRay = new CombatAimRay(new float3(0.5f, 1.5f, 0f), new float3(0f, 0f, 1f));

        [Test]
        public void Crosshair_StopsAtTheNearestVisibleCharacter_AndNamesIt()
        {
            List<VisibleCharacter> characters = new List<VisibleCharacter>
            {
                Standing(7u, new float3(0.5f, 0f, 10f)),
                Standing(3u, new float3(0.5f, 0f, 5f))
            };

            CrosshairAim aim = new CrosshairTargetFinder().Find(new TestWorld(), _forwardRay, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(3u));
            Assert.That(aim.Point.z, Is.EqualTo(5f).Within(TOLERANCE), "середина пути луча через коробку ближнего");
        }

        [Test]
        public void Crosshair_BlockInFrontOfACharacter_HidesIt()
        {
            List<VisibleCharacter> characters = new List<VisibleCharacter>
            {
                Standing(3u, new float3(0.5f, 0f, 5f))
            };

            CrosshairAim aim = new CrosshairTargetFinder().Find(new TestWorld(new int3(0, 1, 3)), _forwardRay, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
            Assert.That(aim.Point.z, Is.EqualTo(3f).Within(TOLERANCE));
        }

        [Test]
        public void Crosshair_WithNothingAhead_EndsAtItsRange()
        {
            CrosshairAim aim = new CrosshairTargetFinder().Find(new TestWorld(), _forwardRay, RANGE, new List<VisibleCharacter>());

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
            Assert.That(aim.Point.z, Is.EqualTo(RANGE).Within(TOLERANCE));
        }

        /// <remarks>
        /// Луч идёт параллельно грани ромба через угол коробки по осям мира: в эту коробку он попадает,
        /// в настоящую повёрнутую — нет. Раньше перекрестие «цепляло» пустоту и называло цель.
        /// </remarks>
        [Test]
        public void Crosshair_RayThroughTheEmptyCornerOfATurnedBody_MissesIt()
        {
            float3 direction = math.normalize(new float3(1f, 0f, 1f));
            float3 corner = _turnedFeet + new float3(0.4f, 0.9f, -0.4f);
            CombatAimRay ray = new CombatAimRay(corner - direction * 5f, direction);
            List<VisibleCharacter> characters = new List<VisibleCharacter> { Turned(3u, _turnedFeet) };

            CrosshairAim aim = new CrosshairTargetFinder().Find(new TestWorld(), ray, RANGE, characters);

            Assert.That(aim.TargetNetworkId, Is.EqualTo(CrosshairAim.NO_TARGET));
        }

        /// <remarks>Точка прицела — середина пути луча внутри первой задетой зоны, а не вход в коробку по осям мира.</remarks>
        [Test]
        public void Crosshair_PointLiesInsideTheTurnedBox_InTheMiddleOfTheRayPathThroughIt()
        {
            CombatAimRay ray = new CombatAimRay(new float3(0.1f, 1f, 0f), new float3(0f, 0f, 1f));
            List<VisibleCharacter> characters = new List<VisibleCharacter> { Turned(3u, _turnedFeet) };

            CrosshairAim aim = new CrosshairTargetFinder().Find(new TestWorld(), ray, RANGE, characters);

            // Ромб |x| + |z - 5| <= 0.3·√2: на x = 0.1 луч входит и выходит симметрично вокруг z = 5.
            Assert.That(aim.TargetNetworkId, Is.EqualTo(3u));
            Assert.That(IsInsideTurnedBox(aim.Point, _turnedFeet), Is.True, "точка " + aim.Point + " висит в пустоте");
            Assert.That(aim.Point.z, Is.EqualTo(5f).Within(TOLERANCE));
        }

        /// <remarks>Сервер принимает точку, только если она лежит на луче этой же команды.</remarks>
        [Test]
        public void Crosshair_PointInsideTheBox_IsAcceptedByTheServerRayCheck()
        {
            CombatAimRay ray = new CombatAimRay(new float3(0.1f, 1.2f, -3f), math.normalize(new float3(0.02f, -0.03f, 1f)));
            List<VisibleCharacter> characters = new List<VisibleCharacter> { Turned(3u, _turnedFeet) };
            CrosshairAim aim = new CrosshairTargetFinder().Find(new TestWorld(), ray, RANGE, characters);

            float3 resolved = ClaimedAimPoint.Resolve(new TestWorld(), ray, RANGE, aim.Point);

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

        private static VisibleCharacter Standing(uint networkId, float3 feet)
        {
            return new VisibleCharacter(networkId, BodyHitbox.Standing(RADIUS, HEIGHT), feet, quaternion.identity);
        }

        /// <summary>Боец с одной коробкой торса, повёрнутый на 45°: в плане это ромб внутри своей коробки по осям мира.</summary>
        private static VisibleCharacter Turned(uint networkId, float3 feet)
        {
            BodyBox torso = new BodyBox(new float3(0f, _turnedHalf.y, 0f), _turnedHalf * 2f);
            BodyHitbox hitbox = new BodyHitbox(torso, default);

            return new VisibleCharacter(networkId, hitbox, feet, quaternion.RotateY(math.radians(45f)));
        }

        private static bool IsInsideTurnedBox(float3 point, float3 feet)
        {
            float3 local = math.mul(quaternion.RotateY(-math.radians(45f)), point - feet) - new float3(0f, _turnedHalf.y, 0f);

            return math.all(math.abs(local) <= _turnedHalf + TOLERANCE);
        }
    }
}
