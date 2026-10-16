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

        /// <summary>Мельче этого задевание тела незаметно на глаз.</summary>
        private const float ALLOWED_PENETRATION = 0.03f;

        private const float MIN_BOW_HAND_FORWARD = 0.3f;

        private const float MAX_BOW_HAND_HORIZONTAL = 0.45f;

        private static readonly CombatActionPhase[] PHASES =
        {
            CombatActionPhase.Draw,
            CombatActionPhase.Hold,
            CombatActionPhase.Release,
            CombatActionPhase.Recovery
        };

        [Test]
        public void TrackPhase_GivesEveryBowPhaseItsOwnPhase()
        {
            int[] phases =
            {
                ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Draw),
                ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Hold),
                ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Release),
                ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Recovery)
            };

            Assert.That(phases, Is.Unique);
        }

        /// <remarks>Иначе поза стала бы нулевой в центре персонажа.</remarks>
        [Test]
        public void TrackPhase_UnknownPhase_FallsBackToRecovery()
        {
            Assert.That(
                ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Windup),
                Is.EqualTo(ActionMotionFinder.BowTrackPhaseOf(CombatActionPhase.Recovery))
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

            float3 aim = BowMotion.AimDirection(sample);
            float3 fromNockToBow = sample.BowHand - BowMotion.ArrowNock(sample);

            Assert.That(math.length(math.cross(fromNockToBow, aim)), Is.LessThan(1e-4f),
                "стрела не проходит через середину лука"
            );
            Assert.That(math.dot(fromNockToBow, aim), Is.GreaterThan(0f), "стрела направлена от лука назад");
            Assert.That(math.length(fromNockToBow), Is.EqualTo(BowMotion.DrawLength(sample)).Within(1e-4f));
        }

        [Test]
        public void Asset_BowHasAnimationWithMotion()
        {
            BowWeaponDefinition bow = LoadBow();

            Assert.That(LoadPresentation().TryGetBow(bow, out BowAnimation animation), Is.True, "у лука нет ответа отображения");
            Assert.That(animation.HasMotion, Is.True, "поза лука без движения");
        }

        /// <remarks>
        /// Кисти — отдельные кубики, и заехавшая в грудь кисть видна сразу. Голова широкая,
        /// поэтому тянущая рука уходит не к щеке, а ниже, вдоль корпуса.
        /// </remarks>
        [Test]
        public void Asset_HandsStayOutOfTheBody()
        {
            PoseTrack track = LoadBowTrack();

            for (int index = 0; index < PHASES.Length; index++)
            {
                float worst = 0f;

                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    worst = math.max(
                        worst,
                        BowMotion.BodyPenetration(
                            ActionTrackPoses.SampleBow(track, PHASES[index], (float)sample / SAMPLES),
                            SCALE
                        )
                    );
                }

                Assert.That(worst, Is.LessThan(ALLOWED_PENETRATION), PHASES[index] + ": кисть в теле");
            }
        }

        [Test]
        public void Asset_DrawPullsTheStringBack()
        {
            PoseTrack track = LoadBowTrack();

            float start = BowMotion.DrawLength(ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 0f));
            float full = BowMotion.DrawLength(ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f));

            Assert.That(full, Is.GreaterThan(start + 0.2f), "натяжение не читается");
        }

        [Test]
        public void Asset_FullDrawTiltsBowTowardNegativeLocalZ()
        {
            PoseTrack track = LoadBowTrack();

            Assert.That(ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f).BowRoll, Is.LessThan(0f));
            Assert.That(ActionTrackPoses.SampleBow(track, CombatActionPhase.Hold, 0f).BowRoll, Is.LessThan(0f));
            Assert.That(ActionTrackPoses.SampleBow(track, CombatActionPhase.Hold, 1f).BowRoll, Is.LessThan(0f));
            Assert.That(ActionTrackPoses.SampleBow(track, CombatActionPhase.Release, 0f).BowRoll, Is.LessThan(0f));
        }

        /// <remarks>
        /// Тетиву тянут в плоскости лука, поэтому лук доворачивается на тянущую кисть;
        /// в стойке кисти сомкнуты, и доворачивать не на что.
        /// </remarks>
        [Test]
        public void Asset_BowTurnsFromCharacterTowardAimOnlyWhileDrawn()
        {
            PoseTrack track = LoadBowTrack();

            float3 guard = BowMotion.AimDirection(ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 0f));
            float3 full = BowMotion.AimDirection(ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f));

            Assert.That(math.abs(math.degrees(math.atan2(guard.x, guard.z))), Is.LessThan(5f), "в стойке лук уже развёрнут");
            Assert.That(math.degrees(math.atan2(full.x, full.z)), Is.GreaterThan(2f),
                "линия стрелы не довернулась от персонажа к центру прицела"
            );
        }

        [Test]
        public void Asset_BowHandStaysInFrontOfTheBody()
        {
            PoseTrack track = LoadBowTrack();

            for (int index = 0; index < PHASES.Length; index++)
            {
                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    float3 hand = ActionTrackPoses.SampleBow(track, PHASES[index], (float)sample / SAMPLES).BowHand;

                    Assert.That(hand.z, Is.GreaterThan(MIN_BOW_HAND_FORWARD), PHASES[index] + ": лук ушёл за корпус");
                }
            }
        }

        [Test]
        public void Asset_BowHandNeverPassesItsSideLimit()
        {
            PoseTrack track = LoadBowTrack();

            for (int index = 0; index < PHASES.Length; index++)
            {
                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    BowSample pose = ActionTrackPoses.SampleBow(track, PHASES[index], (float)sample / SAMPLES);

                    Assert.That(pose.BowHand.x, Is.LessThanOrEqualTo(MAX_BOW_HAND_HORIZONTAL),
                        PHASES[index] + ": кисть с луком ушла вправо дальше предела"
                    );
                }
            }
        }

        /// <remarks>Эта линия ведёт стрелу от персонажа слева к центру прицела.</remarks>
        [Test]
        public void Asset_StringHandStaysLeftOfTheBowHandAtFullDraw()
        {
            BowSample fullDraw = ActionTrackPoses.SampleBow(LoadBowTrack(), CombatActionPhase.Draw, 1f);

            Assert.That(BowMotion.ArrowNock(fullDraw).x, Is.LessThan(fullDraw.BowHand.x - 0.02f),
                "на полном натяжении правая кисть должна оставаться левее левой"
            );
        }

        /// <remarks>Тянущая кисть следует за хвостом стрелы и не должна уезжать от авторской точки.</remarks>
        [Test]
        public void Asset_StringHandKeepsItsAuthoredSidePosition()
        {
            PoseTrack track = LoadBowTrack();
            BowSample fullDraw = ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 1f);

            Assert.That(BowMotion.ArrowNock(fullDraw).x, Is.EqualTo(fullDraw.StringHand.x).Within(0.03f),
                "фактическая правая кисть уехала от авторской точки"
            );
        }

        [Test]
        public void Asset_RecoveryReturnsToTheStartOfTheDraw()
        {
            PoseTrack track = LoadBowTrack();

            BowSample end = ActionTrackPoses.SampleBow(track, CombatActionPhase.Recovery, 1f);
            BowSample start = ActionTrackPoses.SampleBow(track, CombatActionPhase.Draw, 0f);

            Assert.That(math.distance(end.BowHand, start.BowHand), Is.LessThan(0.01f));
            Assert.That(math.distance(end.StringHand, start.StringHand), Is.LessThan(0.01f));
        }

        private static PoseTrack LoadBowTrack()
        {
            LoadPresentation().TryGetBow(LoadBow(), out BowAnimation animation);

            return animation.Track;
        }

        private static BowWeaponDefinition LoadBow()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(combat, Is.Not.Null, "боевой каталог не найден");

            return combat.Definitions.BowWeaponById(BOW_WEAPON_ID);
        }

        private static ActionPresentationCatalog LoadPresentation()
        {
            ActionPresentationCatalog presentation =
                AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.That(presentation, Is.Not.Null, "каталог отображения не найден");

            return presentation;
        }
    }
}
