using System.Collections.Generic;
using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.AI.Conditions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class PackBrainTests
    {
        private const uint TICK = 1000u;
        private const uint MOB_ID = 7u;
        private const float WAIT_DISTANCE = 4f;
        private const float WAIT_MARGIN = 0.5f;
        private const float BOUNDARY_STEP = 0.01f;
        private const float TINY_OFFSET = 0.001f;
        private const float LEASH_DISTANCE = 128f;
        private const float DISTANCE_TOLERANCE = 0.0001f;

        private MobBehaviourDefinition _wolf;
        private MobBrain _brain;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PackBrainTests()
        {
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
        }

        [SetUp]
        public void SetUp()
        {
            _wolf = _mobBehaviourDefaults.CreateWolf(null);
            _brain = new MobBrain();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_wolf);
        }

        [TestCase(MobBehaviourDefaults.CHASE)]
        [TestCase(MobBehaviourDefaults.ATTACK)]
        [TestCase(MobBehaviourDefaults.FIND_WAY)]
        public void NoPermission_CombatStateWaitsAndStepsAway(string state)
        {
            MobSituation situation = Hunting();

            MobDecision decision = DecideIn(state, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(decision.WantsAttack, Is.False);
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(math.distance(decision.Goal.xz, situation.TargetPosition.xz), Is.EqualTo(WAIT_DISTANCE).Within(DISTANCE_TOLERANCE));
            Assert.That(decision.Goal.z, Is.LessThan(situation.Position.z), "A waiting mob backs away from the enemy");
        }

        [TestCase(MobBehaviourDefaults.CHASE)]
        [TestCase(MobBehaviourDefaults.ATTACK)]
        [TestCase(MobBehaviourDefaults.FIND_WAY)]
        [TestCase(MobBehaviourDefaults.WAIT_ATTACK)]
        public void BeyondTheLeash_HomeHasPriorityOverTheQueue(string state)
        {
            MobSituation situation = Hunting();
            situation.HasHome = true;
            situation.Position = new float3(LEASH_DISTANCE + 1f, 0f, 0f);
            situation.TargetPosition = situation.Position + new float3(0f, 0f, 1f);

            MobDecision decision = DecideIn(state, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.RETURN_HOME));
            Assert.That(decision.ForgetsTarget, Is.True);
            Assert.That(decision.Goal, Is.EqualTo(situation.Home));
        }

        [TestCase(MobBehaviourDefaults.CHASE)]
        [TestCase(MobBehaviourDefaults.ATTACK)]
        [TestCase(MobBehaviourDefaults.FIND_WAY)]
        [TestCase(MobBehaviourDefaults.WAIT_ATTACK)]
        public void ForgottenEnemy_IdleHasPriorityOverTheQueue(string state)
        {
            MobSituation situation = Hunting();
            situation.HasTarget = false;

            MobDecision decision = DecideIn(state, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.IDLE));
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void PermissionGranted_WaitingCreatureChasesThenAttacks()
        {
            MobSituation situation = Hunting();
            situation.HasAttackPermission = true;

            MobDecision chase = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);
            MobDecision attack = _brain.Decide(_wolf, chase.StateIndex, chase.EnteredAtTick, situation);

            Assert.That(NameOf(chase), Is.EqualTo(MobBehaviourDefaults.CHASE));
            Assert.That(chase.Goal, Is.EqualTo(situation.TargetPosition));
            Assert.That(chase.WantsAttack, Is.False, "One decision makes at most one transition");
            Assert.That(NameOf(attack), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(attack.WantsAttack, Is.True);
        }

        [Test]
        public void AtWaitingDistance_CreatureStopsWithoutApproaching()
        {
            MobSituation situation = Hunting();
            situation.Position = new float3(0f, 0f, WAIT_DISTANCE + 1f);

            MobDecision decision = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);

            Assert.That(NameOf(decision), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void EnemyFarAway_WaitingCreatureApproachesTheWaitingDistance()
        {
            MobSituation situation = Hunting();
            situation.TargetPosition = new float3(0f, 0f, 20f);

            MobDecision decision = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal.z, Is.GreaterThan(situation.Position.z));
            Assert.That(decision.Goal.z, Is.LessThan(situation.TargetPosition.z));
            Assert.That(math.distance(decision.Goal.xz, situation.TargetPosition.xz), Is.EqualTo(WAIT_DISTANCE).Within(DISTANCE_TOLERANCE));
            Assert.That(decision.WantsAttack, Is.False);
        }

        [TestCase(WAIT_DISTANCE - WAIT_MARGIN - BOUNDARY_STEP, true)]
        [TestCase(WAIT_DISTANCE - WAIT_MARGIN, false)]
        [TestCase(WAIT_DISTANCE + WAIT_MARGIN, false)]
        [TestCase(WAIT_DISTANCE + WAIT_MARGIN + BOUNDARY_STEP, true)]
        public void WaitingDistanceMargin_StartsMovingOnlyOutsideTheBand(float distance, bool expectsMove)
        {
            MobSituation situation = Hunting();
            situation.Position = new float3(0f, 0f, distance);
            situation.TargetPosition = float3.zero;

            MobDecision decision = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);
            MobMoveOrder expected = expectsMove ? MobMoveOrder.GoTo : MobMoveOrder.Stop;

            Assert.That(decision.Move, Is.EqualTo(expected));
        }

        [TestCase(2f)]
        [TestCase(TINY_OFFSET)]
        public void DiagonalOffset_WaitingGoalKeepsDirectionAndDistance(float offset)
        {
            MobSituation situation = Hunting();
            situation.Position = new float3(offset, 0f, offset);
            situation.TargetPosition = float3.zero;

            MobDecision decision = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal.x, Is.EqualTo(decision.Goal.z).Within(DISTANCE_TOLERANCE));
            Assert.That(decision.Goal.x, Is.GreaterThan(situation.Position.x));
            Assert.That(math.distance(decision.Goal.xz, situation.TargetPosition.xz), Is.EqualTo(WAIT_DISTANCE).Within(DISTANCE_TOLERANCE));
        }

        [Test]
        public void EnemyLeavesTheWaitingBand_CreatureStepsAgain()
        {
            MobSituation situation = Hunting();
            situation.Position = new float3(0f, 0f, WAIT_DISTANCE);
            situation.TargetPosition = float3.zero;
            MobDecision stopped = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);
            situation.TargetPosition = new float3(0f, 0f, 2f);

            MobDecision moving = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);

            Assert.That(stopped.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(moving.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(moving.Goal.z, Is.GreaterThan(situation.Position.z));
        }

        [Test]
        public void EnemyAbove_WaitDistanceUsesTheHorizontalPlane()
        {
            MobSituation situation = Hunting();
            situation.Position.y = 2f;
            situation.TargetPosition.y = 50f;

            MobDecision decision = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal.y, Is.EqualTo(situation.Position.y));
            Assert.That(math.distance(decision.Goal.xz, situation.TargetPosition.xz), Is.EqualTo(WAIT_DISTANCE).Within(DISTANCE_TOLERANCE));
        }

        [Test]
        public void CoincidentCenters_StepAwayRepeatsByNetworkId()
        {
            HashSet<float3> goals = new HashSet<float3>();

            for (uint networkId = 1u; networkId <= 4u; networkId++)
            {
                MobSituation situation = Hunting();
                situation.NetworkId = networkId;
                situation.TargetPosition = situation.Position;
                MobDecision first = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);
                situation.Tick++;
                situation.WorldSeed++;
                MobDecision second = DecideIn(MobBehaviourDefaults.WAIT_ATTACK, situation);

                Assert.That(math.all(math.isfinite(first.Goal)), Is.True);
                Assert.That(math.distance(first.Goal.xz, situation.Position.xz), Is.EqualTo(WAIT_DISTANCE).Within(DISTANCE_TOLERANCE));
                Assert.That(second.Goal, Is.EqualTo(first.Goal));
                goals.Add(first.Goal);
            }

            Assert.That(goals.Count, Is.GreaterThan(1), "Overlapping mobs choose different directions by ID");
        }

        [Test]
        public void NoEnemy_PermissionConditionCannotAnswerEitherWay()
        {
            MobSituation situation = Hunting();
            situation.HasTarget = false;
            HasAttackPermissionConditionData condition = new HasAttackPermissionConditionData();

            Assert.That(condition.IsMet(situation), Is.False);
            Assert.That(condition.WithInvertedAnswer().IsMet(situation), Is.False);
        }

        [Test]
        public void AttackBrick_VisibleEnemyNeedsPermissionEvenWithoutQueueTransitions()
        {
            MobSituation situation = Hunting();
            AttackActivityData activity = new AttackActivityData(1.2f);
            MobDecision denied = new MobDecision();
            activity.Act(situation, ref denied);
            situation.HasAttackPermission = true;
            MobDecision allowed = new MobDecision();
            activity.Act(situation, ref allowed);

            Assert.That(denied.WantsAttack, Is.False);
            Assert.That(allowed.WantsAttack, Is.True);
        }

        private MobDecision DecideIn(string state, MobSituation situation)
        {
            return _brain.Decide(_wolf, _wolf.IndexOfKey(state), TICK - 1u, situation);
        }

        private string NameOf(MobDecision decision)
        {
            return _wolf.StateAt(decision.StateIndex).Name;
        }

        private MobSituation Hunting()
        {
            return new MobSituationTestAttacks().WithReadyAttack(
                new MobSituation
            {
                Tick = TICK,
                NetworkId = MOB_ID,
                HasTarget = true,
                SeesTarget = true,
                TargetPosition = new float3(0f, 0f, 1f),
                CanStartAttack = true,
                AttackWaitDistance = WAIT_DISTANCE
            },
                MobAttackOption.DEFAULT_MAX_DISTANCE);
        }
    }

    [TestFixture]
    public sealed class PackBehaviourSystemsTests
    {
        private const uint TICK = 1000u;
        private const uint MOB_ID = 7u;
        private const uint PACK_ID = 77u;
        private const uint TARGET_ID = 42u;
        private const uint OTHER_TARGET_ID = 43u;
        private const ushort SPECIES_ID = 1;
        private const ushort OTHER_SPECIES_ID = 2;
        private const ushort ATTACK_ID = 301;
        private const float FULL_HEALTH = 60f;

        private Contexts _contexts;
        private GameContext _game;
        private MobBehaviourDefinition _wolf;
        private CombatActionDefinition _attack;
        private MobSpeciesDefinition _species;
        private MobSpeciesDefinition _otherSpecies;
        private MobSettings _settings;
        private DecideMobBehaviourSystem _decide;
        private StartRequestedMobAttacksSystem _start;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobFactionRules _mobFactionRules;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PackBehaviourSystemsTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobFactionRules = _testComposition.Get<MobFactionRules>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _game = _contexts.game;
            _game.SetSimulationTick((int)TICK);
            _wolf = _mobBehaviourDefaults.CreateWolf(null);
            _attack = _combatActionDefinitionCreator.Create(ATTACK_ID);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, _attack);
            _otherSpecies = null;
            _species.ApplyBehaviourForAuthoring(_wolf);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _decide = new DecideMobBehaviourSystem(_contexts, _settings, new MobBrain(), new WorldSeed(),
                bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>(),
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                grabActionFinderDependency: new GrabActionFinder(),
                strikeVolumeFinderDependency: _testComposition.Get<StrikeVolumeFinder>(),
                movementStepDependency: _movementStep
            );
            _start = new StartRequestedMobAttacksSystem(_contexts, _settings,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            _game.DestroyAllEntities();
            _game.Reset();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_otherSpecies);
            Object.DestroyImmediate(_attack);
            Object.DestroyImmediate(_wolf);
        }

        [Test]
        public void PackAlert_RemembersTheOriginalPlaceAndTick()
        {
            GameEntity mob = CreateMob();
            float3 seenAt = new float3(0f, 0f, 10f);
            uint seenAtTick = TICK - 10u;
            CreateTarget(TARGET_ID, new float3(0f, 0f, 15f));
            CreatePack(TARGET_ID, seenAt, seenAtTick);

            _decide.Execute();

            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(mob.mobTarget.LastSeenPosition, Is.EqualTo(seenAt));
            Assert.That(mob.mobTarget.LastSeenTick, Is.EqualTo(seenAtTick));
            Assert.That(StateOf(mob), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(mob.mobMoveGoal.Point.z, Is.EqualTo(seenAt.z - _species.AttackWaitDistance));
        }

        [Test]
        public void ReadingAnOldAlert_DoesNotExtendMemoryOrBringAForgottenEnemyBack()
        {
            GameEntity mob = CreateMob();
            uint seenAtTick = TICK - 10u;
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), seenAtTick);
            _decide.Execute();
            uint forgottenAtTick = seenAtTick + (uint)_wolf.ForgetTargetAfterTicks + 1u;

            DecideAt(mob, forgottenAtTick);
            Assert.That(mob.hasMobTarget, Is.False);
            DecideAt(mob, forgottenAtTick + 1u);
            Assert.That(mob.hasMobTarget, Is.False);
        }

        [Test]
        public void OlderPackAlert_DoesNotReplaceThePersonalEnemy()
        {
            GameEntity mob = CreateMob();
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            CreateTarget(OTHER_TARGET_ID, new float3(10f, 0f, 0f));
            mob.AddMobTarget(OTHER_TARGET_ID, new float3(10f, 0f, 0f), TICK - 1u, false);
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), TICK - 10u);

            _decide.Execute();

            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(OTHER_TARGET_ID));
            Assert.That(mob.mobTarget.LastSeenTick, Is.EqualTo(TICK - 1u));
        }

        [Test]
        public void NewerPackAlert_ReplacesTheOlderPersonalEnemy()
        {
            GameEntity mob = CreateMob();
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            CreateTarget(OTHER_TARGET_ID, new float3(10f, 0f, 0f));
            mob.AddMobTarget(OTHER_TARGET_ID, new float3(10f, 0f, 0f), TICK - 10u, false);
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), TICK - 1u);

            _decide.Execute();

            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(mob.mobTarget.LastSeenTick, Is.EqualTo(TICK - 1u));
        }

        [Test]
        public void KnownAttacker_HasPriorityOverAnOrdinaryVisibleEnemyAndPackAlert()
        {
            GameEntity mob = CreateMob();
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            float3 seenAt = new float3(10f, 0f, 0f);
            CreateTarget(OTHER_TARGET_ID, seenAt);
            mob.AddMobSight(OTHER_TARGET_ID, seenAt);
            RecordHit(mob, TARGET_ID, new float3(0f, 0f, 10f), TICK);
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), TICK);

            _decide.Execute();

            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(mob.mobTarget.LastSeenPosition, Is.EqualTo(new float3(0f, 0f, 10f)));
            Assert.That(mob.mobTarget.LastSeenTick, Is.EqualTo(TICK));
        }

        [Test]
        public void FreshAttacker_HasPriorityOverTheNewerPackAlert()
        {
            GameEntity mob = CreateMob();
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            CreateTarget(OTHER_TARGET_ID, new float3(10f, 0f, 0f));
            RecordHit(mob, OTHER_TARGET_ID, new float3(10f, 0f, 0f), TICK - 1u);
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), TICK);

            _decide.Execute();

            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(OTHER_TARGET_ID));
            Assert.That(mob.mobTarget.LastSeenTick, Is.EqualTo(TICK - 1u));
        }

        [Test]
        public void IgnoredEnemy_PackAlertCannotRestoreItBeforeTheIgnoreEnds()
        {
            GameEntity mob = CreateMob();
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            mob.AddMobIgnoredTarget(TARGET_ID, TICK + 1u);
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), TICK);

            _decide.Execute();

            Assert.That(mob.hasMobTarget, Is.False);
            DecideAt(mob, TICK + 1u);
            Assert.That(mob.mobTarget.NetworkId, Is.EqualTo(TARGET_ID));
        }

        [Test]
        public void DeadEnemy_PackAlertDoesNotCreateATarget()
        {
            GameEntity mob = CreateMob();
            GameEntity target = CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            target.isDead = true;
            CreatePack(TARGET_ID, target.position.Value, TICK);

            _decide.Execute();

            Assert.That(mob.hasMobTarget, Is.False);
        }

        [Test]
        public void ReturnHome_PackAlertCannotRestoreAnEnemy()
        {
            GameEntity mob = CreateMob();
            mob.ReplaceMobBehaviourState(_wolf.IndexOfKey(MobBehaviourDefaults.RETURN_HOME), TICK - 1u, 0u);
            mob.AddMobTarget(TARGET_ID, new float3(0f, 0f, 10f), TICK - 1u, false);
            CreateTarget(TARGET_ID, new float3(0f, 0f, 10f));
            CreatePack(TARGET_ID, new float3(0f, 0f, 10f), TICK);

            _decide.Execute();

            Assert.That(mob.hasMobTarget, Is.False);
            Assert.That(StateOf(mob), Is.EqualTo(MobBehaviourDefaults.RETURN_HOME));
        }

        [Test]
        public void PermissionRemovedAfterTheDecision_ThePendingAttackDoesNotStart()
        {
            GameEntity mob = ReadyToAttack();
            mob.AddPackAttackPermission(TARGET_ID, TICK, false);
            _decide.Execute();
            Assert.That(mob.hasMobAttackSelfRequest, Is.True);
            mob.RemovePackAttackPermission();

            _start.Execute();

            Assert.That(mob.hasMobAttackSelfRequest, Is.False);
            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void PermissionForAnotherEnemy_PendingAttackDoesNotStart()
        {
            GameEntity mob = ReadyToAttack();
            mob.AddPackAttackPermission(OTHER_TARGET_ID, TICK, false);
            mob.AddMobAttackSelfRequest(0f, 0);

            _start.Execute();

            Assert.That(mob.hasMobAttackSelfRequest, Is.False);
            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void MatchingPermission_StartsTheAttackWithoutTakingOwnershipOfThePermission()
        {
            GameEntity mob = ReadyToAttack();
            mob.AddPackAttackPermission(TARGET_ID, TICK, false);

            _decide.Execute();
            _start.Execute();

            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack));
            Assert.That(mob.packAttackPermission.HasStarted, Is.False, "The pack system owns permission state");
            Assert.That(mob.hasMobAttackSelfRequest, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CreatureWithoutPack_StartsAnAttackWithoutPermission(bool hasZeroPackId)
        {
            GameEntity mob = ReadyToAttack();

            if (hasZeroPackId)
                mob.ReplaceMobPackId(0u);
            else
                mob.RemoveMobPackId();

            _decide.Execute();
            _start.Execute();

            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack));
            Assert.That(mob.hasPackAttackPermission, Is.False);
        }

        [Test]
        public void CompatibleMixedSpecies_ShareOneLimitAndOneTurnOrder()
        {
            _species.WithPackAttackLimit(1);
            _otherSpecies = _mobSpeciesDefinitionCreator.Create(OTHER_SPECIES_ID, _attack).WithPackAttackLimit(1);
            _otherSpecies.ApplyBehaviourForAuthoring(_wolf);
            _settings.AddSpeciesForAuthoring(_otherSpecies);
            float3 enemy = new float3(0f, 0f, 1f);
            CreateTarget(TARGET_ID, enemy);
            CreatePack(TARGET_ID, enemy, TICK);
            GameEntity first = CreateMob();
            GameEntity next = CreateMob(MOB_ID + 1u);
            GameEntity otherFirst = CreateMob(100u, OTHER_SPECIES_ID);
            GameEntity otherNext = CreateMob(101u, OTHER_SPECIES_ID);
            first.AddMobTarget(TARGET_ID, enemy, TICK, false);
            next.AddMobTarget(TARGET_ID, enemy, TICK, false);
            otherFirst.AddMobTarget(TARGET_ID, enemy, TICK, false);
            otherNext.AddMobTarget(TARGET_ID, enemy, TICK, false);
            AssignPackAttackPermissionsSystem assign = new AssignPackAttackPermissionsSystem(_contexts, _settings, new MobBrain(), new FactionPackGroupRelations(mobFactionRulesDependency: _mobFactionRules),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                packGroupRulesDependency: _testComposition.Get<PackGroupRules>());
            GameEntity[] turnOrder = { first, next, otherFirst, otherNext };

            for (int turn = 0; turn <= turnOrder.Length; turn++)
            {
                uint tick = TICK + (uint)turn;
                _game.ReplaceSimulationTick((int)tick);
                assign.Execute();
                int expected = turn % turnOrder.Length;

                for (int index = 0; index < turnOrder.Length; index++)
                {
                    Assert.That(turnOrder[index].hasPackAttackPermission, Is.EqualTo(index == expected),
                        $"Shared K=1, turn {turn}: only NetworkId {turnOrder[expected].networkId.Value} receives permission");
                }

                turnOrder[expected].ReplacePackAttackPermission(TARGET_ID, tick, true);
            }
        }

        private GameEntity CreateMob(uint networkId = MOB_ID, ushort speciesId = SPECIES_ID)
        {
            GameEntity mob = _game.CreateEntity();
            mob.isMob = true;
            mob.AddNetworkId(networkId);
            mob.AddMobSpeciesId(speciesId);
            mob.AddMobPackId(PACK_ID);
            mob.AddMobFaction(MobFaction.Creatures, 0UL, _mobFactionRules.BitOf(MobFaction.Players));
            mob.AddMobBehaviourState(_wolf.IndexOfKey(MobBehaviourDefaults.CHASE), TICK - 1u, 0u);
            mob.AddPosition(float3.zero);
            mob.AddHealth(FULL_HEALTH, FULL_HEALTH);
            mob.AddCombatActionState(_combatActionStateMachine.Idle);
            mob.isCanPerformCombatActions = true;
            mob.isCanPerformLandOnlyActions = true;

            return mob;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity target = _game.CreateEntity();
            target.isPlayer = true;
            target.AddNetworkId(networkId);
            target.AddPosition(position);
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);

            return target;
        }

        private GameEntity CreatePack(uint targetId, float3 position, uint seenAtTick)
        {
            GameEntity pack = _game.CreateEntity();
            pack.AddPackId(PACK_ID);
            pack.AddPackTarget(targetId, position, seenAtTick, false);

            return pack;
        }

        private void RecordHit(GameEntity mob, uint attackerId, float3 position, uint tick)
        {
            MobAttackerMemory hit = new MobAttackerMemory
            {
                NetworkId = attackerId,
                Position = position,
                LastKnownPositionTick = tick,
                LastHitTick = tick,
                IsProvoked = false
            };
            mob.AddMobAttackers(new[] { hit }, 0u);
            mob.AddMobAttackedBy(attackerId, position, tick, false);
        }

        private GameEntity ReadyToAttack()
        {
            GameEntity mob = CreateMob();
            float3 enemy = new float3(0f, 0f, 1f);
            CreateTarget(TARGET_ID, enemy);
            mob.AddMobTarget(TARGET_ID, enemy, TICK - 1u, false);
            mob.AddMobSight(TARGET_ID, enemy);
            mob.ReplaceMobBehaviourState(_wolf.IndexOfKey(MobBehaviourDefaults.ATTACK), TICK - 1u, 0u);

            return mob;
        }

        private void DecideAt(GameEntity mob, uint tick)
        {
            mob.ReplaceMobBehaviourState(mob.mobBehaviourState.StateIndex, mob.mobBehaviourState.EnteredAtTick, 0u);
            _game.ReplaceSimulationTick((int)tick);
            _decide.Execute();
        }

        private string StateOf(GameEntity mob)
        {
            return _wolf.StateAt(mob.mobBehaviourState.StateIndex).Name;
        }
    }
}
