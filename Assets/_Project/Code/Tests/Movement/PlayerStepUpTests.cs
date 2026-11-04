using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PlayerStepUpTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float FULL_STAMINA = 100f;
        private const float TOLERANCE = 0.0001f;
        private const int STEP_Z = 2;
        private const int STEP_DEPTH = 12;
        private const int STEP_HALF_WIDTH = 4;
        private const int WALK_TICKS = 45;
        private const int SETTLE_TICKS = 30;
        private const float START_Z = 0.5f;
        private const float SHORT_OF_THE_STEP_Z = 2f;

        private const float JUMP_CLEARANCE_OVER_STEP = 0.25f;
        private const float FARTHEST_JUMP_START_Z = -4f;
        private const float JUMP_START_SPACING = 0.25f;
        private const int HELD_JUMP_TICKS = 90;

        private readonly float2 _forward = new float2(0f, 1f);

        private MovementTestWorld _world;
        private ClimbSettings _climb;
        private MovementBody _body;
        private uint _tick;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerStepUpTests()
        {
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _climb = ScriptableObject.CreateInstance<ClimbSettings>();
            _world.MovementSettings.ApplyClimbForAuthoring(_climb);
            _body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED,
                StepHeight = STEP_HEIGHT,
            };
            _tick = 100u;
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            Object.DestroyImmediate(_climb);
        }

        [Test]
        public void WalkingIntoAOneBlockStep_WalksUpWithoutJumpingOrMantling()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            bool hasMantled = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                state = Step(state, _forward, false);
                hasMantled |= state.Climb.Mode != ClimbMode.None;
            }

            Assert.That(hasMantled, Is.False, "Step uses step-up movement, not mantling");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.GreaterThan(STEP_Z));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Stamina.Current, Is.EqualTo(FULL_STAMINA));
        }

        [Test]
        public void StepUp_RisesTheWholeStepInOneTickAndNeverAboveIt()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            int risingTicks = 0;
            float highestFeet = state.Movement.Position.y;

            for (int index = 0; index < WALK_TICKS + SETTLE_TICKS; index++)
            {
                float heightBefore = state.Movement.Position.y;
                bool isWalking = index < WALK_TICKS;
                state = Step(state, isWalking ? _forward : float2.zero, false);
                bool hasRisen = state.Movement.Position.y > heightBefore + TOLERANCE;
                risingTicks += hasRisen ? 1 : 0;
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            Assert.That(risingTicks, Is.EqualTo(1), "A one-block step must rise in a single tick");
            Assert.That(highestFeet, Is.LessThanOrEqualTo(GroundHeightPlus(1) + TOLERANCE), "No overshoot above the step");
            Assert.That(state.Movement.Velocity.y, Is.EqualTo(0f));
            Assert.That(state.Movement.IsGrounded, Is.True);
        }

        [Test]
        public void HeldJumpIntoAOneBlockStep_StepsOntoItWithoutMantling()
        {
            PlaceStep(1);

            for (float startZ = FARTHEST_JUMP_START_Z; startZ <= START_Z; startZ += JUMP_START_SPACING)
            {
                PlayerSimulationState state = StandingAt(startZ);
                bool hasMantled = false;

                for (int index = 0; index < HELD_JUMP_TICKS; index++)
                {
                    state = Step(state, _forward, true);
                    hasMantled |= state.Climb.Mode != ClimbMode.None;
                }

                Assert.That(hasMantled, Is.False, "Jump from z " + startZ + " mantled onto a one-block step");
                Assert.That(state.Movement.Position.z, Is.GreaterThan(STEP_Z), "Jump from z " + startZ + " stayed below the step");
            }
        }

        [Test]
        public void WallTallerThanTheStep_StopsTheWalk()
        {
            PlaceStep(2);
            PlayerSimulationState state = Standing();

            state = StepMany(state, _forward, false, WALK_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.LessThan(SHORT_OF_THE_STEP_Z));
        }

        [Test]
        public void LowCeilingAboveTheBody_KeepsItOffTheStep()
        {
            PlaceStep(1);
            int ceilingY = MovementTestWorld.FLAT_SURFACE_HEIGHT + 3;
            _world.PlaceBlocksInBox(new int3(-STEP_HALF_WIDTH, ceilingY, -2), new int3(STEP_HALF_WIDTH, ceilingY, STEP_Z + 2), BlockType.Stone);
            PlayerSimulationState state = Standing();

            state = StepMany(state, _forward, false, WALK_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.LessThan(SHORT_OF_THE_STEP_Z));
        }

        [Test]
        public void JumpAtAStep_StaysAJump()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            float highestFeet = state.Movement.Position.y;

            state = Step(state, _forward, true);

            for (int index = 0; index < WALK_TICKS; index++)
            {
                state = Step(state, _forward, false);
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            Assert.That(highestFeet, Is.GreaterThan(GroundHeightPlus(1) + JUMP_CLEARANCE_OVER_STEP), "Jump must not be cut short by step-up");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
        }

        [Test]
        public void WalkingAtAStep_RisesWithoutLosingHorizontalSpeed()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            float slowestAdvance = float.MaxValue;
            bool hasSteppedUp = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                float zBefore = state.Movement.Position.z;
                float heightBefore = state.Movement.Position.y;
                state = Step(state, _forward, false);
                slowestAdvance = math.min(slowestAdvance, state.Movement.Position.z - zBefore);
                hasSteppedUp |= state.Movement.Position.y > heightBefore + TOLERANCE;
            }

            float fullAdvance = SPEED * SimulationTime.TICK_DELTA;
            Assert.That(hasSteppedUp, Is.True);
            Assert.That(slowestAdvance, Is.EqualTo(fullAdvance).Within(TOLERANCE), "The step slowed the walk");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
        }

        [Test]
        public void SameWalkUpTheStep_RepeatsTheSameStates()
        {
            PlaceStep(1);
            PlayerSimulationState first = Standing();
            PlayerSimulationState second = Standing();
            uint startTick = _tick;

            first = StepMany(first, _forward, false, WALK_TICKS);
            _tick = startTick;
            second = StepMany(second, _forward, false, WALK_TICKS);

            Assert.That(second.Movement.Position, Is.EqualTo(first.Movement.Position));
            Assert.That(second.Movement.Velocity, Is.EqualTo(first.Movement.Velocity));
        }

        private PlayerSimulationState Standing()
        {
            return StandingAt(START_Z);
        }

        private PlayerSimulationState StandingAt(float z)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, z),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = { Current = FULL_STAMINA },
            };
        }

        private PlayerSimulationState StepMany(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld, int ticks)
        {
            for (int index = 0; index < ticks; index++)
                state = Step(state, moveAxis, isJumpHeld);

            return state;
        }

        private PlayerSimulationState Step(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld)
        {
            _tick++;
            InputCommand input = new InputCommand(_tick, moveAxis, 0f, 0f, isJumpHeld);
            PlayerSimulationState next = _playerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(new DodgeDefinition()));
            bool isInsideBlocks = default(VoxelBox).IsBlocked(_world, next.Movement.Position, _body.Radius, _body.Height, out _, out _);

            Assert.That(isInsideBlocks, Is.False, $"tick {_tick}: body inside blocks at {next.Movement.Position}");

            return next;
        }

        private void PlaceStep(int heightInBlocks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceBlocksInBox(new int3(-STEP_HALF_WIDTH, bottom, STEP_Z), new int3(STEP_HALF_WIDTH, top, STEP_Z + STEP_DEPTH), BlockType.Stone);
        }

        private float GroundHeightPlus(int blocks)
        {
            return MovementTestWorld.GROUND_HEIGHT + blocks;
        }
    }
}
