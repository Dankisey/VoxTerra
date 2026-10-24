using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StrikeTrackTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        private const ushort KATANA_WEAPON_ID = 1;
        private const int SAMPLES = 120;
        private const float SCALE = 1f;

        private const float ALLOWED_PENETRATION = 0.03f;

        private const float MAX_CHAIN_HAND_GAP = 0.01f;
        private const float MAX_CHAIN_BLADE_DEGREES = 1f;

        private const float MAX_FINISH_HAND_DRIFT = 0.05f;
        private const float MAX_FINISH_BLADE_DEGREES = 5f;

        private const ushort FIRST_STRIKE_ANIMATION_ID = 1;

        private const ushort PARRY_ABILITY_ID = 9;

        private const float MIN_FINISH_SPREAD_DEGREES = 30f;

        private const float HIP_HEIGHT = 0.5f;
        private const float LEG_REACH = HIP_HEIGHT * 1.85f;
        private const float FOOT_CLEARANCE = HIP_HEIGHT * 0.35f;

        private const float MIN_REACH_SHARE = 0.6f;

        private const float MIN_SHEATHE_HOLD_SHARE = 0.25f;
        private const float MIN_SHEATHE_HOLD_TICKS = 9f;

        private readonly CombatActionPhase[] _phaseOrder =
        {
            CombatActionPhase.Windup,
            CombatActionPhase.Active,
            CombatActionPhase.Recovery,
            CombatActionPhase.Finish
        };
        private readonly ActionTrackPoses _actionTrackPoses;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StrikeTrackTests()
        {
            _actionTrackPoses = _testComposition.Get<ActionTrackPoses>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
        }

        [Test]
        public void Asset_BladeNeverEntersBodyAlongWholeStrike()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            HashSet<StrikeAnimation> armed = ArmedStrikes(LoadCombat(), presentation);

            foreach (StrikeAnimation animation in AllStrikes(presentation))
            {
                if (animation.HasMotion == false)
                    continue;

                bool withBlade = armed.Contains(animation);

                AssertPhaseIsClear(animation, CombatActionPhase.Windup, withBlade);
                AssertPhaseIsClear(animation, CombatActionPhase.Active, withBlade);
                AssertPhaseIsClear(animation, CombatActionPhase.Recovery, withBlade);
                AssertPhaseIsClear(animation, CombatActionPhase.Finish, withBlade);
            }
        }

        [Test]
        public void Asset_DrivenFootStaysWithinTheLeg()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            foreach (StrikeAnimation animation in AllStrikes(presentation))
            {
                if (animation.HasMotion == false || _actionTrackPoses.TryGetDrivenFoot(animation.Track, out PosePart drivenFoot) == false)
                    continue;

                foreach (CombatActionPhase phase in _phaseOrder)
                {
                    for (int index = 0; index <= SAMPLES; index++)
                    {
                        float3 foot = _actionTrackPoses.SampleStrike(animation.Track, phase, (float)index / SAMPLES)[(int)drivenFoot].Point;
                        string where = "Pose " + animation.name + ", " + phase;

                        Assert.That(
                            math.distance(foot, new float3(0f, HIP_HEIGHT, 0f)),
                            Is.LessThanOrEqualTo(LEG_REACH),
                            where + ": foot is farther from pelvis than leg length"
                        );
                    }
                }
            }
        }

        [Test]
        public void Asset_PhasesChainWithoutJumps()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);
            PosePartSample previous = default(PosePartSample);
            string previousName = null;

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.HasMotion, Is.True, "Strike " + index + " has no motion");

                foreach (CombatActionPhase phase in _phaseOrder)
                {
                    string name = "strike " + (index + 1) + ", " + phase;

                    if (previous.IsPosed)
                        AssertSamePose(previous, StartOf(animation, phase), previousName + " -> " + name);

                    previous = EndOf(animation, phase);
                    previousName = name;
                }
            }

            StrikeAnimation first = StrikeOf(presentation, katana, 0);
            AssertSamePose(previous, StartOf(first, CombatActionPhase.Windup), previousName + " -> combo restart");
        }

        [Test]
        public void Asset_OnlyTheLastStrikeSheathesTheBlade()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);
            int last = katana.Strikes.Count - 1;

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.SheathesOnFinish, Is.EqualTo(index == last), "strike " + (index + 1) + ": sheathing is misplaced");
                Assert.That(animation.DrawsFromSheath, Is.EqualTo(index == 0), "strike " + (index + 1) + ": drawing is misplaced");
            }
        }

        [Test]
        public void Asset_EveryStrikeFinishesInItsOwnPose()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);
            float3[] blades = new float3[katana.Strikes.Count];

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                StrikeAnimation animation = StrikeOf(presentation, katana, index);

                blades[index] = EndOf(animation, CombatActionPhase.Finish).WeaponDirection;
            }

            for (int left = 0; left < blades.Length; left++)
            {
                for (int right = left + 1; right < blades.Length; right++)
                {
                    float degrees = math.degrees(math.acos(math.clamp(math.dot(blades[left], blades[right]), -1f, 1f)));

                    Assert.That(
                        degrees,
                        Is.GreaterThan(MIN_FINISH_SPREAD_DEGREES),
                        "Strikes " + (left + 1) + " and " + (right + 1) + " end in the same pose"
                    );
                }
            }
        }

        [Test]
        public void Asset_FinishHoldsThePoseBeforeAnythingMoves()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            foreach (StrikeAnimation animation in AllStrikes(presentation))
            {
                if (animation.HasMotion == false)
                    continue;

                PoseTrackPhase finish = _actionTrackPoses.StrikePhaseOf(animation.Track, CombatActionPhase.Finish);

                if (animation.SheathesOnFinish)
                {
                    Assert.That(
                        finish.HoldShare,
                        Is.GreaterThan(MIN_SHEATHE_HOLD_SHARE),
                        "Pose " + animation.name + ": sheathing starts before the pose has time to hold"
                    );

                    continue;
                }

                PosePartSample from = StartOf(animation, CombatActionPhase.Finish);
                PosePartSample to = EndOf(animation, CombatActionPhase.Finish);
                float hand = math.distance(from.Point, to.Point);
                float blade = DegreesBetween(from.WeaponDirection, to.WeaponDirection);

                Assert.That(hand, Is.LessThan(MAX_FINISH_HAND_DRIFT), "Pose " + animation.name + ": hand moved during hold");
                Assert.That(blade, Is.LessThan(MAX_FINISH_BLADE_DEGREES), "Pose " + animation.name + ": blade turned during hold");
            }
        }

        [Test]
        public void Asset_SheathingStrikeHoldsItsPoseLongEnough()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);

                if (animation.SheathesOnFinish == false)
                    continue;

                float heldTicks = action.FinishTicks * _actionTrackPoses.StrikePhaseOf(animation.Track, CombatActionPhase.Finish).HoldShare;

                Assert.That(heldTicks, Is.GreaterThan(MIN_SHEATHE_HOLD_TICKS), "strike " + (index + 1) + ": pose holds too briefly");
            }
        }

        [Test]
        public void Asset_FirstStrikeEndsHighWithTheBladeUp()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            StrikeAnimation animation = FirstKatanaStrike(presentation);

            PosePartSample finish = EndOf(animation, CombatActionPhase.Finish);
            PosePartSample start = StartOf(animation, CombatActionPhase.Windup);

            Assert.That(finish.Point.y, Is.GreaterThan(start.Point.y + 0.3f), "First strike ends no higher than it started");
            Assert.That(finish.WeaponDirection.y, Is.GreaterThan(0.95f), "Katana does not point up in the final pose");
        }

        [Test]
        public void Asset_EveryAbilityHasItsOwnMotion()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            Assert.That(abilities.Count, Is.GreaterThan(0), "Catalog has no abilities");

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];

                StrikeAnimation animation = StrikeOf(presentation, ability);
                Assert.That(animation.HasMotion, Is.True, "Ability " + ability.Id + " has no motion");
            }
        }

        [Test]
        public void Asset_AbilityStartsAndEndsInTheGuardPose()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();

            StrikeAnimation first = FirstKatanaStrike(presentation);

            PosePartSample guard = StartOf(first, CombatActionPhase.Windup);
            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];

                StrikeAnimation animation = StrikeOf(presentation, ability);

                string name = "Ability " + ability.Id;

                AssertSamePose(guard, StartOf(animation, CombatActionPhase.Windup), name + ": ability entry");
                AssertSamePose(EndOf(animation, CombatActionPhase.Windup), StartOf(animation, CombatActionPhase.Active), name + ", windup -> active");
                AssertSamePose(EndOf(animation, CombatActionPhase.Active), StartOf(animation, CombatActionPhase.Recovery), name + ", active -> recovery");
                AssertSamePose(EndOf(animation, CombatActionPhase.Recovery), guard, name + ": ability exit");
                AssertSamePose(EndOf(animation, CombatActionPhase.Recovery), StartOf(animation, CombatActionPhase.Finish), name + ", recovery -> hold");
                AssertSamePose(StartOf(animation, CombatActionPhase.Finish), EndOf(animation, CombatActionPhase.Finish), name + ", hold");
            }
        }

        [Test]
        public void Asset_ParryHoldsTheBladeAcrossTheFrontWithBothHands()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            AbilityDefinition parry = LoadCombat().Definitions.AbilityById(PARRY_ABILITY_ID);

            StrikeAnimation animation = StrikeOf(presentation, parry);

            Assert.That(animation.DrawsFromSheath, Is.True, "Parry catches a hit without a blade in hand");
            Assert.That(_actionTrackPoses.PosesFreeHand(animation.Track), Is.True, "Other hand does not support the blade");

            for (int index = 0; index <= SAMPLES; index++)
            {
                PosePartSample[] samples = _actionTrackPoses.SampleStrike(animation.Track, CombatActionPhase.Active, (float)index / SAMPLES);
                PosePartSample hand = samples[(int)PosePart.WeaponHand];
                PosePartSample freeHand = samples[(int)PosePart.FreeHand];
                string where = "Parry, t=" + (float)index / SAMPLES;

                Assert.That(math.abs(hand.WeaponDirection.y), Is.LessThan(0.2f), where + ": blade is not horizontal");
                Assert.That(math.abs(hand.WeaponDirection.x), Is.GreaterThan(0.9f), where + ": blade is not sideways");
                Assert.That(hand.Point.z, Is.GreaterThan(0.3f), where + ": grip hand is not forward");
                Assert.That(freeHand.Point.z, Is.GreaterThan(0.3f), where + ": other hand is not forward");
                Assert.That(
                    DistanceToBlade(hand, freeHand.Point),
                    Is.LessThan(0.12f),
                    where + ": other hand is not on the blade"
                );
            }
        }

        private float DistanceToBlade(in PosePartSample hand, float3 point)
        {
            float3 blade = _testComposition.Get<ActionTrackPoses>().TipOf(hand) - hand.Point;
            float length = math.lengthsq(blade);

            if (length < math.EPSILON)
                return math.distance(point, hand.Point);

            float t = math.saturate(math.dot(point - hand.Point, blade) / length);

            return math.distance(point, hand.Point + blade * t);
        }

        private Dictionary<StrikeAnimation, float> ConeRadiiOfDirectedStrikes(
            CombatCatalog combat,
            ActionPresentationCatalog presentation
        )
        {
            Dictionary<StrikeAnimation, float> strikes = new Dictionary<StrikeAnimation, float>();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
                strikes[StrikeOf(presentation, katana, index)] = _testComposition.Get<StrikeVolumeFinder>().FindFirst(katana.StrikeActionAt(index)).Radius;

            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];
                StrikeAnimation animation = StrikeOf(presentation, ability);

                if (animation.HasMotion == false || _testComposition.Get<ActionTrackPoses>().HasDrivenFoot(animation.Track) == false)
                    continue;

                if (ability.Instructions[0].Targeting is TargetsInVolumeCombatTargetingData volume && volume.Volume != null)
                    strikes[animation] = volume.Volume.Radius;
            }

            return strikes;
        }

        private HashSet<StrikeAnimation> ArmedStrikes(CombatCatalog combat, ActionPresentationCatalog presentation)
        {
            HashSet<StrikeAnimation> armed = new HashSet<StrikeAnimation>();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
                armed.Add(StrikeOf(presentation, katana, index));

            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                StrikeAnimation animation = StrikeOf(presentation, abilities[index]);

                if (animation.DrawsFromSheath)
                    armed.Add(animation);
            }

            return armed;
        }

        private void AssertSamePose(in PosePartSample left, in PosePartSample right, string where)
        {
            Assert.That(
                math.distance(left.Point, right.Point),
                Is.LessThan(MAX_CHAIN_HAND_GAP),
                where + ": hand jumps between phases"
            );

            float degrees = DegreesBetween(left.WeaponDirection, right.WeaponDirection);

            Assert.That(degrees, Is.LessThan(MAX_CHAIN_BLADE_DEGREES), where + ": blade jumps between phases");
        }

        private PosePartSample StartOf(StrikeAnimation animation, CombatActionPhase phase)
        {
            return _testComposition.Get<ActionTrackPoses>().SampleStrike(animation.Track, phase, 0f)[(int)PosePart.WeaponHand];
        }

        private PosePartSample EndOf(StrikeAnimation animation, CombatActionPhase phase)
        {
            return _testComposition.Get<ActionTrackPoses>().SampleStrike(animation.Track, phase, 1f)[(int)PosePart.WeaponHand];
        }

        private float DegreesBetween(float3 left, float3 right)
        {
            return math.degrees(math.acos(math.clamp(math.dot(left, right), -1f, 1f)));
        }

        [Test]
        public void Asset_ActivePhasePointsForward()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            Dictionary<StrikeAnimation, float> directed = ConeRadiiOfDirectedStrikes(LoadCombat(), presentation);

            foreach (KeyValuePair<StrikeAnimation, float> pair in directed)
            {
                StrikeAnimation animation = pair.Key;

                if (animation.HasMotion == false)
                    continue;

                float reach = 0f;
                bool hasDrivenFoot = _actionTrackPoses.TryGetDrivenFoot(animation.Track, out PosePart drivenFoot);

                for (int index = 0; index <= SAMPLES; index++)
                {
                    PosePartSample[] samples = _actionTrackPoses.SampleStrike(animation.Track, CombatActionPhase.Active, (float)index / SAMPLES);
                    float3 point = hasDrivenFoot
                        ? samples[(int)drivenFoot].Point
                        : _actionTrackPoses.TipOf(samples[(int)PosePart.WeaponHand]);

                    if (point.z <= 0f)
                        continue;

                    if (math.abs(math.degrees(math.atan2(point.x, point.z))) > 45f)
                        continue;

                    reach = math.max(reach, math.length(new float2(point.x, point.z)));
                }

                Assert.That(
                    reach,
                    Is.GreaterThanOrEqualTo(pair.Value * MIN_REACH_SHARE),
                    "Pose " + animation.name + ": strike does not move forward along its cone " + pair.Value
                );

                if (hasDrivenFoot == false)
                    continue;

                Assert.That(
                    pair.Value,
                    Is.GreaterThanOrEqualTo(reach),
                    "Pose " + animation.name + ": motion extends beyond its cone " + pair.Value
                );
            }
        }

        [Test]
        public void Asset_HitConeMatchesBladeReach()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.HasMotion, Is.True, "Strike " + index + " has no motion");

                float reach = ForwardTipReachInActivePhaseOf(animation.Track);
                float coneRadius = _strikeVolumeFinder.FindFirst(action).Radius;

                Assert.That(
                    coneRadius,
                    Is.EqualTo(reach).Within(0.06f),
                    "Strike " + index + ": cone " + coneRadius + " versus reach " + reach
                );
            }
        }

        private float ForwardTipReachInActivePhaseOf(PoseTrack track)
        {
            float reach = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                PosePartSample[] samples = _testComposition.Get<ActionTrackPoses>().SampleStrike(track, CombatActionPhase.Active, (float)index / SAMPLES);
                float3 tip = _testComposition.Get<ActionTrackPoses>().TipOf(samples[(int)PosePart.WeaponHand]);

                if (tip.z <= 0f || math.abs(math.degrees(math.atan2(tip.x, tip.z))) > 60f)
                    continue;

                reach = math.max(reach, math.length(new float2(tip.x, tip.z)));
            }

            return reach;
        }

        private IEnumerable<StrikeAnimation> AllStrikes(ActionPresentationCatalog presentation)
        {
            CombatCatalog combat = LoadCombat();

            for (int index = 0; index < presentation.Actions.Count; index++)
            {
                ActionPresentation entry = presentation.Actions[index];
                bool isPlayerStrike = entry?.Pose is StrikeAnimation && IsPlayerAction(combat, entry.Action);

                if (isPlayerStrike)
                    yield return (StrikeAnimation)entry.Pose;
            }
        }

        private bool IsPlayerAction(CombatCatalog combat, CombatActionDefinition action)
        {
            if (action is AbilityDefinition)
                return true;

            foreach (WeaponDefinition weapon in combat.Definitions.Weapons)
            {
                if (weapon is MeleeWeaponDefinition melee == false)
                    continue;

                for (int index = 0; index < melee.Strikes.Count; index++)
                {
                    if (melee.StrikeActionAt(index) == action)
                        return true;
                }
            }

            return false;
        }

        private StrikeAnimation StrikeOf(ActionPresentationCatalog presentation, MeleeWeaponDefinition weapon, int comboIndex)
        {
            Assert.That(
                presentation.TryGetStrike(weapon, comboIndex, out StrikeAnimation strike),
                Is.True,
                "Strike " + comboIndex + " has no presentation entry"
            );

            return strike;
        }

        private StrikeAnimation StrikeOf(ActionPresentationCatalog presentation, AbilityDefinition ability)
        {
            Assert.That(
                presentation.TryGetAbility(ability, out StrikeAnimation strike),
                Is.True,
                "Ability " + ability.Id + ": no presentation entry"
            );

            return strike;
        }

        private StrikeAnimation FirstKatanaStrike(ActionPresentationCatalog presentation)
        {
            return StrikeOf(presentation, LoadCombat().Definitions.MeleeWeaponById(KATANA_WEAPON_ID), 0);
        }

        private void AssertPhaseIsClear(StrikeAnimation animation, CombatActionPhase phase, bool withBlade)
        {
            float worst = 0f;
            float worstAt = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                float t = (float)index / SAMPLES;
                float depth = _testComposition.Get<ActionTrackPoses>().StrikePenetration(_testComposition.Get<ActionTrackPoses>().SampleStrike(animation.Track, phase, t),
                    SCALE,
                    withBlade
                );

                if (depth > worst)
                {
                    worst = depth;
                    worstAt = t;
                }
            }

            Assert.That(
                worst,
                Is.LessThan(ALLOWED_PENETRATION),
                "Pose " + animation.name + ", phase " + phase + ": blade penetrates the body by " + worst + " m at t=" + worstAt
            );
        }

        private ActionPresentationCatalog LoadPresentation()
        {
            ActionPresentationCatalog catalog =
                AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, PRESENTATION_CATALOG_PATH);

            return catalog;
        }

        private CombatCatalog LoadCombat()
        {
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, COMBAT_CATALOG_PATH);

            return catalog;
        }
    }
}
