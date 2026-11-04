using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PlayerRunningTests
    {
        private const float WALKING_SPEED = 4f;
        private const float SLOWED_WALKING_SPEED = 2f;
        private const float JUMP_SPEED = 9f;
        private const float AIR_HEIGHT = 3f;
        private const uint INPUT_TICK = 10u;
        private const uint STAGGER_END_TICK = 20u;
        private const float TOLERANCE = 0.0001f;
        private const uint COMBAT_MODE_UNTIL_TICK = INPUT_TICK + 30u;

        private readonly float2 _forward = new float2(0f, 1f);
        private readonly float2 _forwardDiagonal = math.normalize(new float2(1f, 1f));
        private readonly float2 _sideways = new float2(1f, 0f);
        private readonly float2 _back = new float2(0f, -1f);
        private readonly AuthoringComposition _composition = new AuthoringComposition();
        private readonly PlayerSimulationStep _playerSimulationStep;
        private MovementTestWorld _world;

        public PlayerRunningTests()
        {
            _playerSimulationStep = _composition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void RunHeldWhileMovingForward_RunsAtTheRunShareOfWalkingSpeed()
        {
            PlayerSimulationState result = Step(Standing(), _forward, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.True);
            Assert.That(HorizontalSpeedOf(result), Is.EqualTo(WALKING_SPEED * RunSpeedShare).Within(TOLERANCE));
        }

        [Test]
        public void RunHeldOnAForwardDiagonal_Runs()
        {
            PlayerSimulationState result = Step(Standing(), _forwardDiagonal, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.True);
        }

        [Test]
        public void WithoutTheRunButton_Walks()
        {
            PlayerSimulationState result = Step(Standing(), _forward, PlayerInputButtons.None);

            Assert.That(result.Movement.IsRunning, Is.False);
            Assert.That(HorizontalSpeedOf(result), Is.EqualTo(WALKING_SPEED).Within(TOLERANCE));
        }

        [Test]
        public void RunHeldWhileMovingSidewaysInCombatMode_Walks()
        {
            PlayerSimulationState inCombat = Standing();
            inCombat.CombatModeUntilTick = COMBAT_MODE_UNTIL_TICK;

            PlayerSimulationState result = Step(inCombat, _sideways, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.False);
            Assert.That(HorizontalSpeedOf(result), Is.EqualTo(WALKING_SPEED).Within(TOLERANCE));
        }

        [Test]
        public void RunHeldWhileMovingSidewaysOrBackOutsideCombat_Runs()
        {
            PlayerSimulationState sideways = Step(Standing(), _sideways, PlayerInputButtons.Run);
            PlayerSimulationState back = Step(Standing(), _back, PlayerInputButtons.Run);

            Assert.That(sideways.Movement.IsRunning, Is.True, "sideways");
            Assert.That(back.Movement.IsRunning, Is.True, "back");
            Assert.That(HorizontalSpeedOf(back), Is.EqualTo(WALKING_SPEED * RunSpeedShare).Within(TOLERANCE));
        }

        [Test]
        public void SlowedWalkingSpeed_SlowsTheRunByTheSameShare()
        {
            PlayerSimulationState slowed = Standing();
            slowed.Stats.MoveSpeed = SLOWED_WALKING_SPEED;

            PlayerSimulationState result = Step(slowed, _forward, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.True);
            Assert.That(HorizontalSpeedOf(result), Is.EqualTo(SLOWED_WALKING_SPEED * RunSpeedShare).Within(TOLERANCE));
        }

        [Test]
        public void RunningJump_KeepsTheRunInTheAir()
        {
            PlayerSimulationState airborne = Standing();
            airborne.Movement.Position.y += AIR_HEIGHT;
            airborne.Movement.IsGrounded = false;

            PlayerSimulationState result = Step(airborne, _forward, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.True);
            Assert.That(HorizontalSpeedOf(result), Is.EqualTo(WALKING_SPEED * RunSpeedShare).Within(TOLERANCE));
        }

        [Test]
        public void StaggeredPlayer_DoesNotRun()
        {
            PlayerSimulationState staggered = Standing();
            staggered.Combat.Action = new CombatActionState
            {
                PhaseIndex = (byte)CombatActionPhase.Stagger,
                PhaseEndsAtTick = STAGGER_END_TICK
            };

            PlayerSimulationState result = Step(staggered, _forward, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.False);
        }

        [Test]
        public void DeadPlayer_StopsRunning()
        {
            PlayerSimulationState dead = Standing();
            dead.Movement.IsRunning = true;
            dead.Health.IsDead = true;

            PlayerSimulationState result = Step(dead, _forward, PlayerInputButtons.Run);

            Assert.That(result.Movement.IsRunning, Is.False);
        }

        private float RunSpeedShare => _world.MovementSettings.RunSpeedShare;

        private PlayerSimulationState Step(PlayerSimulationState state, float2 moveAxis, PlayerInputButtons held)
        {
            InputCommand input = new InputCommand(INPUT_TICK, moveAxis, 0f, 0f, false, held, PlayerInputButtons.None, byte.MinValue, 0);

            return _playerSimulationStep.Execute(state, input, Body(), _world, _world.MovementSettings, new PlayerCombatContent(new DodgeDefinition()));
        }

        private float HorizontalSpeedOf(PlayerSimulationState state)
        {
            float3 velocity = state.Movement.Velocity;

            return math.length(new float2(velocity.x, velocity.z));
        }

        private PlayerSimulationState Standing()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
        }

        private MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = WALKING_SPEED,
                JumpSpeed = JUMP_SPEED
            };
        }
    }
}
