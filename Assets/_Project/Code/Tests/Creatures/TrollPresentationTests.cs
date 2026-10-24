using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Mobs;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class TrollPresentationTests
    {
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string ACTIONS_PATH = "Assets/_Project/Settings/Combat/Actions/";
        private const string STRIKE_NAME = "TrollOverheadStrike";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Creatures/Troll/TrollAnimationSettings.asset";
        private const string GOBLIN_ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string THROW_NAME = "TrollGoblinThrow";

        private const float HOLD_POINT_TOLERANCE = 0.01f;
        private const ushort CLUB_WEAPON_ID = 3;
        private const uint WINDUP_TICKS_BEFORE_CANCEL = 30u;
        private const string HEAD_PART = "Head";
        private const string JAW_PART = "Jaw and tusks";
        private const string TORSO_PART = "Torso and loincloth";
        private const string BELLY_PART = "Belly";
        private const string LEFT_HAND_PART = "Left hand";
        private const string RIGHT_HAND_PART = "Right hand";
        private const string CLUB_PIECE = "Club";

        private const float TOUCH_TOLERANCE = 0.0625f;

        private const float STUCK_CLUB_MIN_DEPTH = 0.1f;
        private const float STUCK_CLUB_MAX_DEPTH = 0.5f;
        private const float SCATTER_POINT_TOLERANCE = 0.25f;

        private const int SETTLE_TICKS = 20;
        private const int TICKS_AFTER_STRIKE = 15;

        private const int BRAKE_SETTLE_TICKS = 12;

        private const int SEAT_SETTLE_TICKS = 15;

        private const int SEAT_CHECK_TICKS = 30;

        private const float BELLY_SQUASH = 0.15f;

        private const float CLUB_ON_GROUND = 0.1f;

        private const float CLUB_LYING_HEIGHT = 0.15f;

        private MobPoseStand _stand;
        private TrollStrikePlay _play;
        private CombatActionDefinition _strike;
        private uint _startTick;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly HeldBodyReach _heldBodyReach;
        private readonly TrollRoarTrack _trollRoarTrack;
        private readonly TrollThrowTracks _trollThrowTracks;
        private readonly GrabActionFinder _grabActionFinder = new GrabActionFinder();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public TrollPresentationTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _heldBodyReach = _testComposition.Get<HeldBodyReach>();
            _trollRoarTrack = _testComposition.Get<TrollRoarTrack>();
            _trollThrowTracks = _testComposition.Get<TrollThrowTracks>();
        }

        [SetUp]
        public void SetUp()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Assert.That(combat, Is.Not.Null);
            Play(STRIKE_NAME);
            _stand = new MobPoseStand(new PoseStandGround(), _testComposition.Get<global::_Project.Code.Editor.Poses.Stands.MobStandBodies>().Troll);
            _startTick = 0u;
        }

        [TearDown]
        public void TearDown()
        {
            _stand?.Dispose();
        }

        [Test]
        public void AtRest_TheVisibleHeadSitsInTheHeadHitbox()
        {
            SettleBeforeStrike();

            BodyHitbox hitbox = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH).Hitbox;

            AssertInside(PartOf(HEAD_PART).bounds.center, hitbox.Head, "head at rest");
        }

        [Test]
        public void BentOverAfterTheStrike_TheVisibleHeadSitsInTheLoweredHeadHitbox()
        {
            Assert.That(_strike.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lowered), Is.True);
            int recoveryStart = _strike.WindupTicks + _strike.ActiveTicks;

            SettleBeforeStrike();
            RunStrikeTicks(recoveryStart + 1);

            for (int tick = 1; tick < _strike.RecoveryTicks; tick++)
            {
                AssertInside(PartOf(HEAD_PART).bounds.center, lowered.Head, "head while leaning, recovery tick " + tick);
                RunStrikeTicks(1);
            }
        }

        [Test]
        public void ThroughTheWholeStrike_TheHeadSinksIntoTheTorsoNoDeeperThanAtRest()
        {
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;
            Renderer[] head = { PartOf(HEAD_PART), PartOf(JAW_PART) };
            Renderer torso = PartOf(TORSO_PART);

            SettleBeforeStrike();
            float restDepth = HeadDepthIn(torso, head);

            for (int tick = 0; tick < ticks; tick++)
            {
                Assert.That(HeadDepthIn(torso, head), Is.LessThanOrEqualTo(restDepth + TOUCH_TOLERANCE), "head in torso, strike tick " + tick);
                RunStrikeTicks(1);
            }
        }

        [Test]
        public void CalledOffWindup_LowersTheClubOverTheCancelTicks()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            ActionPoseSampler sampler = new ActionPoseSampler(combat, presentation, animation, actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(), actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>());
            CombatActionState windup = _combatActionStateMachine.StartedAction(_combatActionStateMachine.Idle, CombatActionId.CreatureAttack, _strike, _startTick);
            uint cancelTick = _startTick + WINDUP_TICKS_BEFORE_CANCEL;

            for (uint tick = _startTick; tick < cancelTick; tick++)
                Assert.That(WeightAt(sampler, windup, tick), Is.EqualTo(1f), "windup, tick " + tick);

            CombatActionState calledOff = _combatActionStateMachine.EndedEarly(windup, cancelTick);
            int cancelTicks = animation.Pose.StrikeCancelTicks;
            Assert.That(cancelTicks, Is.GreaterThan(1));
            float previousWeight = WeightAt(sampler, calledOff, cancelTick);

            for (int tick = 1; tick < cancelTicks; tick++)
            {
                float weight = WeightAt(sampler, calledOff, cancelTick + (uint)tick);
                Assert.That(weight, Is.GreaterThan(0f).And.LessThan(previousWeight), "club lowers, cancel tick " + tick);
                previousWeight = weight;
            }

            Assert.That(WeightAt(sampler, calledOff, cancelTick + (uint)cancelTicks), Is.EqualTo(0f), "troll is in stance by end of cancel");
        }

        [TestCase("TrollBellyFlop", 1)]
        [TestCase("TrollTornado", BRAKE_SETTLE_TICKS)]
        public void LyingOrBraking_TheVisibleHeadSitsInThePhaseHitbox(string action, int settleTicks)
        {
            Play(action);
            Assert.That(_strike.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lowered), Is.True);
            int recoveryStart = _strike.WindupTicks + _strike.ActiveTicks;

            SettleBeforeStrike();
            RunStrikeTicks(recoveryStart + settleTicks);

            for (int tick = settleTicks; tick < _strike.RecoveryTicks; tick++)
            {
                AssertInside(PartOf(HEAD_PART).bounds.center, lowered.Head, action + ": head, recovery tick " + tick);
                RunStrikeTicks(1);
            }
        }

        [Test]
        public void HeldGoblin_HangsFromTheHoldingHand_WhereTheServerHoldsIt()
        {
            CombatActionDefinition goblinThrow = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + THROW_NAME + ".asset");
            CharacterAnimationSettings goblin = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(GOBLIN_ANIMATION_PATH);
            Assert.That(_grabActionFinder.TryGetGrab(goblinThrow, out GrabPackMemberCombatEffectData grab), Is.True);
            CharacterCarriedPoseSettings carried = goblin.Body.CarriedPose;

            Vector3 hand = _trollThrowTracks.HoldingHand * TrollContentBuilder.MODEL_SCALE;
            Vector3 handToFeet = new Vector3(0f, -carried.HangPivotHeight, carried.HangAhead) * GoblinContentBuilder.MODEL_SCALE;
            Vector3 shownFeet = hand + handToFeet;

            Assert.That(Vector3.Distance(shownFeet, grab.HoldPoint), Is.LessThan(HOLD_POINT_TOLERANCE), "shown at " + shownFeet + ", server holds at " + grab.HoldPoint);
        }

        [Test]
        public void GrabbingGoblin_FreeHandReachesTheScruff_EvenBeyondTheArm()
        {
            Vector3 scruffFromFeet = new Vector3(1.8f, 0.6f, -1.2f);
            Play(THROW_NAME);
            SettleBeforeStrike();
            Vector3 scruff = _stand.Root.position + _stand.Root.rotation * scruffFromFeet;

            _stand.RunTicks(_strike.WindupTicks / 2, (uint tick, ref MobStandFrame frame) =>
            {
                Write(tick, ref frame);
                frame.FreeHandReach = new HandReach(scruff, BoneTarget.FULL_WEIGHT);
            }, null);

            Transform hand = _stand.Body.Rig.BoneOf(_stand.Pose.FreeHand);
            Assert.That(_stand.Pose.FreeHand, Is.EqualTo(CreatureBone.LeftHand), "club in right hand, left hand grabs");
            Assert.That(Vector3.Distance(hand.position, scruff), Is.LessThan(HOLD_POINT_TOLERANCE), "hand at " + hand.position + ", scruff at " + scruff);
        }

        [Test]
        public void ReachShare_GrowsToTheGrab_AndFadesOverTheLift()
        {
            const uint ACTION_START = 100u;
            HeldBodyComponent held = new HeldBodyComponent { GrabbedAtTick = 115u, LiftTicks = 30 };

            float atStart = _heldBodyReach.ReachShareOf(held, ACTION_START, ACTION_START, 0f);
            float halfwayToGrab = _heldBodyReach.ReachShareOf(held, ACTION_START, 107u, 0.5f);
            float atGrab = _heldBodyReach.ReachShareOf(held, ACTION_START, 115u, 0f);
            float halfwayUp = _heldBodyReach.ReachShareOf(held, ACTION_START, 130u, 0f);
            float lifted = _heldBodyReach.ReachShareOf(held, ACTION_START, 145u, 0f);

            Assert.That(atStart, Is.EqualTo(0f).Within(1e-5f), "hand follows its track at windup start");
            Assert.That(halfwayToGrab, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(atGrab, Is.EqualTo(1f).Within(1e-5f), "hand at scruff on grab tick");
            Assert.That(halfwayUp, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(lifted, Is.EqualTo(0f).Within(1e-5f), "lifted goblin hangs from tracked hand where server holds it");
        }

        [TestCase("TrollSweep")]
        [TestCase("TrollBellyFlop")]
        [TestCase("TrollTornado")]
        [TestCase("TrollLongTornado")]
        [TestCase("TrollGoblinThrow")]
        [TestCase("TrollEmptyHand")]
        [TestCase("TrollRoar")]
        public void ThroughEveryMove_HandsStayOutOfTheBody_AndTheBodyStaysAboveTheGround(string action)
        {
            Play(action);
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;
            Renderer[] body = { PartOf(TORSO_PART), PartOf(BELLY_PART) };
            Renderer[] hands = { PartOf(LEFT_HAND_PART), PartOf(RIGHT_HAND_PART) };

            SettleBeforeStrike();

            for (int tick = 0; tick < ticks; tick++)
            {
                foreach (Renderer hand in hands)
                {
                    foreach (Renderer part in body)
                        Assert.That(PenetrationOf(hand, part), Is.LessThanOrEqualTo(TOUCH_TOLERANCE), action + ": " + hand.name + " at " + part.name + ", tick " + tick);
                }

                AssertAboveTheGround(action + ", tick " + tick);
                RunStrikeTicks(1);
            }
        }

        [Test]
        public void Roar_OpensItsJaw_AndSweepsItsHeadToBothSides_ThenClosesTheMouth()
        {
            const float OPEN_MOUTH_DEGREES = 25f;
            const float HEAD_SWING_SIDE = 0.2f;
            const float CLOSED_MOUTH_TOLERANCE = 0.1f;
            Play("TrollRoar");
            SettleBeforeStrike();
            Transform jaw = _stand.Body.Rig.BoneOf(CreatureBone.Jaw);
            Transform head = _stand.Body.Rig.BoneOf(CreatureBone.Head);
            Assert.That(jaw, Is.Not.Null, "troll rig has moving jaw");
            Quaternion closedJaw = jaw.localRotation;
            Quaternion headRest = _stand.Body.Rig.RestRotationOf(CreatureBone.Head);
            float widestMouth = 0f;
            float leftmostHead = 0f;
            float rightmostHead = 0f;
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;

            for (int tick = 0; tick < ticks; tick++)
            {
                RunStrikeTicks(1);
                float mouthDegrees = Quaternion.Angle(closedJaw, jaw.localRotation);
                Vector3 facing = head.rotation * Quaternion.Inverse(headRest) * Vector3.forward;
                float side = Vector3.Dot(facing, _stand.Root.right);
                widestMouth = Mathf.Max(widestMouth, mouthDegrees);
                leftmostHead = Mathf.Min(leftmostHead, side);
                rightmostHead = Mathf.Max(rightmostHead, side);
                AssertRoarPartsInsideTheirHitboxes(tick);
            }

            Assert.That(widestMouth, Is.GreaterThan(OPEN_MOUTH_DEGREES), "mouth opens during roar");
            Assert.That(leftmostHead, Is.LessThan(-HEAD_SWING_SIDE), "head moves left");
            Assert.That(rightmostHead, Is.GreaterThan(HEAD_SWING_SIDE), "head moves right");
            Assert.That(Quaternion.Angle(closedJaw, jaw.localRotation), Is.LessThan(CLOSED_MOUTH_TOLERANCE), "mouth closed after roar");
        }

        [Test]
        public void Roar_WidensItsStance_AndCrouchesBeforeLeaningBack_ThenDrivesForward()
        {
            const float MIN_BACK_LEAN = -40f;
            const float MIN_FORWARD_LEAN = 20f;
            const float MIN_CROUCH_DEPTH = 0.1f;
            const float MIN_WIDER_STANCE = 0.4f;
            Play("TrollRoar");
            SettleBeforeStrike();
            Transform hips = _stand.Body.Rig.BoneOf(CreatureBone.Hips);
            Transform leftFoot = _stand.Body.Rig.BoneOf(CreatureBone.LeftFoot);
            Transform rightFoot = _stand.Body.Rig.BoneOf(CreatureBone.RightFoot);
            Quaternion hipsRest = _stand.Body.Rig.RestRotationOf(CreatureBone.Hips);
            float standingHeight = hips.position.y;
            float stanceWidth = Mathf.Abs(leftFoot.position.x - rightFoot.position.x);
            float lowestHips = standingHeight;
            float widestStance = stanceWidth;
            float mostBackward = 0f;
            float mostForward = 0f;
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks;

            for (int tick = 0; tick < ticks; tick++)
            {
                RunStrikeTicks(1);
                float lean = HipsLeanOf(hips, hipsRest);
                mostBackward = Mathf.Min(mostBackward, lean);
                mostForward = Mathf.Max(mostForward, lean);
                lowestHips = Mathf.Min(lowestHips, hips.position.y);
                widestStance = Mathf.Max(widestStance, Mathf.Abs(leftFoot.position.x - rightFoot.position.x));
            }

            Assert.That(mostBackward, Is.LessThan(MIN_BACK_LEAN), "windup reads as a strong backward lean");
            Assert.That(mostForward, Is.GreaterThan(MIN_FORWARD_LEAN), "roar pushes body forward");
            Assert.That(standingHeight - lowestHips, Is.GreaterThan(MIN_CROUCH_DEPTH), "crouch before backward lean");
            Assert.That(widestStance - stanceWidth, Is.GreaterThan(MIN_WIDER_STANCE), "feet widen support");
        }

        [Test]
        public void Roar_HoldsItsForwardBodyAndOpenMouthForTheFullRoar_ThenReturnsInTheLastTicks()
        {
            const int WINDUP_TICKS = 45;
            const int ACTIVE_TICKS = 3;
            const int ROAR_TICKS = 60;
            const int RETURN_TICKS = 12;
            const int TOTAL_TICKS = 120;
            const int LATE_ROAR_START = 45;
            const float ROAR_LEAN = 25f;
            const float OPEN_MOUTH = 38f;
            const float HELD_TOLERANCE = 0.2f;
            const float RETURNED_TOLERANCE = 1f;
            const float LATE_HEAD_SIDE = 0.2f;
            Play("TrollRoar");
            Assert.That(_strike.WindupTicks, Is.EqualTo(WINDUP_TICKS));
            Assert.That(_strike.ActiveTicks, Is.EqualTo(ACTIVE_TICKS));
            Assert.That(_strike.RecoveryTicks, Is.EqualTo(ROAR_TICKS + RETURN_TICKS));
            Assert.That(_strike.FinishTicks, Is.Zero);
            Assert.That(_strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks, Is.EqualTo(TOTAL_TICKS));
            SettleBeforeStrike();
            Transform hips = _stand.Body.Rig.BoneOf(CreatureBone.Hips);
            Transform jaw = _stand.Body.Rig.BoneOf(CreatureBone.Jaw);
            Transform head = _stand.Body.Rig.BoneOf(CreatureBone.Head);
            Quaternion hipsRest = _stand.Body.Rig.RestRotationOf(CreatureBone.Hips);
            Quaternion headRest = _stand.Body.Rig.RestRotationOf(CreatureBone.Head);
            Quaternion closedJaw = jaw.localRotation;
            float lateHeadSide = 0f;
            RunStrikeTicks(WINDUP_TICKS + ACTIVE_TICKS);

            for (int tick = 0; tick < ROAR_TICKS; tick++)
            {
                RunStrikeTicks(1);
                float lean = HipsLeanOf(hips, hipsRest);
                float mouth = Quaternion.Angle(closedJaw, jaw.localRotation);
                Assert.That(lean, Is.EqualTo(ROAR_LEAN).Within(HELD_TOLERANCE), "body holds roar, tick " + tick);
                Assert.That(mouth, Is.EqualTo(OPEN_MOUTH).Within(HELD_TOLERANCE), "mouth open throughout roar, tick " + tick);

                if (tick >= LATE_ROAR_START)
                {
                    Vector3 facing = head.rotation * Quaternion.Inverse(headRest) * Vector3.forward;
                    lateHeadSide = Mathf.Max(lateHeadSide, Mathf.Abs(Vector3.Dot(facing, _stand.Root.right)));
                }
            }

            Assert.That(lateHeadSide, Is.GreaterThan(LATE_HEAD_SIDE), "head keeps swaying in last quarter of roar");
            float previousLean = ROAR_LEAN;
            float previousMouth = OPEN_MOUTH;

            for (int tick = 0; tick < RETURN_TICKS; tick++)
            {
                RunStrikeTicks(1);
                float lean = HipsLeanOf(hips, hipsRest);
                float mouth = Quaternion.Angle(closedJaw, jaw.localRotation);
                Assert.That(lean, Is.LessThan(previousLean), "body recovers after roar, tick " + tick);
                Assert.That(mouth, Is.LessThan(previousMouth), "mouth closes after roar, tick " + tick);
                previousLean = lean;
                previousMouth = mouth;
            }

            Assert.That(previousLean, Is.LessThan(RETURNED_TOLERANCE), "body nearly in stance by end of recovery");
            Assert.That(previousMouth, Is.LessThan(RETURNED_TOLERANCE), "mouth nearly closed by end of recovery");
        }

        [Test]
        public void Roar_HoldsTheHeadForwardInBodyAxesWhileSwinging_ThenReturnsItToItsNeck()
        {
            const int HOLD_TICKS = 60;
            const float HEAD_FORWARD = 0.25f;
            Play("TrollRoar");
            SettleBeforeStrike();
            AssertHeadShift(0f, "at rest");
            RunStrikeTicks(_strike.WindupTicks);
            AssertHeadShift(0f, "at end of windup");
            RunStrikeTicks(_strike.ActiveTicks);

            for (int frame = 0; frame < HOLD_TICKS * MobPoseStand.FRAMES_PER_TICK; frame++)
            {
                _stand.RunFrame(Write, null);
                AssertHeadShift(HEAD_FORWARD, "during roar, frame " + frame);
            }

            RunStrikeTicks(_strike.RecoveryTicks - HOLD_TICKS + TICKS_AFTER_STRIKE);
            AssertHeadShift(0f, "after roar");
        }

        [Test]
        public void Roar_ForwardHeadShiftReducesJawPenetration_WhileAllowingNormalContact()
        {
            const int HOLD_TICKS = 60;
            Play("TrollRoar");
            SettleBeforeStrike();
            Renderer torso = PartOf(TORSO_PART);
            Renderer jaw = PartOf(JAW_PART);
            Transform head = _stand.Body.Rig.BoneOf(CreatureBone.Head);
            Vector3 rest = _stand.Body.Rig.RestLocalPositionOf(CreatureBone.Head);
            float actualDepth = 0f;
            float unshiftedDepth = 0f;
            RunStrikeTicks(_strike.WindupTicks + _strike.ActiveTicks);

            for (int frame = 0; frame < HOLD_TICKS * MobPoseStand.FRAMES_PER_TICK; frame++)
            {
                _stand.RunFrame(Write, null);
                Vector3 shift = head.position - head.parent.TransformPoint(rest);
                actualDepth = Mathf.Max(actualDepth, HeadDepthIn(torso, jaw));
                unshiftedDepth = Mathf.Max(unshiftedDepth, HeadDepthIn(torso, jaw, -shift));
            }

            if (unshiftedDepth > TOUCH_TOLERANCE)
            {
                Assert.That(actualDepth, Is.LessThan(unshiftedDepth - TOUCH_TOLERANCE), "head offset reduces deepest overlap by at least one art voxel");

                return;
            }

            Assert.That(actualDepth, Is.LessThanOrEqualTo(TOUCH_TOLERANCE), "offset creates no deep overlap with free jaw");
        }

        [Test]
        public void JawTrack_LeavesARigWithoutAJawUntouched()
        {
            using (MobPoseStand goblin = new MobPoseStand(new PoseStandGround(), _testComposition.Get<global::_Project.Code.Editor.Poses.Stands.MobStandBodies>().Goblin))
            {
                PoseTrack roar = _trollRoarTrack.Create();

                try
                {
                    PoseTrackLayer layer = new PoseTrackLayer(PoseLayerKind.Strike, null, bonePlacementDependency: _testComposition.Get<BonePlacement>(), bowMotionDependency: _testComposition.Get<BowMotion>(), footReachDependency: _testComposition.Get<FootReach>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), partTurnDependency: _testComposition.Get<PartTurn>(), poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(), torsoTurnDependency: _testComposition.Get<TorsoTurn>());
                    layer.ShowAt(roar, 2, 0f, BoneTarget.FULL_WEIGHT, new PoseTrackHands(_Project.Code.Shared.Characters.CreatureBone.RightHand, PoseTrackGrip.EmptyHands, UnityEngine.Quaternion.identity));
                    Assert.That(layer.TryGetTarget(CreatureBone.Jaw, goblin.PreviewFrame, out BoneTarget target), Is.False);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(roar);
                }
            }
        }

        [TestCase("TrollTornado")]
        [TestCase("TrollLongTornado")]
        public void Tornado_WindsUpAgainstTheSpin_AndHoldsTheClubWithBothHandsOnlyWhileSpinning(string action)
        {
            Play(action);
            Assert.That(_stand.Presentation.TryGetPresentation(_strike, out ActionPresentation presentation), Is.True);
            StrikeAnimation pose = (StrikeAnimation)presentation.Pose;
            Assert.That(pose.Track.TryGetPhase(0, out PoseTrackPhase windup), Is.True);
            float windupTwist = 0f;

            foreach (PosePartMotion part in windup.Parts)
            {
                if (part.Part == PosePart.Torso)
                    windupTwist = part.To.TwistDegrees;
            }

            Assert.That(_strike.SpinDegreesPerSecond, Is.LessThan(0f), "turns counterclockwise, following club");
            Assert.That(windupTwist, Is.GreaterThan(0f), "windup twists clockwise against spin");
            Assert.That(pose.IsTwoHandedIn(CombatActionPhase.Windup), Is.False, "one-handed windup");
            Assert.That(pose.IsTwoHandedIn(CombatActionPhase.Active), Is.True, "two-handed spin");
            Assert.That(pose.IsTwoHandedIn(CombatActionPhase.Recovery), Is.False);
        }

        [Test]
        public void Staggered_SitsLeaningBack_WithTheVisibleHeadInTheStaggerHitbox()
        {
            BodyHitbox staggered = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH).StaggerHitbox;
            MobSeatPlay seat = new MobSeatPlay("test", _testComposition.Get<global::_Project.Code.Editor.Poses.Stands.MobStandBodies>().Troll);
            uint startTick = _stand.Tick + (uint)SETTLE_TICKS;

            _stand.RunTicks(SETTLE_TICKS + SEAT_SETTLE_TICKS, (uint tick, ref MobStandFrame frame) => seat.Write(tick, startTick, _stand.Root, ref frame), null);

            for (int tick = 0; tick < SEAT_CHECK_TICKS; tick++)
            {
                AssertInside(PartOf(HEAD_PART).bounds.center, staggered.Head, "stunned head, tick " + tick);
                AssertAboveTheGround("stunned, tick " + tick);
                _stand.RunTicks(1, (uint frameTick, ref MobStandFrame frame) => seat.Write(frameTick, startTick, _stand.Root, ref frame), null);
            }
        }

        [Test]
        public void Staggered_LaysTheClubOnTheGround_InFrontAndOutward()
        {
            MobSeatPlay seat = new MobSeatPlay("test", _testComposition.Get<global::_Project.Code.Editor.Poses.Stands.MobStandBodies>().Troll);
            uint startTick = _stand.Tick + (uint)SETTLE_TICKS;

            _stand.RunTicks(SETTLE_TICKS + SEAT_SETTLE_TICKS, (uint tick, ref MobStandFrame frame) => seat.Write(tick, startTick, _stand.Root, ref frame), null);

            Vector3 clubEnd = _stand.Root.InverseTransformPoint(ClubEnd());
            Vector3 hand = _stand.Root.InverseTransformPoint(PartOf(CLUB_PIECE).transform.position);

            Assert.That(clubEnd.y, Is.LessThan(CLUB_LYING_HEIGHT), "club lies flat instead of pointing up: " + clubEnd);
            Assert.That(clubEnd.y, Is.GreaterThan(-CLUB_ON_GROUND), "and stays above ground: " + clubEnd);
            Assert.That(clubEnd.z, Is.GreaterThan(hand.z), "lies in front of body: " + clubEnd);
            Assert.That(clubEnd.x, Is.GreaterThan(hand.x), "and slightly outward: " + clubEnd);
        }

        private float WeightAt(ActionPoseSampler sampler, in CombatActionState state, uint tick)
        {
            HumanoidActionInput input = _testComposition.Get<MobActionInputReader>().ActionInputOf(state, CLUB_WEAPON_ID, isBow: false);
            bool hasPose = sampler.TryGetStrikeMoment(input, tick, 0f, out _, out float weight);

            return hasPose ? weight : 0f;
        }

        [Test]
        public void SlammedClub_LandsInsideTheStrikeVolume_AndGoesIntoTheGround()
        {
            SettleBeforeStrike();
            RunStrikeTicks(_strike.WindupTicks + _strike.ActiveTicks + 1);

            Assert.That(TryFindStrikeBox(out CombatHitShapeDefinition box), Is.True);
            Vector3 clubEnd = ClubEnd();
            Vector3 center = box.LocalPosition;
            Vector3 half = (Vector3)box.BoxSize * 0.5f;
            Vector3 local = clubEnd - center;

            Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(half.x), "club tip " + clubEnd);
            Assert.That(Mathf.Abs(local.z), Is.LessThanOrEqualTo(half.z), "club tip " + clubEnd);
            Assert.That(center.y - half.y, Is.LessThanOrEqualTo(0f), "volume reaches ground");
            Assert.That(clubEnd.y, Is.LessThan(-STUCK_CLUB_MIN_DEPTH), "club tip enters ground");
        }

        [Test]
        public void SlamScatter_StartsAtTheClubEnd()
        {
            Assert.That(_stand.Presentation.TryGetPresentation(_strike, out ActionPresentation presentation), Is.True);
            GroundScatterActionVisualData scatter = null;

            foreach (ActionVisualInstructionData instruction in presentation.Visuals)
                scatter ??= instruction?.Visual as GroundScatterActionVisualData;

            Assert.That(scatter, Is.Not.Null, "strike has debris from ground");
            SettleBeforeStrike();
            RunStrikeTicks(_strike.WindupTicks + _strike.ActiveTicks + 1);

            Transform hand = _stand.Body.Rig.BoneOf(CreatureBone.RightHand);
            Vector3 point = hand.position + _stand.Body.Rig.transform.rotation * scatter.Point.Offset;
            Vector3 clubEnd = ClubEnd();
            Vector3 miss = point - clubEnd;
            miss.y = 0f;

            Assert.That(miss.magnitude, Is.LessThan(SCATTER_POINT_TOLERANCE), "point " + point + ", club tip " + clubEnd + ", fist " + hand.position);
        }

        [Test]
        public void StuckClub_EndStaysUnderTheGroundThroughTheTugs()
        {
            SettleBeforeStrike();
            RunStrikeTicks(_strike.WindupTicks + _strike.ActiveTicks);
            float highest = float.MinValue;
            float lowest = float.MaxValue;

            for (int tick = 0; tick < _strike.RecoveryTicks; tick++)
            {
                RunStrikeTicks(1);
                float clubEnd = ClubEnd().y;
                highest = Mathf.Max(highest, clubEnd);
                lowest = Mathf.Min(lowest, clubEnd);
            }

            Assert.That(highest, Is.LessThan(-STUCK_CLUB_MIN_DEPTH), "club tip went underground; deepest " + lowest);
            Assert.That(lowest, Is.GreaterThan(-STUCK_CLUB_MAX_DEPTH), "and did not sink; highest " + highest);
        }

        [Test]
        public void ThroughTheWholeStrike_HandsStayOutOfTheTorsoAndTheBelly()
        {
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;
            Renderer[] body = { PartOf(TORSO_PART), PartOf(BELLY_PART) };
            Renderer[] hands = { PartOf(LEFT_HAND_PART), PartOf(RIGHT_HAND_PART) };

            SettleBeforeStrike();

            for (int tick = 0; tick < ticks; tick++)
            {
                foreach (Renderer hand in hands)
                {
                    foreach (Renderer part in body)
                    {
                        float depth = PenetrationOf(hand, part);
                        Assert.That(depth, Is.LessThanOrEqualTo(TOUCH_TOLERANCE), hand.name + " at " + part.name + ", strike tick " + tick);
                    }
                }

                RunStrikeTicks(1);
            }
        }

        [Test]
        public void InTheGuard_TheClubRestsOverTheShoulder_ClearOfTheHead()
        {
            SettleBeforeStrike();

            Bounds head = PartOf(HEAD_PART).bounds;
            Transform club = PartOf(CLUB_PIECE).transform;
            Vector3 grip = club.position;
            Vector3 end = ClubEnd();
            const int SAMPLES = 20;

            for (int index = 0; index <= SAMPLES; index++)
            {
                Vector3 point = Vector3.Lerp(grip, end, index / (float)SAMPLES);
                Assert.That(head.Contains(point), Is.False, "club axis in head: " + point);
            }

            Vector3 shoulder = _stand.Body.Rig.BoneOf(CreatureBone.RightUpperArm).position;
            Assert.That(end.z, Is.LessThan(shoulder.z), "club tip behind shoulder");
            Assert.That(end.y, Is.GreaterThan(head.min.y), "club raised above shoulder, not hanging");
        }

        [Test]
        public void WithoutAnEnemy_HoldsTheClubOnTheShoulder_AsInTheGuard()
        {
            const float SPEED = 4f;
            const int WALK_TICKS = 40;
            const float GRIP_TOLERANCE = 0.25f;
            Transform club = PartOf(CLUB_PIECE).transform;

            RunStanding(SETTLE_TICKS, 0f);
            Vector3 guardGrip = _stand.Root.InverseTransformPoint(club.position);

            for (int tick = 0; tick < WALK_TICKS; tick++)
            {
                _stand.RunTicks(
                    1,
                    (uint frameTick, ref MobStandFrame frame) =>
                    {
                        Stand(SPEED, ref frame);
                        frame.IsAlert = false;
                    },
                    null
                );

                if (tick < SETTLE_TICKS)
                    continue;

                Vector3 calmGrip = _stand.Root.InverseTransformPoint(club.position);
                Assert.That(Vector3.Distance(calmGrip, guardGrip), Is.LessThan(GRIP_TOLERANCE), "club fist left shoulder at tick " + tick);
            }

            Bounds head = PartOf(HEAD_PART).bounds;
            Vector3 shoulder = _stand.Body.Rig.BoneOf(CreatureBone.RightUpperArm).position;
            Vector3 end = ClubEnd();
            Assert.That(_stand.Root.InverseTransformPoint(end).z, Is.LessThan(_stand.Root.InverseTransformPoint(shoulder).z), "club tip behind shoulder");
            Assert.That(end.y, Is.GreaterThan(head.min.y), "club rests on shoulder, not hanging");
        }

        [Test]
        public void Walking_BouncesTheBelly_AndStandingLetsItSettle()
        {
            const float SPEED = 4f;
            const int WALK_TICKS = 60;
            const int STAND_TICKS = 90;
            Transform belly = _stand.Body.Rig.BoneOf(CreatureBone.Belly);
            Transform spine = belly.parent;
            Vector3 rest = belly.localPosition;
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            RunStanding(SETTLE_TICKS, 0f);

            for (int tick = 0; tick < WALK_TICKS; tick++)
            {
                RunStanding(1, SPEED);
                float offset = spine.TransformVector(belly.localPosition - rest).y;
                lowest = Mathf.Min(lowest, offset);
                highest = Mathf.Max(highest, offset);
            }

            Assert.That(highest - lowest, Is.GreaterThan(0.02f), "belly bounces while moving");

            RunStanding(STAND_TICKS, 0f);

            Assert.That(spine.TransformVector(belly.localPosition - rest).magnitude, Is.LessThan(0.005f), "belly settles while standing");
        }

        private void Play(string action)
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            _strike = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + action + ".asset");
            Assert.That(_strike, Is.Not.Null, action);
            _play = new TrollStrikePlay("test", combat, _strike.Id);
        }

        private float HipsLeanOf(Transform hips, Quaternion rest)
        {
            Vector3 up = _stand.Root.InverseTransformDirection(hips.rotation * Quaternion.Inverse(rest) * Vector3.up);

            return Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
        }

        private void AssertHeadShift(float ahead, string when)
        {
            const float SHIFT_TOLERANCE = 0.001f;
            Transform head = _stand.Body.Rig.BoneOf(CreatureBone.Head);
            Vector3 rest = _stand.Body.Rig.RestLocalPositionOf(CreatureBone.Head);
            Vector3 shift = head.position - head.parent.TransformPoint(rest);
            Vector3 inBody = _stand.Root.InverseTransformVector(shift);
            Assert.That(inBody.z, Is.EqualTo(ahead).Within(SHIFT_TOLERANCE), "head forward offset " + when);
            Assert.That(inBody.x, Is.EqualTo(0f).Within(SHIFT_TOLERANCE), "sway does not move head sideways " + when);
            Assert.That(inBody.y, Is.EqualTo(0f).Within(SHIFT_TOLERANCE), "offset does not raise head " + when);
        }

        private void AssertRoarPartsInsideTheirHitboxes(int tick)
        {
            int actionTick = (int)(_stand.Tick - _startTick);
            CombatActionPhase phase = actionTick < _strike.WindupTicks
                ? CombatActionPhase.Windup
                : actionTick < _strike.WindupTicks + _strike.ActiveTicks
                    ? CombatActionPhase.Active
                    : actionTick < _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks
                        ? CombatActionPhase.Recovery
                        : CombatActionPhase.Neutral;
            BodyHitbox hitbox = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH).Hitbox;

            if (phase != CombatActionPhase.Neutral)
            {
                Assert.That(_strike.TryGetPhaseHitbox(phase, out ActionPhaseHitbox shape), Is.True, "expressive roar pose boxes: " + phase);
                AssertInside(PartOf(HEAD_PART).bounds.center, shape.Head, "head during roar, tick " + tick);
                AssertInside(PartOf(JAW_PART).bounds.center, shape.Head, "jaw during roar, tick " + tick);
                AssertInside(PartOf(TORSO_PART).bounds.center, shape.Torso, "torso during roar, tick " + tick);
                AssertInside(PartOf(BELLY_PART).bounds.center, shape.Torso, "belly during roar, tick " + tick);

                return;
            }

            AssertInside(PartOf(HEAD_PART).bounds.center, hitbox.Head, "head after roar, tick " + tick);
        }

        private void AssertAboveTheGround(string when)
        {
            Assert.That(LowestVertexHeightOf(PartOf(TORSO_PART)), Is.GreaterThan(-TOUCH_TOLERANCE), "torso in ground: " + when);
            Assert.That(LowestVertexHeightOf(PartOf(BELLY_PART)), Is.GreaterThan(-BELLY_SQUASH), "belly in ground: " + when);
            Assert.That(LowestVertexHeightOf(PartOf(HEAD_PART)), Is.GreaterThan(-TOUCH_TOLERANCE), "head in ground: " + when);
            Assert.That(ClubEnd().y, Is.GreaterThan(-CLUB_ON_GROUND), "club in ground: " + when);
        }

        // Bounds include empty corners that dip below the visible mesh when tilted.
        private float LowestVertexHeightOf(Renderer part)
        {
            MeshFilter filter = part.GetComponent<MeshFilter>();
            Assert.That(filter, Is.Not.Null, "body part has mesh: " + part.name);
            Assert.That(filter.sharedMesh, Is.Not.Null, "body part mesh assigned: " + part.name);
            Vector3[] vertices = filter.sharedMesh.vertices;
            Assert.That(vertices, Is.Not.Empty, "body part mesh has vertices: " + part.name);
            float lowest = float.PositiveInfinity;

            foreach (Vector3 vertex in vertices)
                lowest = Mathf.Min(lowest, part.transform.TransformPoint(vertex).y);

            return lowest;
        }

        private void SettleBeforeStrike()
        {
            if (_startTick != 0u)
                return;

            _startTick = _stand.Tick + (uint)SETTLE_TICKS + 1u;
            _stand.RunTicks(SETTLE_TICKS, Write, null);
        }

        private void RunStrikeTicks(int ticks)
        {
            if (ticks > 0)
                _stand.RunTicks(ticks, Write, null);
        }

        private void RunStanding(int ticks, float speed)
        {
            _stand.RunTicks(ticks, (uint tick, ref MobStandFrame frame) => Stand(speed, ref frame), null);
        }

        private void Stand(float speed, ref MobStandFrame frame)
        {
            const float FAR_AIM = 16f;
            _stand.Root.position += _stand.Root.forward * speed / 30f;
            float3 ahead = (float3)_stand.Root.position + (float3)_stand.Root.forward * FAR_AIM;
            frame = new MobStandFrame
            {
                IsAlert = true
            };
            frame.IsGrounded = true;
            frame.AimPoint = ahead;
            frame.LookPoint = ahead;
        }

        private void Write(uint tick, ref MobStandFrame frame)
        {
            _play.Write(tick, _startTick, _stand.Root, ref frame);
        }

        private Renderer PartOf(string name)
        {
            foreach (Renderer renderer in _stand.Root.GetComponentsInChildren<Renderer>())
            {
                if (renderer.name == name)
                    return renderer;
            }

            throw new InvalidOperationException("Missing part " + name);
        }

        private Vector3 ClubEnd()
        {
            MeshFilter club = PartOf(CLUB_PIECE).GetComponent<MeshFilter>();

            return club.transform.TransformPoint(new Vector3(0f, club.sharedMesh.bounds.max.y, 0f));
        }

        private bool TryFindStrikeBox(out CombatHitShapeDefinition box)
        {
            List<CombatHitShapeDefinition> shapes = new List<CombatHitShapeDefinition>();

            foreach (ActionInstructionData instruction in _strike.Instructions)
            {
                if (instruction?.Targeting is TargetsInVolumeCombatTargetingData volume)
                    shapes.Add(volume.Volume);
            }

            box = shapes.Count > 0 ? shapes[0] : null;

            return box != null && box.Type == CombatHitShapeType.YawBox;
        }

        private float HeadDepthIn(Renderer torso, Renderer head)
        {
            return HeadDepthIn(torso, head, Vector3.zero);
        }

        private float HeadDepthIn(Renderer torso, Renderer head, Vector3 worldOffset)
        {
            Bounds local = torso.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = torso.transform.lossyScale.y;
            float deepest = 0f;

            foreach (Vector3 vertex in head.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                Vector3 inWorld = head.transform.TransformPoint(vertex) + worldOffset;
                Vector3 inTorso = torso.transform.InverseTransformPoint(inWorld);
                bool isInside = local.Contains(inTorso);

                if (isInside)
                    deepest = Mathf.Max(deepest, (local.max.y - inTorso.y) * scale);
            }

            return deepest;
        }

        private float HeadDepthIn(Renderer torso, Renderer[] head)
        {
            float deepest = 0f;

            foreach (Renderer part in head)
                deepest = Mathf.Max(deepest, HeadDepthIn(torso, part));

            return deepest;
        }

        private float PenetrationOf(Renderer hand, Renderer part)
        {
            Transform frame = part.transform;
            Bounds local = part.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 handCenter = frame.InverseTransformPoint(hand.bounds.center);
            float handHalf = hand.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x * hand.transform.lossyScale.x;
            Vector3 scale = frame.lossyScale;
            float3 outside = new float3(
                (Mathf.Abs(handCenter.x - local.center.x) - local.extents.x) * scale.x,
                (Mathf.Abs(handCenter.y - local.center.y) - local.extents.y) * scale.y,
                (Mathf.Abs(handCenter.z - local.center.z) - local.extents.z) * scale.z
            );
            float3 beyond = math.max(outside, 0f);
            bool isCenterInside = math.cmax(outside) < 0f;
            float gap = isCenterInside ? math.cmax(outside) : math.length(beyond);

            return handHalf - gap;
        }

        private void AssertInside(Vector3 point, BodyBox box, string what)
        {
            Vector3 local = point - (Vector3)box.Center;
            Vector3 half = (Vector3)box.Size * 0.5f;

            Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(half.x), what + ": " + point);
            Assert.That(Mathf.Abs(local.y), Is.LessThanOrEqualTo(half.y), what + ": " + point);
            Assert.That(Mathf.Abs(local.z), Is.LessThanOrEqualTo(half.z), what + ": " + point);
        }
    }
}