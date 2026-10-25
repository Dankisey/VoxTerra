using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StrikeMarkerTests
    {
        private const uint WINDUP_START = 200u;
        private const uint WINDUP_TICKS = 45u;
        private const float FLOP_RADIUS = 4f;
        private const float TILE_SIZE = 0.25f;
        private const float TOLERANCE = 0.0001f;
        private readonly AreaMesh _areaMesh;
        private readonly StrikeMarkerTiming _strikeMarkerTiming;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public StrikeMarkerTests()
        {
            _areaMesh = _testComposition.Get<AreaMesh>();
            _strikeMarkerTiming = _testComposition.Get<StrikeMarkerTiming>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
        }

        [Test]
        public void Fill_GrowsThroughTheWindup_AndIsFullOnItsLastTick()
        {
            VisibleCombatAction windup = Phase(CombatActionPhase.Windup);

            Assert.That(_strikeMarkerTiming.TryGetFillShare(windup, WINDUP_START, out float first), Is.True);
            Assert.That(_strikeMarkerTiming.TryGetFillShare(windup, WINDUP_START + WINDUP_TICKS / 2u, out float middle), Is.True);
            Assert.That(_strikeMarkerTiming.TryGetFillShare(windup, WINDUP_START + WINDUP_TICKS - 1u, out float last), Is.True);

            Assert.That(first, Is.GreaterThan(0f).And.LessThan(middle));
            Assert.That(middle, Is.LessThan(last));
            Assert.That(last, Is.EqualTo(1f).Within(TOLERANCE), "Circle is filled to the edge by impact");
        }

        [Test]
        public void Marker_IsGone_BeforeAndAfterTheWindup()
        {
            VisibleCombatAction windup = Phase(CombatActionPhase.Windup);
            VisibleCombatAction active = Phase(CombatActionPhase.Active);

            Assert.That(
                _strikeMarkerTiming.TryGetFillShare(windup, WINDUP_START - 1u, out _), Is.False, "State machine writes the phase early");
            Assert.That(_strikeMarkerTiming.TryGetFillShare(windup, WINDUP_START + WINDUP_TICKS, out _), Is.False);
            Assert.That(_strikeMarkerTiming.TryGetFillShare(active, WINDUP_START, out _), Is.False, "Hit has already arrived");
        }

        [Test]
        public void TrollBellyFlop_IsTheOnlyTrollMoveWithAMarker_AndItsCircleIsTheStrikeVolume()
        {
            ActionPresentationCatalog catalog = _contentFinder.LoadGameplayAssets().ActionPresentationCatalog;

            ushort[] trollMoveIds =
            {
                CombatContentIds.Actions.Creatures.TROLL_OVERHEAD_STRIKE,
                CombatContentIds.Actions.Creatures.TROLL_SWEEP,
                CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP,
                CombatContentIds.Actions.Creatures.TROLL_TORNADO,
                CombatContentIds.Actions.Creatures.TROLL_LONG_TORNADO
            };

            foreach (ushort actionId in trollMoveIds)
            {
                CombatActionDefinition action = _contentFinder.FindAction(actionId);
                bool isBellyFlop = actionId == CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP;
                Assert.That(catalog.TryGetPresentation(action, out ActionPresentation presentation), Is.True, action.name);
                Assert.That(presentation.ShowsStrikeMarker, Is.EqualTo(isBellyFlop), action.name);
            }

            CombatActionDefinition flop = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_BELLY_FLOP);
            CombatHitShapeDefinition volume = _strikeVolumeFinder.FindFirstTargetVolume(flop);
            Assert.That(volume.Type, Is.EqualTo(CombatHitShapeType.Capsule), "Marker only draws circles");
            Assert.That(volume.Radius, Is.EqualTo(FLOP_RADIUS).Within(TOLERANCE));
        }

        [Test]
        public void Fill_TilesStayInsideTheCircle_AndReachItsEdge()
        {
            Mesh disc = _areaMesh.Disc(FLOP_RADIUS, TILE_SIZE);
            float farthest = 0f;

            foreach (Vector3 vertex in disc.vertices)
            {
                float distance = new Vector2(vertex.x, vertex.z).magnitude;
                farthest = Mathf.Max(farthest, distance);
                Assert.That(distance, Is.LessThanOrEqualTo(FLOP_RADIUS + TOLERANCE), "Tile is outside the circle");
            }

            Object.DestroyImmediate(disc);
            Assert.That(farthest, Is.GreaterThan(FLOP_RADIUS - TILE_SIZE * 2f), "Fill reaches the ring");
        }

        private VisibleCombatAction Phase(CombatActionPhase phase)
        {
            return new VisibleCombatAction(
                (ushort)CombatActionId.CreatureAttack,
                0,
                1u,
                WINDUP_START,
                true,
                (byte)phase,
                WINDUP_START,
                WINDUP_START + WINDUP_TICKS
            );
        }
    }
}
