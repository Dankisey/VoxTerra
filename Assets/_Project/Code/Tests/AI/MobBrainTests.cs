using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.AI.Conditions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobBrainTests
    {
        private const uint TICK = 1000u;
        private const uint MOB_ID = 7u;
        private const int WORLD_SEED = 12345;
        private const float BITE_REACH = 1.8f;
        private const float LEASH = 128f;
        private const float WANDER_RADIUS = 8f;
        private const int IDLE_MIN_TICKS = 60;
        private const int IDLE_MAX_TICKS = 150;

        private CombatCatalog _catalog;
        private StatusDefinition _shield;
        private MobBehaviourDefinition _wolf;
        private MobBrain _brain;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobBehaviourDefinition.MobBehaviourDefinitionCreator _mobBehaviourDefinitionCreator;
        private readonly MobBehaviourValidator _mobBehaviourValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobBrainTests()
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobBehaviourDefinitionCreator = _testComposition.Get<MobBehaviourDefinition.MobBehaviourDefinitionCreator>();
            _mobBehaviourValidator = _testComposition.Get<MobBehaviourValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _shield = _mobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions);
            _wolf = _mobBehaviourDefaults.CreateWolf(_shield);
            _brain = new MobBrain();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_wolf);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void NewCreature_StartsInTheFirstStateAndStops()
        {
            MobDecision decision = _brain.Decide(_wolf, MobBrain.NOT_STARTED, 0u, Calm());

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.IDLE));
            Assert.That(decision.EnteredAtTick, Is.EqualTo(TICK));
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
        }

        [Test]
        public void Idle_SeeingAnEnemy_StartsTheChase()
        {
            MobDecision decision = DecideIn(MobBehaviourDefaults.IDLE, Hunting(new float3(10f, 0f, 0f)));

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.CHASE));
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal, Is.EqualTo(new float3(10f, 0f, 0f)));
        }

        [Test]
        public void Idle_StandsShorterThanTheShortestPause_AndWandersAfterTheLongest()
        {
            MobDecision early = DecideIn(MobBehaviourDefaults.IDLE, Calm(), TICK - (IDLE_MIN_TICKS - 1));
            MobDecision late = DecideIn(MobBehaviourDefaults.IDLE, Calm(), TICK - IDLE_MAX_TICKS);

            Assert.That(NameOf(early), Is.EqualTo(MobBehaviourDefaults.IDLE));
            Assert.That(NameOf(late), Is.EqualTo(MobBehaviourDefaults.WANDER));
        }

        [Test]
        public void Wander_PicksTheSameSpotForTheSameKey_NearHome()
        {
            MobSituation situation = Calm();
            situation.HasHome = true;
            situation.Home = new float3(100f, 20f, -50f);

            MobDecision first = DecideIn(MobBehaviourDefaults.IDLE, situation, TICK - IDLE_MAX_TICKS);
            MobDecision second = DecideIn(MobBehaviourDefaults.IDLE, situation, TICK - IDLE_MAX_TICKS);
            float3 offset = first.Goal - situation.Home;

            Assert.That(NameOf(first), Is.EqualTo(MobBehaviourDefaults.WANDER));
            Assert.That(first.Goal, Is.EqualTo(second.Goal));
            Assert.That(math.abs(offset.x), Is.LessThanOrEqualTo(WANDER_RADIUS));
            Assert.That(math.abs(offset.z), Is.LessThanOrEqualTo(WANDER_RADIUS));
            Assert.That(first.SpeedShare, Is.LessThan(1f));
        }

        [Test]
        public void Wander_PicksAnotherSpotAnotherTime()
        {
            HashSet<float3> spots = new HashSet<float3>();

            for (uint tick = TICK; tick < TICK + 10u; tick++)
            {
                MobSituation situation = Calm();
                situation.Tick = tick;
                spots.Add(DecideIn(MobBehaviourDefaults.IDLE, situation, tick - IDLE_MAX_TICKS).Goal);
            }

            Assert.That(spots.Count, Is.GreaterThan(5));
        }

        [Test]
        public void Wander_Arriving_GoesIdle()
        {
            MobSituation situation = Calm();
            situation.HasArrived = true;

            Assert.That(NameOf(DecideIn(MobBehaviourDefaults.WANDER, situation)), Is.EqualTo(MobBehaviourDefaults.IDLE));
        }

        [Test]
        public void Chase_EnemyInReach_StartsTheAttack()
        {
            MobDecision decision = DecideIn(MobBehaviourDefaults.CHASE, Hunting(new float3(0f, 0f, BITE_REACH - 0.1f)));

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(decision.WantsAttack, Is.True);
            Assert.That(decision.AttackYaw, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Chase_ForgottenEnemy_GoesIdle()
        {
            Assert.That(NameOf(DecideIn(MobBehaviourDefaults.CHASE, Calm())), Is.EqualTo(MobBehaviourDefaults.IDLE));
        }

        [Test]
        public void Chase_LostSight_RunsToTheLastSeenPlace()
        {
            MobSituation situation = Hunting(new float3(6f, 0f, 6f));
            situation.SeesTarget = false;

            MobDecision decision = DecideIn(MobBehaviourDefaults.CHASE, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.CHASE));
            Assert.That(decision.Goal, Is.EqualTo(new float3(6f, 0f, 6f)));
        }

        [Test]
        public void Chase_BeyondTheLeash_ReturnsHomeForgettingTheEnemy()
        {
            MobSituation situation = Hunting(new float3(LEASH + 10f, 0f, 0f));
            situation.Position = new float3(LEASH + 1f, 0f, 0f);
            situation.HasHome = true;
            situation.Home = float3.zero;

            MobDecision decision = DecideIn(MobBehaviourDefaults.CHASE, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.RETURN_HOME));
            Assert.That(decision.ForgetsTarget, Is.True);
            Assert.That(decision.Goal, Is.EqualTo(float3.zero));
            Assert.That(_brain.IgnoresEnemies(_wolf, decision.StateIndex), Is.True);
            Assert.That(decision.ApplyStatusId, Is.EqualTo(_shield.Id), "Shielded on the way home");
            Assert.That(decision.HealsFully, Is.False);
        }

        [Test]
        public void Chase_CreatureWithoutHome_KeepsChasingAtAnyDistance()
        {
            MobSituation situation = Hunting(new float3(LEASH * 10f, 0f, 0f));
            situation.Position = new float3(LEASH * 9f, 0f, 0f);

            Assert.That(NameOf(DecideIn(MobBehaviourDefaults.CHASE, situation)), Is.EqualTo(MobBehaviourDefaults.CHASE));
        }

        [Test]
        public void Attack_EnemyStepsAway_ChasesAgain()
        {
            MobDecision decision = DecideIn(MobBehaviourDefaults.ATTACK, Hunting(new float3(0f, 0f, 3.5f)));

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.CHASE));
        }

        [Test]
        public void Attack_BusyWithThePreviousBite_DoesNotRequestAnother()
        {
            MobSituation situation = Hunting(new float3(0f, 0f, 1f));
            situation.CanStartAttack = false;

            MobDecision decision = DecideIn(MobBehaviourDefaults.ATTACK, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void Attack_EnemyOnlyRemembered_DoesNotBiteTheAir()
        {
            MobSituation situation = Hunting(new float3(0f, 0f, 1f));
            situation.SeesTarget = false;

            Assert.That(DecideIn(MobBehaviourDefaults.ATTACK, situation).WantsAttack, Is.False);
        }

        [Test]
        public void ReturnHome_Arriving_GoesIdle()
        {
            MobSituation situation = Calm();
            situation.HasHome = true;
            situation.HasArrived = true;

            MobDecision decision = DecideIn(MobBehaviourDefaults.RETURN_HOME, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.IDLE));
            Assert.That(decision.DispelStatusId, Is.EqualTo(_shield.Id), "The shield is removed at home");
            Assert.That(decision.HealsFully, Is.True, "Full health at home");
        }

        [Test]
        public void ReturnHome_IgnoresAnEnemyOnTheWay()
        {
            MobSituation situation = Hunting(new float3(1f, 0f, 0f));
            situation.HasHome = true;
            situation.Home = new float3(20f, 0f, 0f);

            Assert.That(NameOf(DecideIn(MobBehaviourDefaults.RETURN_HOME, situation)), Is.EqualTo(MobBehaviourDefaults.RETURN_HOME));
        }

        [Test]
        public void CreatureWithoutHome_NeitherShieldsNorHeals()
        {
            MobSituation situation = Hunting(new float3(LEASH * 3f, 0f, 0f));
            MobDecision enter = _brain.Decide(_wolf, _wolf.IndexOfKey(MobBehaviourDefaults.RETURN_HOME), TICK, situation);

            Assert.That(enter.ApplyStatusId, Is.Zero);
            Assert.That(enter.HealsFully, Is.False);
        }

        [Test]
        public void Chase_EnemyOutOfReach_LooksForAWay()
        {
            MobSituation situation = Hunting(new float3(0f, 3f, 6f));
            situation.TargetReach = MobTargetReach.Unreachable;

            Assert.That(NameOf(DecideIn(MobBehaviourDefaults.CHASE, situation)), Is.EqualTo(MobBehaviourDefaults.FIND_WAY));
        }

        [Test]
        public void LookForAWay_TriesTheEnemyThenSpotsAroundThem()
        {
            float3 enemy = new float3(10f, 3f, 6f);
            MobSituation situation = Hunting(enemy);
            situation.TargetReach = MobTargetReach.Unreachable;

            MobDecision tryEnemy = DecideIn(MobBehaviourDefaults.FIND_WAY, situation, TICK - 10u);
            MobDecision trySpot = DecideIn(MobBehaviourDefaults.FIND_WAY, situation, TICK - 80u);
            float3 offset = trySpot.Goal - enemy;

            Assert.That(NameOf(trySpot), Is.EqualTo(MobBehaviourDefaults.FIND_WAY));
            Assert.That(tryEnemy.Goal, Is.EqualTo(enemy), "An even step paths to the enemy again");
            Assert.That(trySpot.Goal, Is.Not.EqualTo(enemy), "An odd step paths to a nearby point");
            Assert.That(math.abs(offset.x), Is.LessThanOrEqualTo(5f));
            Assert.That(math.abs(offset.z), Is.LessThanOrEqualTo(5f));
        }

        [Test]
        public void LookForAWay_EnemyJumpedElsewhere_SearchesAroundTheNewPlace()
        {
            MobSituation situation = Hunting(new float3(40f, 3f, 40f));
            situation.TargetReach = MobTargetReach.Unknown;

            MobDecision decision = DecideIn(MobBehaviourDefaults.FIND_WAY, situation, TICK - 80u);

            Assert.That(math.distance(decision.Goal.xz, new float2(40f, 40f)), Is.LessThanOrEqualTo(7.1f));
        }

        [Test]
        public void LookForAWay_PathFound_ChasesAgain()
        {
            MobSituation situation = Hunting(new float3(0f, 0f, 6f));
            situation.TargetReach = MobTargetReach.Reachable;

            Assert.That(NameOf(DecideIn(MobBehaviourDefaults.FIND_WAY, situation)), Is.EqualTo(MobBehaviourDefaults.CHASE));
        }

        [Test]
        public void LookForAWay_AfterTwentySeconds_GivesUpAndStopsNoticingTheEnemy()
        {
            MobSituation situation = Hunting(new float3(0f, 3f, 6f));
            situation.TargetReach = MobTargetReach.Unreachable;
            situation.TargetNetworkId = 42u;

            MobDecision decision = DecideIn(MobBehaviourDefaults.FIND_WAY, situation, TICK - 600u);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.GIVE_UP));
            Assert.That(decision.ForgetsTarget, Is.True);
            Assert.That(decision.IgnoredTargetId, Is.EqualTo(42u));
            Assert.That(decision.IgnoreTicks, Is.GreaterThan(0));
        }

        [Test]
        public void StayingInAState_DoesNotEnterItAgain()
        {
            MobSituation situation = Calm();
            situation.HasHome = true;

            MobDecision decision = DecideIn(MobBehaviourDefaults.WANDER, situation, TICK - 5u);

            Assert.That(decision.EnteredAtTick, Is.EqualTo(TICK - 5u));
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Keep));
        }

        [Test]
        public void NextDecision_FallsOnTicksSpreadByNetworkId()
        {
            const int period = 10;
            HashSet<uint> ticks = new HashSet<uint>();

            for (uint networkId = 1u; networkId <= period; networkId++)
            {
                uint next = _brain.NextDecisionTick(TICK, networkId, period);

                Assert.That(next, Is.GreaterThan(TICK));
                Assert.That(next, Is.LessThanOrEqualTo(TICK + period));
                Assert.That((next + networkId) % period, Is.Zero);
                ticks.Add(next);
            }

            Assert.That(ticks.Count, Is.EqualTo(period));
        }

        [Test]
        public void Validator_RejectsATransitionToAStateThatIsNotThere()
        {
            MobBehaviourDefinition broken = _mobBehaviourDefinitionCreator.Create(new MobStateData("Idle", new IdleActivityData(), new MobTransitionData("Nowhere", new HasTargetConditionData()))
            );
            List<string> errors = new List<string>();
            _mobBehaviourValidator.Validate(broken, "test", errors);
            Object.DestroyImmediate(broken);

            Assert.That(errors, Has.Some.Contains("state missing from this behavior"));
        }

        [Test]
        public void Validator_AcceptsTheWolf()
        {
            List<string> errors = new List<string>();
            _mobBehaviourValidator.Validate(_wolf, "wolf", errors);

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        private MobDecision DecideIn(string stateName, MobSituation situation, uint enteredAtTick = TICK - 1u)
        {
            return _brain.Decide(_wolf, _wolf.IndexOfKey(stateName), enteredAtTick, situation);
        }

        private string NameOf(MobDecision decision)
        {
            return _wolf.StateAt(decision.StateIndex).Name;
        }

        private MobSituation Calm()
        {
            return new MobSituationTestAttacks().WithReadyAttack(
                new MobSituation
            {
                Tick = TICK,
                WorldSeed = WORLD_SEED,
                NetworkId = MOB_ID,
                Position = float3.zero,
                HealthShare = 1f,
                CanStartAttack = true,
                HasAttackPermission = true
            },
                MobAttackOption.DEFAULT_MAX_DISTANCE);
        }

        private MobSituation Hunting(float3 enemy)
        {
            MobSituation situation = Calm();
            situation.HasTarget = true;
            situation.SeesTarget = true;
            situation.TargetPosition = enemy;

            return situation;
        }
    }
}
