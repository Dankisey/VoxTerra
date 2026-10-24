using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Mob;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobCombatPhaseTests
    {
        private const uint TICK = 1000;
        private const ushort ROAR_ID = 400;
        private const ushort ATTACK_ID = 401;
        private const byte LATER_PHASE = 1;
        private const int ROAR_ROW = 1;
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string ROAR_PATH = "Assets/_Project/Settings/Combat/Actions/TrollRoar.asset";
        private const string SWEEP_PATH = "Assets/_Project/Settings/Combat/Actions/TrollSweep.asset";

        private CombatActionDefinition _roar;
        private CombatActionDefinition _attack;
        private MobBehaviourDefinition _behaviour;
        private MobBrain _brain;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly MobAttackChooser _mobAttackChooser = new MobAttackChooser();
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobCombatPhaseTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _mobAttackStarter = _testComposition.Get<MobAttackStarter>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
        }

        [SetUp]
        public void SetUp()
        {
            _roar = _combatActionDefinitionCreator.Create(ROAR_ID);
            _attack = _combatActionDefinitionCreator.Create(ATTACK_ID);
            _behaviour = _mobBehaviourDefaults.CreateBrute(null, _roar);
            _brain = new MobBrain();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_roar);
            Object.DestroyImmediate(_attack);
        }

        [TestCase(MobBehaviourDefaults.ATTACK)]
        [TestCase(MobBehaviourDefaults.CHASE)]
        [TestCase(MobBehaviourDefaults.WAIT_ATTACK)]
        [TestCase(MobBehaviourDefaults.FIND_WAY)]
        public void HalfHealth_StartsTheRequiredActionBeforeAnOrdinaryAttack(string state)
        {
            MobDecision decision = Decide(state, Ready());

            Assert.That(StateName(decision), Is.EqualTo(MobBehaviourDefaults.CHANGE_PHASE));
            Assert.That(decision.WantsAttack, Is.True);
            Assert.That(decision.AttackIndex, Is.EqualTo(ROAR_ROW));
            Assert.That(decision.ChangesCombatPhase, Is.True);
            Assert.That(decision.CombatPhase, Is.EqualTo(LATER_PHASE));
        }

        [Test]
        public void CrossingHalfHealth_DoesNotCutTheRunningActionOrItsRecovery()
        {
            MobSituation situation = Ready();
            situation.IsActing = true;
            situation.CanStartAttack = false;
            situation.ReadyAttacks = 0;

            MobDecision decision = Decide(MobBehaviourDefaults.ATTACK, situation);

            Assert.That(StateName(decision), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(decision.ChangesCombatPhase, Is.False);
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void PhaseAction_WaitsForItsTurn_AndDoesNotSpendTheOneShot()
        {
            MobSituation situation = Ready();
            situation.HasAttackPermission = false;

            MobDecision waiting = Decide(MobBehaviourDefaults.ATTACK, situation);
            Assert.That(StateName(waiting), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(waiting.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(waiting.WantsAttack, Is.False);
            Assert.That(waiting.ChangesCombatPhase, Is.False);

            situation.HasAttackPermission = true;
            MobDecision allowed = Decide(MobBehaviourDefaults.WAIT_ATTACK, situation);
            Assert.That(allowed.WantsAttack, Is.True);
            Assert.That(allowed.CombatPhase, Is.EqualTo(LATER_PHASE));
        }

        [Test]
        public void BeyondTheAttackApproachDistance_KeepsApproachingUntilItGetsATurn_ThenRoars()
        {
            MobSituation situation = Ready();
            situation.TargetPosition = new float3(0f, 0f, 24f);
            situation.HasAttackPermission = false;

            MobDecision approaching = Decide(MobBehaviourDefaults.CHASE, situation);

            Assert.That(StateName(approaching), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
            Assert.That(approaching.Move, Is.EqualTo(MobMoveOrder.GoTo), "Keep approaching outside queue range");
            Assert.That(approaching.Goal.z, Is.GreaterThan(situation.Position.z));
            Assert.That(approaching.ChangesCombatPhase, Is.False);

            situation.Position = new float3(0f, 0f, 7f);
            situation.HasAttackPermission = true;
            MobDecision allowed = Decide(MobBehaviourDefaults.WAIT_ATTACK, situation);

            Assert.That(StateName(allowed), Is.EqualTo(MobBehaviourDefaults.CHANGE_PHASE));
            Assert.That(allowed.WantsAttack, Is.True);
            Assert.That(allowed.AttackIndex, Is.EqualTo(ROAR_ROW));
            Assert.That(allowed.CombatPhase, Is.EqualTo(LATER_PHASE));
        }

        [Test]
        public void AnotherAttackReadyButTheRoarIsNot_DoesNotEnterThePhaseState()
        {
            MobSituation situation = Ready();
            situation.ReadyAttacks = 0b01;

            MobDecision decision = Decide(MobBehaviourDefaults.ATTACK, situation);

            Assert.That(StateName(decision), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(decision.ChangesCombatPhase, Is.False);
            Assert.That(decision.AttackIndex, Is.EqualTo(0));
        }

        [Test]
        public void UpdatingPhaseGatesTwice_PreservesAuthoredStatesAndSenses()
        {
            const int AUTHORED_PERIOD = 37;
            const float AUTHORED_SIGHT = 31f;
            _behaviour.WithSight(AUTHORED_SIGHT, 170f);
            MobStateData authored = _behaviour.StateAt(0).WithDecisionPeriodTicks(AUTHORED_PERIOD);
            int stateCount = _behaviour.StateCount;
            int transitionCount = authored.Transitions.Count;
            _mobBehaviourDefaults.ApplyPhaseChangeForAuthoring(_behaviour, _roar);
            _mobBehaviourDefaults.ApplyPhaseChangeForAuthoring(_behaviour, _roar);

            Assert.That(_behaviour.StateAt(0), Is.SameAs(authored));
            Assert.That(_behaviour.StateAt(0).DecisionPeriodTicks, Is.EqualTo(AUTHORED_PERIOD));
            Assert.That(_behaviour.StateAt(0).Transitions.Count, Is.EqualTo(transitionCount));
            Assert.That(_behaviour.StateCount, Is.EqualTo(stateCount));
            Assert.That(_behaviour.SightDistance, Is.EqualTo(AUTHORED_SIGHT));
            MobSituation situation = Ready();
            situation.HasAttackPermission = false;

            Assert.That(StateName(Decide(MobBehaviourDefaults.CHASE, situation)), Is.EqualTo(MobBehaviourDefaults.WAIT_ATTACK));
        }

        [Test]
        public void PhaseAction_StaysUntilItsRecoveryEnds_ThenReturnsToCombatWithoutRepeating()
        {
            MobSituation situation = Ready();
            situation.CombatPhase = LATER_PHASE;
            situation.IsActing = true;
            situation.CanStartAttack = false;

            MobDecision acting = Decide(MobBehaviourDefaults.CHANGE_PHASE, situation);
            Assert.That(StateName(acting), Is.EqualTo(MobBehaviourDefaults.CHANGE_PHASE));
            Assert.That(acting.WantsAttack, Is.False);

            situation.IsActing = false;
            situation.CanStartAttack = true;
            MobDecision finished = Decide(MobBehaviourDefaults.CHANGE_PHASE, situation);
            Assert.That(StateName(finished), Is.EqualTo(MobBehaviourDefaults.CHASE));
            Assert.That(finished.ChangesCombatPhase, Is.False);

            MobDecision later = Decide(MobBehaviourDefaults.ATTACK, situation);
            Assert.That(StateName(later), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(later.AttackIndex, Is.EqualTo(0));
        }

        [Test]
        public void AboveHalfHealth_AndAnUnusedPhaseAction_DoesNotReplaceTheNormalAttack()
        {
            MobSituation situation = Ready();
            situation.HealthShare = 0.51f;
            MobDecision decision = Decide(MobBehaviourDefaults.ATTACK, situation);

            Assert.That(StateName(decision), Is.EqualTo(MobBehaviourDefaults.ATTACK));
            Assert.That(decision.AttackIndex, Is.EqualTo(0));
            Assert.That(decision.ChangesCombatPhase, Is.False);
        }

        [Test]
        public void AttackChoice_UsesOnlyItsPhase_AndNeverPicksABehaviourOnlyRow()
        {
            MobSituation situation = Ready();
            situation.Attacks = new[]
            {
                new MobAttackOption(_attack, 10f).WithCombatPhases(0, 0),
                new MobAttackOption(_attack, 10f).WithCombatPhases(LATER_PHASE),
                new MobAttackOption(_roar, 10f).WithOnlyFromBehaviour()
            };
            situation.ReadyAttacks = 0b111;

            for (uint tick = TICK; tick < TICK + 100; tick++)
            {
                situation.Tick = tick;
                situation.CombatPhase = 0;
                Assert.That(_mobAttackChooser.TryChoose(situation, 5f, out int initial), Is.True);
                Assert.That(initial, Is.EqualTo(0));
                situation.CombatPhase = LATER_PHASE;
                Assert.That(_mobAttackChooser.TryChoose(situation, 5f, out int later), Is.True);
                Assert.That(later, Is.EqualTo(1));
            }
        }

        [Test]
        public void WholeTick_FinishesTheCurrentRecovery_ThenRoarsOnce()
        {
            using (MobTestScene scene = new MobTestScene(1234, usesProjectCombat: true))
            {
                float3 feet = new float3(0.5f, MobTestScene.GROUND, 0.5f);
                GameEntity troll = scene.SpawnTroll(feet, 0f);
                scene.RunTicks(2);
                GameEntity player = scene.SpawnDurablePlayer(feet + new float3(0f, 0f, 3.5f));
                CombatActionDefinition sweep = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(SWEEP_PATH);
                CombatActionDefinition roar = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ROAR_PATH);
                troll.ReplaceMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
                troll.ReplaceCombatActionTarget(player.networkId.Value);
                Assert.That(_mobAttackStarter.TryStart(troll, sweep, scene.Tick, 0f), Is.True);
                uint startedAt = scene.Tick;
                uint instance = troll.combatActionState.Value.ActionInstanceId;
                int duration = sweep.WindupTicks + sweep.ActiveTicks + sweep.RecoveryTicks + sweep.FinishTicks;
                troll.ReplaceHealth(troll.health.Max * 0.5f, troll.health.Max);

                while (scene.Tick < startedAt + duration - 2)
                {
                    scene.RunTicks(1);
                    Assert.That(troll.combatActionState.Value.ActionInstanceId, Is.EqualTo(instance), "The current action was not interrupted");
                    Assert.That(troll.hasMobCombatPhase, Is.False, "The phase stays unchanged until retreat ends");
                }

                for (int tick = 0; tick < 5 && troll.hasMobCombatPhase == false; tick++)
                    scene.RunTicks(1);

                Assert.That(troll.mobCombatPhase.Value, Is.EqualTo(LATER_PHASE));
                Assert.That(troll.combatActionState.Value.DefinitionId, Is.EqualTo(roar.Id));
                uint roarInstance = troll.combatActionState.Value.ActionInstanceId;
                int roarTicks = roar.WindupTicks + roar.ActiveTicks + roar.RecoveryTicks + roar.FinishTicks;
                scene.RunTicks(roarTicks + 10);

                Assert.That(troll.mobCombatPhase.Value, Is.EqualTo(LATER_PHASE));
                Assert.That(troll.combatActionState.Value.DefinitionId, Is.Not.EqualTo(roar.Id), "The roar is not restarted");
                Assert.That(troll.combatActionState.Value.ActionInstanceId, Is.GreaterThanOrEqualTo(roarInstance));
            }
        }

        [Test]
        public void WholeTick_DistantCampLeader_ApproachesIntoTheQueueAndThenRoars()
        {
            using (MobTestScene scene = new MobTestScene(1234, usesProjectCombat: true))
            {
                float3 feet = new float3(0.5f, MobTestScene.GROUND, 0.5f);
                uint camp = scene.CreateCamp(3);
                GameEntity troll = scene.SpawnCampTroll(feet, 0f, camp);
                scene.RunTicks(2);
                GameEntity player = scene.SpawnDurablePlayer(feet + new float3(0f, 0f, 24f));
                troll.ReplaceMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
                troll.ReplaceHealth(troll.health.Max * 0.5f, troll.health.Max);

                scene.RunTicks(30);

                Assert.That(troll.position.Value.z, Is.GreaterThan(feet.z + 0.5f), "Approach the enemy instead of stopping outside the queue");
                Assert.That(troll.hasMobCombatPhase, Is.False, "Still beyond slot grant range");

                for (int tick = 0; tick < 180 && troll.hasMobCombatPhase == false; tick++)
                    scene.RunTicks(1);

                CombatActionDefinition roar = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(ROAR_PATH);
                Assert.That(troll.hasMobCombatPhase, Is.True, "Approached, received a turn, and started roaring");
                Assert.That(troll.mobCombatPhase.Value, Is.EqualTo(LATER_PHASE));
                Assert.That(troll.combatActionState.Value.DefinitionId, Is.EqualTo(roar.Id));
                Assert.That(troll.hasPackAttackPermission, Is.True);
            }
        }

        [Test]
        public void WholeTick_HomeArrival_ResetsThePhaseOnlyAfterTheRequestedFullHeal()
        {
            using (MobTestScene scene = new MobTestScene(1234, usesProjectCombat: true))
            {
                GameEntity troll = scene.SpawnTroll(new float3(0.5f, MobTestScene.GROUND, 0.5f), 0f);
                scene.RunTicks(2);
                MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(TROLL_PATH);
                troll.ReplaceMobCombatPhase(LATER_PHASE);
                troll.ReplaceHealth(troll.health.Max * 0.4f, troll.health.Max);
                troll.ReplaceMobBehaviourState(species.Behaviour.IndexOfKey(MobBehaviourDefaults.RETURN_HOME), scene.Tick - 1, 0);
                troll.isMobArrived = true;

                scene.RunTicks(1);

                Assert.That(troll.isMobFullHealSelfRequest, Is.True);
                Assert.That(troll.mobCombatPhase.Value, Is.EqualTo(LATER_PHASE), "Healing has not been processed yet");
                Assert.That(troll.health.Current, Is.LessThan(troll.health.Max));

                scene.RunTicks(1);

                Assert.That(troll.health.Current, Is.EqualTo(troll.health.Max));
                Assert.That(troll.mobCombatPhase.Value, Is.Zero);
                Assert.That(troll.isMobCombatPhaseResetSelfRequest, Is.False);
            }
        }

        private MobSituation Ready()
        {
            return new MobSituation
            {
                Tick = TICK,
                NetworkId = 7,
                WorldSeed = 1234,
                HealthShare = 0.5f,
                HasTarget = true,
                SeesTarget = true,
                TargetPosition = new float3(0f, 0f, 5f),
                HasAttackPermission = true,
                CanStartAttack = true,
                AttackReach = 18f,
                AttackWaitDistance = 4f,
                Attacks = new[]
                {
                    new MobAttackOption(_attack, 10f),
                    new MobAttackOption(_roar, 18f).WithOnlyFromBehaviour()
                },
                ReadyAttacks = 0b11
            };
        }

        private MobDecision Decide(string state, MobSituation situation)
        {
            return _brain.Decide(_behaviour, _behaviour.IndexOfKey(state), TICK - 1, situation);
        }

        private string StateName(MobDecision decision)
        {
            return _behaviour.StateAt(decision.StateIndex).Name;
        }
    }
}
