using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Net.Bridges;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Метка удара на земле: видна весь замах, заливка доходит до края к удару, круг — объём удара.</summary>
    [TestFixture]
    public sealed class StrikeMarkerTests
    {
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string ACTIONS_PATH = "Assets/_Project/Settings/Combat/Actions/";
        private const uint WINDUP_START = 200u;
        private const uint WINDUP_TICKS = 45u;
        private const float FLOP_RADIUS = 4f;
        private const float TILE_SIZE = 0.25f;
        private const float TOLERANCE = 0.0001f;

        [Test]
        public void Fill_GrowsThroughTheWindup_AndIsFullOnItsLastTick()
        {
            VisibleCombatAction windup = Phase(CombatActionPhase.Windup);

            Assert.That(StrikeMarkerTiming.TryGetFillShare(windup, WINDUP_START, out float first), Is.True);
            Assert.That(StrikeMarkerTiming.TryGetFillShare(windup, WINDUP_START + WINDUP_TICKS / 2u, out float middle), Is.True);
            Assert.That(StrikeMarkerTiming.TryGetFillShare(windup, WINDUP_START + WINDUP_TICKS - 1u, out float last), Is.True);

            Assert.That(first, Is.GreaterThan(0f).And.LessThan(middle));
            Assert.That(middle, Is.LessThan(last));
            Assert.That(last, Is.EqualTo(1f).Within(TOLERANCE), "к удару круг залит до края");
        }

        [Test]
        public void Marker_IsGone_BeforeAndAfterTheWindup()
        {
            VisibleCombatAction windup = Phase(CombatActionPhase.Windup);
            VisibleCombatAction active = Phase(CombatActionPhase.Active);

            Assert.That(StrikeMarkerTiming.TryGetFillShare(windup, WINDUP_START - 1u, out _), Is.False, "машина фаз пишет фазу заранее");
            Assert.That(StrikeMarkerTiming.TryGetFillShare(windup, WINDUP_START + WINDUP_TICKS, out _), Is.False);
            Assert.That(StrikeMarkerTiming.TryGetFillShare(active, WINDUP_START, out _), Is.False, "удар уже пришёл");
        }

        [Test]
        public void TrollBellyFlop_IsTheOnlyTrollMoveWithAMarker_AndItsCircleIsTheStrikeVolume()
        {
            ActionPresentationCatalog catalog = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);

            foreach (string name in new[] { "TrollOverheadStrike", "TrollSweep", "TrollBellyFlop", "TrollTornado", "TrollLongTornado" })
            {
                CombatActionDefinition action = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + name + ".asset");
                Assert.That(catalog.TryGetPresentation(action, out ActionPresentation presentation), Is.True, name);
                Assert.That(presentation.ShowsStrikeMarker, Is.EqualTo(name == "TrollBellyFlop"), name);
            }

            CombatActionDefinition flop = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + "TrollBellyFlop.asset");
            CombatHitShapeDefinition volume = StrikeVolumeFinder.FindTargetVolume(flop);
            Assert.That(volume.Type, Is.EqualTo(CombatHitShapeType.Capsule), "метка рисует только круг");
            Assert.That(volume.Radius, Is.EqualTo(FLOP_RADIUS).Within(TOLERANCE));
        }

        [Test]
        public void Fill_TilesStayInsideTheCircle_AndReachItsEdge()
        {
            Mesh disc = AreaMesh.Disc(FLOP_RADIUS, TILE_SIZE);
            float farthest = 0f;

            foreach (Vector3 vertex in disc.vertices)
            {
                float distance = new Vector2(vertex.x, vertex.z).magnitude;
                farthest = Mathf.Max(farthest, distance);
                Assert.That(distance, Is.LessThanOrEqualTo(FLOP_RADIUS + TOLERANCE), "плитка за краем круга");
            }

            Object.DestroyImmediate(disc);
            Assert.That(farthest, Is.GreaterThan(FLOP_RADIUS - TILE_SIZE * 2f), "заливка доходит до кольца");
        }

        private static VisibleCombatAction Phase(CombatActionPhase phase)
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
