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

namespace _Project.Code.Tests.Creatures
{
    /// <summary>Поза тролля на стенде отображения моба: голова там, где её бьют, дубина там, куда бьёт сервер, кисти вне тела.</summary>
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

        /// <summary>Сервер держит точку в числах, а поза ставит кисть по дорожке: сойтись им нужно до сантиметра.</summary>
        private const float HOLD_POINT_TOLERANCE = 0.01f;
        private const ushort CLUB_WEAPON_ID = 3;
        private const uint WINDUP_TICKS_BEFORE_CANCEL = 30u;
        private const string HEAD_PART = "Head and tusks";
        private const string TORSO_PART = "Torso and loincloth";
        private const string BELLY_PART = "Belly";
        private const string LEFT_HAND_PART = "Left hand";
        private const string RIGHT_HAND_PART = "Right hand";
        private const string CLUB_PIECE = "Club";

        /// <summary>Кисть может задеть тело на арт-воксель: куб к кубу без зазора не ставится.</summary>
        private const float TOUCH_TOLERANCE = 0.0625f;

        private const float STUCK_CLUB_MIN_DEPTH = 0.1f;
        private const float STUCK_CLUB_MAX_DEPTH = 0.5f;
        private const float SCATTER_POINT_TOLERANCE = 0.25f;

        private const int SETTLE_TICKS = 20;
        private const int TICKS_AFTER_STRIKE = 15;

        /// <summary>«Ласточка» встаёт на одну ногу за первую треть отхода, а коробка фазы меняется сразу.</summary>
        private const int BRAKE_SETTLE_TICKS = 12;

        /// <summary>Посадка оглушённого набирает вес за доли секунды; дальше тролль сидит.</summary>
        private const int SEAT_SETTLE_TICKS = 15;

        private const int SEAT_CHECK_TICKS = 30;

        /// <summary>Лёжа пузо прижато к земле: немного уходит в неё.</summary>
        private const float BELLY_SQUASH = 0.15f;

        /// <summary>Дубина лежит на земле вплотную; удар сверху загоняет её в землю нарочно и проверяется отдельно.</summary>
        private const float CLUB_ON_GROUND = 0.1f;

        /// <summary>Выше этого конец дубины в посадке оглушённого уже торчит: она лежит концом на земле.</summary>
        private const float CLUB_LYING_HEIGHT = 0.15f;

        private MobPoseStand _stand;
        private TrollStrikePlay _play;
        private CombatActionDefinition _strike;
        private uint _startTick;

        [SetUp]
        public void SetUp()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Assert.That(combat, Is.Not.Null);
            Play(STRIKE_NAME);
            _stand = new MobPoseStand(new PoseStandGround(), MobStandBody.Troll);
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
            RunStrikeTicks(-1);

            BodyHitbox hitbox = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH).Hitbox;

            AssertInside(PartOf(HEAD_PART).bounds.center, hitbox.Head, "голова в покое");
        }

        [Test]
        public void BentOverAfterTheStrike_TheVisibleHeadSitsInTheLoweredHeadHitbox()
        {
            Assert.That(_strike.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lowered), Is.True);
            int recoveryStart = _strike.WindupTicks + _strike.ActiveTicks;

            RunStrikeTicks(recoveryStart + 1);

            for (int tick = 1; tick < _strike.RecoveryTicks; tick++)
            {
                AssertInside(PartOf(HEAD_PART).bounds.center, lowered.Head, "голова в наклоне, тик отхода " + tick);
                RunStrikeTicks(1);
            }
        }

        /// <remarks>Челюсть по рисунку свисает в верх торса и в покое; в ударе голова не уходит в тело глубже.</remarks>
        [Test]
        public void ThroughTheWholeStrike_TheHeadSinksIntoTheTorsoNoDeeperThanAtRest()
        {
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;
            Renderer head = PartOf(HEAD_PART);
            Renderer torso = PartOf(TORSO_PART);

            RunStrikeTicks(-1);
            float restDepth = HeadDepthIn(torso, head);
            RunStrikeTicks(0);

            for (int tick = 0; tick < ticks; tick++)
            {
                Assert.That(HeadDepthIn(torso, head), Is.LessThanOrEqualTo(restDepth + TOUCH_TOLERANCE), "голова в торсе, тик удара " + tick);
                RunStrikeTicks(1);
            }
        }

        /// <remarks>Отменённый замах — <c>EndedEarly</c> в нейтральную фазу: поднятая дубина не падает на плечо за один кадр.</remarks>
        [Test]
        public void CalledOffWindup_LowersTheClubOverTheCancelTicks()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            ActionPoseSampler sampler = new ActionPoseSampler(combat, presentation, animation);
            CombatActionState windup = CombatActionStateMachine.StartedAction(CombatActionStateMachine.Idle, CombatActionId.CreatureAttack, _strike, _startTick);
            uint cancelTick = _startTick + WINDUP_TICKS_BEFORE_CANCEL;

            for (uint tick = _startTick; tick < cancelTick; tick++)
                Assert.That(WeightAt(sampler, windup, tick), Is.EqualTo(1f), "замах, тик " + tick);

            CombatActionState calledOff = CombatActionStateMachine.EndedEarly(windup, cancelTick);
            int cancelTicks = animation.Pose.StrikeCancelTicks;
            Assert.That(cancelTicks, Is.GreaterThan(1));
            float previousWeight = WeightAt(sampler, calledOff, cancelTick);

            for (int tick = 1; tick < cancelTicks; tick++)
            {
                float weight = WeightAt(sampler, calledOff, cancelTick + (uint)tick);
                Assert.That(weight, Is.GreaterThan(0f).And.LessThan(previousWeight), "дубина опускается, тик отмены " + tick);
                previousWeight = weight;
            }

            Assert.That(WeightAt(sampler, calledOff, cancelTick + (uint)cancelTicks), Is.EqualTo(0f), "к концу отмены тролль в стойке");
        }

        [TestCase("TrollBellyFlop", 1)]
        [TestCase("TrollTornado", BRAKE_SETTLE_TICKS)]
        public void LyingOrBraking_TheVisibleHeadSitsInThePhaseHitbox(string action, int settleTicks)
        {
            Play(action);
            Assert.That(_strike.TryGetPhaseHitbox(CombatActionPhase.Recovery, out ActionPhaseHitbox lowered), Is.True);
            int recoveryStart = _strike.WindupTicks + _strike.ActiveTicks;

            RunStrikeTicks(recoveryStart + settleTicks);

            for (int tick = settleTicks; tick < _strike.RecoveryTicks; tick++)
            {
                AssertInside(PartOf(HEAD_PART).bounds.center, lowered.Head, action + ": голова, тик отхода " + tick);
                RunStrikeTicks(1);
            }
        }

        [Test]
        public void HeldGoblin_HangsFromTheHoldingHand_WhereTheServerHoldsIt()
        {
            CombatActionDefinition goblinThrow = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + THROW_NAME + ".asset");
            CharacterAnimationSettings goblin = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(GOBLIN_ANIMATION_PATH);
            Assert.That(ThrowableBodyFinder.TryGetGrab(goblinThrow, out GrabPackMemberCombatEffectData grab), Is.True);
            CharacterCarriedPoseSettings carried = goblin.Body.CarriedPose;

            Vector3 hand = TrollThrowTracks.HoldingHand * TrollContentBuilder.MODEL_SCALE;
            Vector3 handToFeet = new Vector3(0f, -carried.HangPivotHeight, carried.HangAhead) * GoblinContentBuilder.MODEL_SCALE;
            Vector3 shownFeet = hand + handToFeet;

            Assert.That(Vector3.Distance(shownFeet, grab.HoldPoint), Is.LessThan(HOLD_POINT_TOLERANCE), "показан в " + shownFeet + ", сервер держит в " + grab.HoldPoint);
        }

        /// <remarks>Шкирка сзади справа, дальше длины руки: кисть всё равно приходит в неё, растягиваясь.</remarks>
        [Test]
        public void GrabbingGoblin_FreeHandReachesTheScruff_EvenBeyondTheArm()
        {
            Vector3 scruffFromFeet = new Vector3(1.8f, 0.6f, -1.2f);
            Play(THROW_NAME);
            RunStrikeTicks(0);
            Vector3 scruff = _stand.Root.position + _stand.Root.rotation * scruffFromFeet;

            _stand.RunTicks(_strike.WindupTicks / 2, (uint tick, ref MobStandFrame frame) =>
            {
                Write(tick, ref frame);
                frame.FreeHandReach = new HandReach(scruff, BoneTarget.FULL_WEIGHT);
            }, null);

            Transform hand = _stand.Body.Rig.BoneOf(_stand.Pose.FreeHand);
            Assert.That(_stand.Pose.FreeHand, Is.EqualTo(CreatureBone.LeftHand), "дубина в правой, хватает левая");
            Assert.That(Vector3.Distance(hand.position, scruff), Is.LessThan(HOLD_POINT_TOLERANCE), "кисть в " + hand.position + ", шкирка в " + scruff);
        }

        [Test]
        public void ReachShare_GrowsToTheGrab_AndFadesOverTheLift()
        {
            const uint ACTION_START = 100u;
            HeldBodyComponent held = new HeldBodyComponent { GrabbedAtTick = 115u, LiftTicks = 30 };

            float atStart = HeldBodyPlacement.ReachShareOf(held, ACTION_START, ACTION_START, 0f);
            float halfwayToGrab = HeldBodyPlacement.ReachShareOf(held, ACTION_START, 107u, 0.5f);
            float atGrab = HeldBodyPlacement.ReachShareOf(held, ACTION_START, 115u, 0f);
            float halfwayUp = HeldBodyPlacement.ReachShareOf(held, ACTION_START, 130u, 0f);
            float lifted = HeldBodyPlacement.ReachShareOf(held, ACTION_START, 145u, 0f);

            Assert.That(atStart, Is.EqualTo(0f).Within(1e-5f), "в начале замаха кисть на своей дорожке");
            Assert.That(halfwayToGrab, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(atGrab, Is.EqualTo(1f).Within(1e-5f), "в тик захвата кисть на шкирке");
            Assert.That(halfwayUp, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(lifted, Is.EqualTo(0f).Within(1e-5f), "поднятый гоблин висит на кисти дорожки, там, где его держит сервер");
        }

        [TestCase("TrollSweep")]
        [TestCase("TrollBellyFlop")]
        [TestCase("TrollTornado")]
        [TestCase("TrollLongTornado")]
        [TestCase("TrollGoblinThrow")]
        [TestCase("TrollEmptyHand")]
        public void ThroughEveryMove_HandsStayOutOfTheBody_AndTheBodyStaysAboveTheGround(string action)
        {
            Play(action);
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;
            Renderer[] body = { PartOf(TORSO_PART), PartOf(BELLY_PART) };
            Renderer[] hands = { PartOf(LEFT_HAND_PART), PartOf(RIGHT_HAND_PART) };

            RunStrikeTicks(0);

            for (int tick = 0; tick < ticks; tick++)
            {
                foreach (Renderer hand in hands)
                {
                    foreach (Renderer part in body)
                        Assert.That(PenetrationOf(hand, part), Is.LessThanOrEqualTo(TOUCH_TOLERANCE), action + ": " + hand.name + " в " + part.name + ", тик " + tick);
                }

                AssertAboveTheGround(action + ", тик " + tick);
                RunStrikeTicks(1);
            }
        }

        /// <remarks>Упреждение: замах закручивает корпус против будущего вращения; дубину обе руки держат только на раскрутке.</remarks>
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

            Assert.That(_strike.SpinDegreesPerSecond, Is.LessThan(0f), "крутится против часовой стрелки, вслед за дубиной");
            Assert.That(windupTwist, Is.GreaterThan(0f), "а замахом закручен по часовой — против вращения");
            Assert.That(pose.IsTwoHandedIn(CombatActionPhase.Windup), Is.False, "замах одной рукой");
            Assert.That(pose.IsTwoHandedIn(CombatActionPhase.Active), Is.True, "раскрутка двумя");
            Assert.That(pose.IsTwoHandedIn(CombatActionPhase.Recovery), Is.False);
        }

        [Test]
        public void Staggered_SitsLeaningBack_WithTheVisibleHeadInTheStaggerHitbox()
        {
            BodyHitbox staggered = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH).StaggerHitbox;
            MobSeatPlay seat = new MobSeatPlay("test", MobStandBody.Troll);
            uint startTick = _stand.Tick + (uint)SETTLE_TICKS;

            _stand.RunTicks(SETTLE_TICKS + SEAT_SETTLE_TICKS, (uint tick, ref MobStandFrame frame) => seat.Write(tick, startTick, _stand.Root, ref frame), null);

            for (int tick = 0; tick < SEAT_CHECK_TICKS; tick++)
            {
                AssertInside(PartOf(HEAD_PART).bounds.center, staggered.Head, "голова оглушённого, тик " + tick);
                AssertAboveTheGround("оглушённый, тик " + tick);
                _stand.RunTicks(1, (uint frameTick, ref MobStandFrame frame) => seat.Write(frameTick, startTick, _stand.Root, ref frame), null);
            }
        }

        [Test]
        public void Staggered_LaysTheClubOnTheGround_InFrontAndOutward()
        {
            MobSeatPlay seat = new MobSeatPlay("test", MobStandBody.Troll);
            uint startTick = _stand.Tick + (uint)SETTLE_TICKS;

            _stand.RunTicks(SETTLE_TICKS + SEAT_SETTLE_TICKS, (uint tick, ref MobStandFrame frame) => seat.Write(tick, startTick, _stand.Root, ref frame), null);

            Vector3 clubEnd = _stand.Root.InverseTransformPoint(ClubEnd());
            Vector3 hand = _stand.Root.InverseTransformPoint(PartOf(CLUB_PIECE).transform.position);

            Assert.That(clubEnd.y, Is.LessThan(CLUB_LYING_HEIGHT), "дубина лежит, а не торчит концом вверх: " + clubEnd);
            Assert.That(clubEnd.y, Is.GreaterThan(-CLUB_ON_GROUND), "и не уходит в землю: " + clubEnd);
            Assert.That(clubEnd.z, Is.GreaterThan(hand.z), "лежит перед телом: " + clubEnd);
            Assert.That(clubEnd.x, Is.GreaterThan(hand.x), "и чуть наружу: " + clubEnd);
        }

        private static float WeightAt(ActionPoseSampler sampler, in CombatActionState state, uint tick)
        {
            HumanoidActionInput input = MobHumanoidPose.ActionInputOf(state, CLUB_WEAPON_ID, isBow: false);
            bool hasPose = sampler.TryGetStrikeMoment(input, tick, 0f, out _, out float weight);

            return hasPose ? weight : 0f;
        }

        [Test]
        public void SlammedClub_LandsInsideTheStrikeVolume_AndGoesIntoTheGround()
        {
            RunStrikeTicks(_strike.WindupTicks + _strike.ActiveTicks + 1);

            Assert.That(TryFindStrikeBox(out CombatHitShapeDefinition box), Is.True);
            Vector3 clubEnd = ClubEnd();
            Vector3 center = box.LocalPosition;
            Vector3 half = (Vector3)box.BoxSize * 0.5f;
            Vector3 local = clubEnd - center;

            Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(half.x), "конец дубины " + clubEnd);
            Assert.That(Mathf.Abs(local.z), Is.LessThanOrEqualTo(half.z), "конец дубины " + clubEnd);
            Assert.That(center.y - half.y, Is.LessThanOrEqualTo(0f), "объём достаёт до земли");
            Assert.That(clubEnd.y, Is.LessThan(-STUCK_CLUB_MIN_DEPTH), "дубина уходит концом в землю");
        }

        /// <remarks>Точку разлёта ставит <c>MobView.TryGetPointNearBone</c>: кулак плюс смещение в осях тела.</remarks>
        [Test]
        public void SlamScatter_StartsAtTheClubEnd()
        {
            Assert.That(_stand.Presentation.TryGetPresentation(_strike, out ActionPresentation presentation), Is.True);
            GroundScatterActionVisualData scatter = null;

            foreach (ActionVisualInstructionData instruction in presentation.Visuals)
                scatter ??= instruction?.Visual as GroundScatterActionVisualData;

            Assert.That(scatter, Is.Not.Null, "у удара есть разлёт из земли");
            RunStrikeTicks(_strike.WindupTicks + _strike.ActiveTicks + 1);

            Transform hand = _stand.Body.Rig.BoneOf(CreatureBone.RightHand);
            Vector3 point = hand.position + _stand.Body.Rig.transform.rotation * scatter.Point.Offset;
            Vector3 clubEnd = ClubEnd();
            Vector3 miss = point - clubEnd;
            miss.y = 0f;

            Assert.That(miss.magnitude, Is.LessThan(SCATTER_POINT_TOLERANCE), "точка " + point + ", конец дубины " + clubEnd + ", кулак " + hand.position);
        }

        [Test]
        public void StuckClub_EndStaysUnderTheGroundThroughTheTugs()
        {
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

            Assert.That(highest, Is.LessThan(-STUCK_CLUB_MIN_DEPTH), "конец дубины ушёл под землю; глубже всего " + lowest);
            Assert.That(lowest, Is.GreaterThan(-STUCK_CLUB_MAX_DEPTH), "и не утонул в ней; выше всего " + highest);
        }

        [Test]
        public void ThroughTheWholeStrike_HandsStayOutOfTheTorsoAndTheBelly()
        {
            int ticks = _strike.WindupTicks + _strike.ActiveTicks + _strike.RecoveryTicks + _strike.FinishTicks + TICKS_AFTER_STRIKE;
            Renderer[] body = { PartOf(TORSO_PART), PartOf(BELLY_PART) };
            Renderer[] hands = { PartOf(LEFT_HAND_PART), PartOf(RIGHT_HAND_PART) };

            RunStrikeTicks(0);

            for (int tick = 0; tick < ticks; tick++)
            {
                foreach (Renderer hand in hands)
                {
                    foreach (Renderer part in body)
                    {
                        float depth = PenetrationOf(hand, part);
                        Assert.That(depth, Is.LessThanOrEqualTo(TOUCH_TOLERANCE), hand.name + " в " + part.name + ", тик удара " + tick);
                    }
                }

                RunStrikeTicks(1);
            }
        }

        [Test]
        public void InTheGuard_TheClubRestsOverTheShoulder_ClearOfTheHead()
        {
            RunStrikeTicks(-1);

            Bounds head = PartOf(HEAD_PART).bounds;
            Transform club = PartOf(CLUB_PIECE).transform;
            Vector3 grip = club.position;
            Vector3 end = ClubEnd();
            const int SAMPLES = 20;

            for (int index = 0; index <= SAMPLES; index++)
            {
                Vector3 point = Vector3.Lerp(grip, end, index / (float)SAMPLES);
                Assert.That(head.Contains(point), Is.False, "ось дубины в голове: " + point);
            }

            Vector3 shoulder = _stand.Body.Rig.BoneOf(CreatureBone.RightUpperArm).position;
            Assert.That(end.z, Is.LessThan(shoulder.z), "конец дубины за плечом");
            Assert.That(end.y, Is.GreaterThan(head.min.y), "дубина поднята над плечом, а не висит");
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
                Assert.That(Vector3.Distance(calmGrip, guardGrip), Is.LessThan(GRIP_TOLERANCE), "кулак с дубиной ушёл с плеча на тике " + tick);
            }

            Bounds head = PartOf(HEAD_PART).bounds;
            Vector3 shoulder = _stand.Body.Rig.BoneOf(CreatureBone.RightUpperArm).position;
            Vector3 end = ClubEnd();
            Assert.That(_stand.Root.InverseTransformPoint(end).z, Is.LessThan(_stand.Root.InverseTransformPoint(shoulder).z), "конец дубины за плечом");
            Assert.That(end.y, Is.GreaterThan(head.min.y), "дубина лежит на плече, а не висит");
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

            Assert.That(highest - lowest, Is.GreaterThan(0.02f), "пузо подпрыгивает на ходу");

            RunStanding(STAND_TICKS, 0f);

            Assert.That(spine.TransformVector(belly.localPosition - rest).magnitude, Is.LessThan(0.005f), "стоя пузо успокаивается");
        }

        private void Play(string action)
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            _strike = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ACTIONS_PATH + action + ".asset");
            Assert.That(_strike, Is.Not.Null, action);
            _play = new TrollStrikePlay("test", combat, _strike.Id);
        }

        /// <summary>Тело, голова и дубина не уходят в землю; кисти и стопы опираются о неё и не проверяются.</summary>
        private void AssertAboveTheGround(string when)
        {
            Assert.That(PartOf(TORSO_PART).bounds.min.y, Is.GreaterThan(-TOUCH_TOLERANCE), "торс в земле: " + when);
            Assert.That(PartOf(BELLY_PART).bounds.min.y, Is.GreaterThan(-BELLY_SQUASH), "пузо в земле: " + when);
            Assert.That(PartOf(HEAD_PART).bounds.min.y, Is.GreaterThan(-TOUCH_TOLERANCE), "голова в земле: " + when);
            Assert.That(ClubEnd().y, Is.GreaterThan(-CLUB_ON_GROUND), "дубина в земле: " + when);
        }

        /// <param name="ticks">Минус — только постоять до удара.</param>
        private void RunStrikeTicks(int ticks)
        {
            bool isFirstRun = _startTick == 0u;

            if (isFirstRun)
            {
                _startTick = _stand.Tick + (uint)SETTLE_TICKS + 1u;
                _stand.RunTicks(SETTLE_TICKS, Write, null);
            }

            if (ticks > 0)
                _stand.RunTicks(ticks, Write, null);
        }

        private void RunStanding(int ticks, float speed)
        {
            _stand.RunTicks(ticks, (uint tick, ref MobStandFrame frame) => Stand(speed, ref frame), null);
        }

        /// <summary>Без действия и без цели: взгляд вперёд, как у <c>MobView</c>.</summary>
        private void Stand(float speed, ref MobStandFrame frame)
        {
            const float FAR_AIM = 16f;
            _stand.Root.position += _stand.Root.forward * speed / 30f;
            float3 ahead = (float3)_stand.Root.position + (float3)_stand.Root.forward * FAR_AIM;
            frame = MobStandFrame.Ready;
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

            throw new InvalidOperationException("Нет части " + name);
        }

        /// <summary>Верхний конец ствола: модель смотрит вверх по своей Y.</summary>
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

        /// <summary>Как глубоко вершины головы ушли под верх коробки торса, вдоль его оси, в метрах.</summary>
        private static float HeadDepthIn(Renderer torso, Renderer head)
        {
            Bounds local = torso.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = torso.transform.lossyScale.y;
            float deepest = 0f;

            foreach (Vector3 vertex in head.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                Vector3 inTorso = torso.transform.InverseTransformPoint(head.transform.TransformPoint(vertex));
                bool isInside = local.Contains(inTorso);

                if (isInside)
                    deepest = Mathf.Max(deepest, (local.max.y - inTorso.y) * scale);
            }

            return deepest;
        }

        /// <summary>Насколько глубоко куб кисти зашёл в коробку меша части, в метрах; отрицательное — снаружи.</summary>
        /// <remarks>Глубина меряется в осях части: наклонённый торс остаётся коробкой, а не раздутыми мировыми границами.</remarks>
        private static float PenetrationOf(Renderer hand, Renderer part)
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

        private static void AssertInside(Vector3 point, BodyBox box, string what)
        {
            Vector3 local = point - (Vector3)box.Center;
            Vector3 half = (Vector3)box.Size * 0.5f;

            Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(half.x), what + ": " + point);
            Assert.That(Mathf.Abs(local.y), Is.LessThanOrEqualTo(half.y), what + ": " + point);
            Assert.That(Mathf.Abs(local.z), Is.LessThanOrEqualTo(half.z), what + ": " + point);
        }
    }
}
