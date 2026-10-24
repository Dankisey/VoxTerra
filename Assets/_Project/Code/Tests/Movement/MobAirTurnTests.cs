using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MobAirTurnTests
    {
        private const float YAW_TOLERANCE = 0.0001f;
        private const float INITIAL_YAW = 0.4f;
        private const float REQUESTED_YAW = 1.5f;
        private const float FALL_SPEED = -8f;
        private const float JUMP_SPEED = 6f;
        private const float START_HEIGHT = 5f;
        private const float GOAL_DISTANCE = 2f;
        private const int AIR_TICKS = 30;
        private const int GOAL_CHANGE_TICKS = 5;
        private const uint ATTACK_TICK = 10u;
        private const ushort ATTACK_ID = 900;

        private Contexts _contexts;
        private MovementSettings _settings;
        private CombatCatalog _catalog;
        private RotateTowardsMoveDirectionSystem _turn;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MovementStep _movementStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobAirTurnTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobAttackStarter = _testComposition.Get<MobAttackStarter>();
            _movementStep = _testComposition.Get<MovementStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _settings = ScriptableObject.CreateInstance<MovementSettings>();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _turn = new RotateTowardsMoveDirectionSystem(_contexts, _settings, _catalog,
                mobTurnRulesDependency: _testComposition.Get<MobTurnRules>(),
                movementStepDependency: _movementStep,
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                grabActionFinderDependency: new GrabActionFinder()
            );
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.Reset();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(FALL_SPEED, false)]
        [TestCase(FALL_SPEED, true)]
        [TestCase(JUMP_SPEED, false)]
        [TestCase(JUMP_SPEED, true)]
        public void AirborneGroundMob_KeepsItsCourseWhenTheRouteOrLookGoalChanges(float verticalSpeed, bool followsLook)
        {
            GameEntity mob = SpawnMob(verticalSpeed);

            for (int tick = 0; tick < AIR_TICKS; tick++)
            {
                float side = tick / GOAL_CHANGE_TICKS % 2 == 0 ? 1f : -1f;
                float3 goal = mob.position.Value + new float3(side * GOAL_DISTANCE, 0f, 0f);

                if (followsLook)
                {
                    mob.ReplaceDirection(float3.zero);
                    mob.ReplaceMobLookGoal(goal, true);
                }
                else
                {
                    mob.ReplaceDirection(new float3(side, 0f, 0f));
                }

                _turn.Execute();

                Assert.That(_movementStep.YawOf(mob.rotation.Value), Is.EqualTo(INITIAL_YAW).Within(YAW_TOLERANCE), "air tick " + tick);
            }
        }

        [Test]
        public void Landing_ReopensTurningToTheLatestDirection()
        {
            GameEntity mob = SpawnMob(FALL_SPEED);
            mob.ReplaceDirection(new float3(1f, 0f, 0f));
            _turn.Execute();
            Assert.That(_movementStep.YawOf(mob.rotation.Value), Is.EqualTo(INITIAL_YAW).Within(YAW_TOLERANCE));

            mob.isGrounded = true;
            _turn.Execute();

            Assert.That(_movementStep.YawOf(mob.rotation.Value), Is.GreaterThan(INITIAL_YAW + YAW_TOLERANCE));
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void FlightSwimmingAndStepUp_StillAllowTurning(bool isFlying, bool isSwimming, bool isSteppingUp)
        {
            GameEntity mob = SpawnMob(FALL_SPEED);
            mob.ReplaceDirection(new float3(1f, 0f, 0f));
            mob.isSwimming = isSwimming;

            if (isFlying)
                mob.AddFlight(START_HEIGHT, JUMP_SPEED, JUMP_SPEED);

            if (isSteppingUp)
                mob.AddSteppingUp(new float3(1f, 0f, 0f));

            _turn.Execute();

            Assert.That(_movementStep.YawOf(mob.rotation.Value), Is.GreaterThan(INITIAL_YAW + YAW_TOLERANCE));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BiteStartedInTheAir_LocksItsHitCourseToTheUnturnedBody(bool isGrounded)
        {
            GameEntity mob = SpawnMob(FALL_SPEED);
            mob.isGrounded = isGrounded;
            mob.isCanPerformCombatActions = true;
            mob.isCanPerformLandOnlyActions = true;
            mob.AddBodyYaw(INITIAL_YAW);
            mob.AddCombatActionState(_combatActionStateMachine.Idle);
            CombatActionDefinition attack = _combatActionDefinitionCreator.Create(ATTACK_ID);

            try
            {
                Assert.That(_mobAttackStarter.TryStart(mob, attack, ATTACK_TICK, REQUESTED_YAW), Is.True);
                float expectedYaw = isGrounded ? REQUESTED_YAW : INITIAL_YAW;
                Assert.That(_movementStep.YawOf(mob.rotation.Value), Is.EqualTo(expectedYaw).Within(YAW_TOLERANCE));
                Assert.That(mob.bodyYaw.Value, Is.EqualTo(expectedYaw).Within(YAW_TOLERANCE));
                Assert.That(mob.combatActionState.Value.LockedYaw, Is.EqualTo(expectedYaw).Within(YAW_TOLERANCE));
            }
            finally
            {
                Object.DestroyImmediate(attack);
            }
        }

        private GameEntity SpawnMob(float verticalSpeed)
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.isMob = true;
            mob.isCanMove = true;
            mob.isCanTurnToLookGoal = true;
            mob.AddPosition(new float3(0f, START_HEIGHT, 0f));
            mob.AddRotation(quaternion.RotateY(INITIAL_YAW));
            mob.AddVelocity(new float3(0f, verticalSpeed, 0f));
            mob.AddDirection(float3.zero);

            return mob;
        }
    }
}
