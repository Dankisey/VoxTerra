using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobLookTurnTests
    {
        private const uint FIRST_TICK = 1u;
        private const uint ATTACK_END_TICK = 30u;
        private const int STAGGER_TICKS = 30;
        private const float LOCKED_YAW = 0f;
        private const float YAW_TOLERANCE = 0.0001f;
        private const bool LOOK_WHILE_MOVING = false;

        private Contexts _contexts;
        private MovementSettings _settings;
        private CombatCatalog _catalog;
        private Systems _systems;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MovementStep _movementStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobLookTurnTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _movementStep = _testComposition.Get<MovementStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _settings = ScriptableObject.CreateInstance<MovementSettings>();
            _systems = new Systems();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>()
                ));
            _systems.Add(new RotateTowardsMoveDirectionSystem(_contexts, _settings, _catalog,
                    mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                    movementStepDependency: _movementStep,
                    wallFinderDependency: _testComposition.Get<WallFinder>(),
                    grabActionFinderDependency: new GrabActionFinder()
                ));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _contexts.game.Reset();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void CreatureAttack_KeepsLockedCourseUntilIdleThenTurnsToLookGoal()
        {
            CombatActionState attack = _combatActionStateMachine.Started(
                _combatActionStateMachine.Idle,
                    CombatActionId.CreatureAttack,
                    CombatActionPhase.Windup,
                    FIRST_TICK,
                    ATTACK_END_TICK
                )
                .WithLockedYaw(LOCKED_YAW);
            GameEntity mob = SpawnMob(attack);

            _systems.Execute();

            Assert.That(mob.isCanMove, Is.True, "Normal movement is allowed during a bite");
            Assert.AreEqual(LOCKED_YAW,
                _movementStep.YawOf(mob.rotation.Value), YAW_TOLERANCE, "Head must keep the server bite sector heading");

            mob.ReplaceCombatActionState(_combatActionStateMachine.Idle);
            _systems.Execute();

            Assert.Greater(
                _movementStep.YawOf(mob.rotation.Value), LOCKED_YAW + YAW_TOLERANCE, "After biting, turn toward the enemy on the right");
        }

        [Test]
        public void Stagger_BlocksTurningToLookGoal()
        {
            CombatActionState stagger = _combatActionStateMachine.Staggered(_combatActionStateMachine.Idle, FIRST_TICK, STAGGER_TICKS);
            GameEntity mob = SpawnMob(stagger);
            mob.AddMobAimPoint(new float3(1f, 0f, 0f), 2u);

            _systems.Execute();

            Assert.That(mob.isCanMove, Is.False, "Stagger blocks control");
            Assert.AreEqual(LOCKED_YAW,
                _movementStep.YawOf(mob.rotation.Value), YAW_TOLERANCE, "A staggered creature does not turn toward the enemy");
        }

        [TestCase(CombatActionPhase.Windup)]
        [TestCase(CombatActionPhase.Active)]
        [TestCase(CombatActionPhase.Recovery)]
        public void TrackedShot_KeepsFacingTheEnemyWhileRetreating(CombatActionPhase phase)
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                PhaseIndex = (byte)phase
            };
            GameEntity mob = SpawnMob(action);
            float3 target = new float3(0f, 0f, 3f);
            mob.ReplaceDirection(new float3(0f, 0f, -0.6f));
            mob.ReplaceMobLookGoal(target, true);
            mob.AddMobAimPoint(target, 2u);

            _systems.Execute();

            Assert.That(mob.isCanTurnToLookGoal, Is.True);
            Assert.That(_movementStep.YawOf(mob.rotation.Value), Is.EqualTo(LOCKED_YAW).Within(YAW_TOLERANCE));
            Assert.That(math.dot(math.forward(mob.rotation.Value), mob.direction.Value), Is.LessThan(0f));
        }

        private GameEntity SpawnMob(CombatActionState action)
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.isMob = true;
            mob.isGrounded = true;
            mob.AddPosition(float3.zero);
            mob.AddDirection(float3.zero);
            mob.AddRotation(quaternion.RotateY(LOCKED_YAW));
            mob.AddCombatActionState(action);
            mob.AddMobLookGoal(new float3(1f, 0f, 0f), LOOK_WHILE_MOVING);

            return mob;
        }
    }
}
