using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BowMotionTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        private const ushort BOW_WEAPON_ID = 2;
        private const int SAMPLES = 120;
        private const float SCALE = 1f;

        private const float ALLOWED_PENETRATION = 0.03f;

        private const float MIN_BOW_HAND_FORWARD = 0.3f;

        private const float MAX_BOW_HAND_HORIZONTAL = 0.45f;

        private readonly CombatActionPhase[] _phases =
        {
            CombatActionPhase.Draw,
            CombatActionPhase.Hold,
            CombatActionPhase.Release,
            CombatActionPhase.Recovery
        };
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly ActionTrackPoses _actionTrackPoses;
        private readonly BowMotion _bowMotion;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BowMotionTests()
        {
            _actionPoseTiming = _testComposition.Get<ActionPoseTiming>();
            _actionTrackPoses = _testComposition.Get<ActionTrackPoses>();
            _bowMotion = _testComposition.Get<BowMotion>();
        }

        [Test]
        public void TrackPhase_GivesEveryBowPhaseItsOwnPhase()
        {
            int[] phases =
            {
                _actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Draw),
                _actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Hold),
                _actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Release),
                _actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Recovery)
            };

            Assert.That(phases, Is.Unique);
        }

        [Test]
        public void TrackPhase_UnknownPhase_FallsBackToRecovery()
        {
            Assert.That(
                _actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Windup),
                Is.EqualTo(_actionPoseTiming.BowTrackPhaseOf(CombatActionPhase.Recovery))
            );
        }

        [Test]
        public void ArrowNock_PutsArrowThroughTheMiddleOfTheBow()
        {
            BowSample sample = new BowSample(
                new float3(0.54f, 1.22f, 0.55f),
                new float3(0.4f, 1.05f, 0.06f),
                math.up(),
                -10f,
                0f,
                0f,
                0f
            );

            float3 aim = _bowMotion.AimDirection(sample);
            float3 fromNockToBow = sample.BowHand - _bowMotion.ArrowNock(sample);

            Assert.That(math.length(math.cross(fromNockToBow, aim)), Is.LessThan(1e-4f),
                "Arrow does not pass through the bow center"
            );
            Assert.That(math.dot(fromNockToBow, aim), Is.GreaterThan(0f), "Arrow points backward from the bow");
            Assert.That(math.length(fromNockToBow), Is.EqualTo(_bowMotion.DrawLength(sample)).Within(1e-4f));
        }

        [Test]
        public void Asset_BowHasAnimationWithMotion()
        {
            BowWeaponDefinition bow = LoadBow();

            Assert.That(LoadPresentation().TryGetBow(bow, out BowAnimation animation), Is.True, "Bow has no presentation entry");
            Assert.That(animation.HasMotion, Is.True, "Bow pose has no motion");
        }

        [Test]
        public void Asset_HandsStayOutOfTheBody()
        {
            PoseTrack track = LoadBowTrack();

            for (int index = 0; index < _phases.Length; index++)
            {
                float worst = 0f;

                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    worst = math.max(
                        worst,
                        _bowMotion.BodyPenetration(_actionTrackPoses.SampleBow(track, _phases[index], (float)sample / SAMPLES),
                            SCALE
                        )
                    );
                }

                Assert.That(worst, Is.LessThan(ALLOWED_PENETRATION), _phases[index] + ": hand is inside the body");
            }
        }

        [Test]
        public void Asset_DrawPullsTheStringBack()
        {
            PoseTrack track = LoadBowTrack();

            float start = _bowMotion.DrawLength(_actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 0f));
            float full = _bowMotion.DrawLength(_actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f));

            Assert.That(full, Is.GreaterThan(start + 0.2f), "Draw is not visible");
        }

        [Test]
        public void Asset_FullDrawTiltsBowTowardNegativeLocalZ()
        {
            PoseTrack track = LoadBowTrack();

            Assert.That(_actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f).BowRoll, Is.LessThan(0f));
            Assert.That(_actionTrackPoses.SampleBow(track, CombatActionPhase.Hold, 0f).BowRoll, Is.LessThan(0f));
            Assert.That(_actionTrackPoses.SampleBow(track, CombatActionPhase.Hold, 1f).BowRoll, Is.LessThan(0f));
            Assert.That(_actionTrackPoses.SampleBow(track, CombatActionPhase.Release, 0f).BowRoll, Is.LessThan(0f));
        }

        [Test]
        public void Asset_BowTurnsFromCharacterTowardAimOnlyWhileDrawn()
        {
            PoseTrack track = LoadBowTrack();

            float3 guard = _bowMotion.AimDirection(_actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 0f));
            float3 full = _bowMotion.AimDirection(_actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f));

            Assert.That(math.abs(math.degrees(math.atan2(guard.x, guard.z))), Is.LessThan(5f), "Bow is already turned in guard stance");
            Assert.That(math.degrees(math.atan2(full.x, full.z)), Is.GreaterThan(2f),
                "Arrow line did not turn from body heading toward crosshair center"
            );
        }

        [Test]
        public void Asset_BowHandStaysInFrontOfTheBody()
        {
            PoseTrack track = LoadBowTrack();

            for (int index = 0; index < _phases.Length; index++)
            {
                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    float3 hand = _actionTrackPoses.SampleBow(track, _phases[index], (float)sample / SAMPLES).BowHand;

                    Assert.That(hand.z, Is.GreaterThan(MIN_BOW_HAND_FORWARD), _phases[index] + ": bow moved behind the body");
                }
            }
        }

        [Test]
        public void Asset_BowHandNeverPassesItsSideLimit()
        {
            PoseTrack track = LoadBowTrack();

            for (int index = 0; index < _phases.Length; index++)
            {
                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    BowSample pose = _actionTrackPoses.SampleBow(track, _phases[index], (float)sample / SAMPLES);

                    Assert.That(pose.BowHand.x, Is.LessThanOrEqualTo(MAX_BOW_HAND_HORIZONTAL),
                        _phases[index] + ": bow hand moved right past the limit"
                    );
                }
            }
        }

        [Test]
        public void Asset_StringHandStaysLeftOfTheBowHandAtFullDraw()
        {
            BowSample fullDraw = _actionTrackPoses.SampleBow(LoadBowTrack(), CombatActionPhase.Draw, 1f);

            Assert.That(
                _bowMotion.ArrowNock(fullDraw).x, Is.LessThan(fullDraw.BowHand.x - 0.02f),
                "At full draw the right hand must stay left of the left hand"
            );
        }

        [Test]
        public void Asset_StringHandKeepsItsAuthoredSidePosition()
        {
            PoseTrack track = LoadBowTrack();
            BowSample fullDraw = _actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f);

            Assert.That(
                _bowMotion.ArrowNock(fullDraw).x, Is.EqualTo(fullDraw.StringHand.x).Within(0.03f),
                "Actual right hand moved away from the authored point"
            );
        }

        [Test]
        public void Asset_RecoveryReturnsToTheStartOfTheDraw()
        {
            PoseTrack track = LoadBowTrack();

            BowSample end = _actionTrackPoses.SampleBow(track, CombatActionPhase.Recovery, 1f);
            BowSample start = _actionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 0f);

            Assert.That(math.distance(end.BowHand, start.BowHand), Is.LessThan(0.01f));
            Assert.That(math.distance(end.StringHand, start.StringHand), Is.LessThan(0.01f));
        }

        private PoseTrack LoadBowTrack()
        {
            LoadPresentation().TryGetBow(LoadBow(), out BowAnimation animation);

            return animation.Track;
        }

        private BowWeaponDefinition LoadBow()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(combat, Is.Not.Null, "Combat catalog not found");

            return combat.Definitions.BowWeaponById(BOW_WEAPON_ID);
        }

        private ActionPresentationCatalog LoadPresentation()
        {
            ActionPresentationCatalog presentation =
                AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.That(presentation, Is.Not.Null, "Presentation catalog not found");

            return presentation;
        }
    }
}
