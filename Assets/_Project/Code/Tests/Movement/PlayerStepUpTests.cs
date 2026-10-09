using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Игрок всходит на ступень сам, по тем же правилам, что и мобы, внутри предсказываемого шага.</summary>
    [TestFixture]
    public sealed class PlayerStepUpTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float STEP_SPEED = 6f;
        private const float FULL_STAMINA = 100f;
        private const float TOLERANCE = 0.0001f;
        private const int STEP_Z = 2;
        private const int STEP_DEPTH = 12;
        private const int STEP_HALF_WIDTH = 4;
        private const int WALK_TICKS = 45;
        private const int SETTLE_TICKS = 30;
        private const float START_Z = 0.5f;
        private const float SHORT_OF_THE_STEP_Z = 2f;

        /// <summary>Сколько прыжок у ступени обязан подняться над ней: подъём ступенью остановился бы ровно на её верху.</summary>
        private const float JUMP_CLEARANCE_OVER_STEP = 0.25f;

        private static readonly float2 Forward = new float2(0f, 1f);

        private MovementTestWorld _world;
        private ClimbSettings _climb;
        private MovementBody _body;
        private uint _tick;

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
                StepSpeed = STEP_SPEED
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
                state = Step(state, Forward, false);
                hasMantled |= state.Climb.Mode != ClimbMode.None;
            }

            Assert.That(hasMantled, Is.False, "ступень проходится шагом, а не подтягиванием");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.GreaterThan(STEP_Z));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Stamina, Is.EqualTo(FULL_STAMINA));
        }

        [Test]
        public void StepUp_RisesNoFasterThanTheStepSpeedAndNeverAboveTheStep()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            float largestRise = 0f;
            float highestFeet = state.Movement.Position.y;

            for (int index = 0; index < WALK_TICKS + SETTLE_TICKS; index++)
            {
                float heightBefore = state.Movement.Position.y;
                bool isWalking = index < WALK_TICKS;
                state = Step(state, isWalking ? Forward : float2.zero, false);
                largestRise = math.max(largestRise, state.Movement.Position.y - heightBefore);
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            float riseLimit = STEP_SPEED * SimulationTime.TICK_DELTA;
            Assert.That(largestRise, Is.GreaterThan(0f));
            Assert.That(largestRise, Is.LessThanOrEqualTo(riseLimit + TOLERANCE), "подъём не должен быть телепортом");
            Assert.That(highestFeet, Is.LessThanOrEqualTo(GroundHeightPlus(1) + TOLERANCE), "подскока над ступенью нет");
            Assert.That(state.Movement.Velocity.y, Is.EqualTo(0f));
            Assert.That(state.Movement.IsSteppingUp, Is.False);
        }

        [Test]
        public void WallTallerThanTheStep_StopsTheWalk()
        {
            PlaceStep(2);
            PlayerSimulationState state = Standing();

            state = StepMany(state, Forward, false, WALK_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.LessThan(SHORT_OF_THE_STEP_Z));
        }

        [Test]
        public void LowCeilingAboveTheBody_KeepsItOffTheStep()
        {
            PlaceStep(1);
            int ceilingY = MovementTestWorld.FLAT_SURFACE_HEIGHT + 3;
            _world.PlaceWall(new int3(-STEP_HALF_WIDTH, ceilingY, -2), new int3(STEP_HALF_WIDTH, ceilingY, STEP_Z + 2), BlockType.Stone);
            PlayerSimulationState state = Standing();

            state = StepMany(state, Forward, false, WALK_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.LessThan(SHORT_OF_THE_STEP_Z));
        }

        [Test]
        public void JumpAtAStep_StaysAJump()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            float highestFeet = state.Movement.Position.y;

            // Прыжок в первый же тик: подъём начинается заранее, и тик ходьбы уже снял бы тело с земли.
            state = Step(state, Forward, true);

            for (int index = 0; index < WALK_TICKS; index++)
            {
                state = Step(state, Forward, false);
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            Assert.That(highestFeet, Is.GreaterThan(GroundHeightPlus(1) + JUMP_CLEARANCE_OVER_STEP), "прыжок не должен обрезаться до подъёма на ступень");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
        }

        [Test]
        public void WalkingAtAStep_RisesWithoutStoppingAtTheWall()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();
            float slowestAdvance = float.MaxValue;
            bool hasSteppedUp = false;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                float zBefore = state.Movement.Position.z;
                state = Step(state, Forward, false);
                slowestAdvance = math.min(slowestAdvance, state.Movement.Position.z - zBefore);
                hasSteppedUp |= state.Movement.IsSteppingUp;
            }

            float fullAdvance = SPEED * SimulationTime.TICK_DELTA;
            Assert.That(hasSteppedUp, Is.True);
            Assert.That(slowestAdvance, Is.EqualTo(fullAdvance).Within(TOLERANCE), "тело упёрлось в стену, прежде чем подняться");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
        }

        [Test]
        public void ReleasingTheKeysMidRise_StillEndsOnTheStep()
        {
            PlaceStep(1);
            PlayerSimulationState state = Standing();

            for (int index = 0; index < WALK_TICKS && state.Movement.IsSteppingUp == false; index++)
                state = Step(state, Forward, false);

            Assert.That(state.Movement.IsSteppingUp, Is.True, "подъём так и не начался");

            float lowestAfterRelease = state.Movement.Position.y;
            float previousHeight = state.Movement.Position.y;
            bool hasDropped = false;

            for (int index = 0; index < SETTLE_TICKS; index++)
            {
                state = Step(state, float2.zero, false);
                hasDropped |= state.Movement.Position.y < previousHeight - TOLERANCE;
                previousHeight = state.Movement.Position.y;
                lowestAfterRelease = math.min(lowestAfterRelease, state.Movement.Position.y);
            }

            Assert.That(hasDropped, Is.False, "отпущенный подъём уронил тело");
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(1)).Within(TOLERANCE));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Movement.IsSteppingUp, Is.False);
        }

        [Test]
        public void SameWalkUpTheStep_RepeatsTheSameStates()
        {
            PlaceStep(1);
            PlayerSimulationState first = Standing();
            PlayerSimulationState second = Standing();
            uint startTick = _tick;

            first = StepMany(first, Forward, false, WALK_TICKS);
            _tick = startTick;
            second = StepMany(second, Forward, false, WALK_TICKS);

            Assert.That(second.Movement.Position, Is.EqualTo(first.Movement.Position));
            Assert.That(second.Movement.Velocity, Is.EqualTo(first.Movement.Velocity));
            Assert.That(second.Movement.StepUpDirection, Is.EqualTo(first.Movement.StepUpDirection));
        }

        private PlayerSimulationState Standing()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = MovementTestWorld.GroundPosition(0.5f, START_Z),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = FULL_STAMINA
            };
        }

        private PlayerSimulationState StepMany(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld, int ticks)
        {
            for (int index = 0; index < ticks; index++)
                state = Step(state, moveAxis, isJumpHeld);

            return state;
        }

        /// <remarks>Каждый тик заодно проверяет, что тело не в блоках.</remarks>
        private PlayerSimulationState Step(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld)
        {
            _tick++;
            InputCommand input = new InputCommand(_tick, moveAxis, 0f, 0f, isJumpHeld);
            PlayerSimulationState next = PlayerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default));
            bool isInsideBlocks = VoxelBox.IsBlocked(_world, next.Movement.Position, _body.Radius, _body.Height, out _, out _);

            Assert.That(isInsideBlocks, Is.False, $"тик {_tick}: тело в блоках на {next.Movement.Position}");

            return next;
        }

        /// <summary>Поперечная ступень на <see cref="STEP_Z"/> заданной высоты над полом.</summary>
        private void PlaceStep(int heightInBlocks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceWall(new int3(-STEP_HALF_WIDTH, bottom, STEP_Z), new int3(STEP_HALF_WIDTH, top, STEP_Z + STEP_DEPTH), BlockType.Stone);
        }

        private static float GroundHeightPlus(int blocks)
        {
            return MovementTestWorld.GROUND_HEIGHT + blocks;
        }
    }
}
