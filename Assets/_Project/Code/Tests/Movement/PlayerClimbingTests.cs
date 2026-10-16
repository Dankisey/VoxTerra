using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PlayerClimbingTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float STEP_SPEED = 6f;
        private const float FULL_STAMINA = 100f;
        private const float TOLERANCE = 0.0001f;
        private const int WALL_Z = 2;
        private const int WALL_DEPTH = 40;
        private const int WALL_HALF_WIDTH = 4;
        private const int SHORT_RUN_TICKS = 60;
        private const int LONG_RUN_TICKS = 150;
        private const int ENDLESS_RUN_TICKS = 300;
        private const int CLIMB_A_BIT_TICKS = 40;
        private const int LEAP_TICKS = 6;
        private const int CLIMBABLE_WALL_HEIGHT = 5;
        private const int ENDLESS_WALL_HEIGHT = 25;
        private const float START_Z = 0.5f;

        private const int SIDE_WALL_X = 2;
        private const int SIDEWAYS_TICKS = 60;
        private const int OVERHANG_HEIGHT = 4;

        private static readonly float2 Forward = new float2(0f, 1f);
        private static readonly float2 Sideways = new float2(1f, 0f);
        private static readonly float2 Backward = new float2(0f, -1f);
        private const int UNDER_OVERHANG_TICKS = 30;
        private const int TRANSITION_PART_TICKS = 5;
        private const float MAX_CORNER_TURN_PER_TICK = 0.1f;
        private const float CORNER_YAW_TOLERANCE = 0.05f;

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
        public void JumpAtATwoBlockLedge_PullsTheBodyOntoIt()
        {
            PlaceBlocksInBox(2);
            PlayerSimulationState state = Standing();
            bool hasMantled = false;

            state = Step(state, Forward, true);

            for (int index = 0; index < SHORT_RUN_TICKS; index++)
            {
                state = Step(state, Forward, false);
                hasMantled |= state.Climb.Mode == ClimbMode.Mantling;
            }

            Assert.That(hasMantled, Is.True);
            Assert.That(state.Movement.Position.y, Is.EqualTo(GroundHeightPlus(2)).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.GreaterThan(WALL_Z));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.None));
            Assert.That(state.Stamina, Is.EqualTo(FULL_STAMINA), "подтягивание стамину не тратит");
        }

        [Test]
        public void Mantle_NeverPutsTheBodyIntoBlocks()
        {
            PlaceBlocksInBox(2);
            PlayerSimulationState state = Standing();

            state = Step(state, Forward, true);

            for (int index = 0; index < SHORT_RUN_TICKS; index++)
            {
                state = Step(state, Forward, false);
                bool isInsideBlocks = VoxelBox.IsBlocked(_world, state.Movement.Position, _body.Radius, _body.Height, out _, out _);

                Assert.That(isInsideBlocks, Is.False, $"тик {index}: тело в блоках на {state.Movement.Position}");
            }
        }

        [Test]
        public void TallWall_IsClimbedWithJumpHeldAndLeftOverTheTop()
        {
            PlaceBlocksInBox(CLIMBABLE_WALL_HEIGHT);
            PlayerSimulationState state = Standing();
            float lowestStamina = FULL_STAMINA;
            bool hasClimbed = false;

            for (int index = 0; index < LONG_RUN_TICKS; index++)
            {
                state = Step(state, Forward, true);
                hasClimbed |= state.Climb.Mode == ClimbMode.Climbing;
                lowestStamina = math.min(lowestStamina, state.Stamina);
            }

            Assert.That(hasClimbed, Is.True);
            Assert.That(lowestStamina, Is.LessThan(FULL_STAMINA));
            Assert.That(state.Movement.Position.y, Is.GreaterThanOrEqualTo(GroundHeightPlus(CLIMBABLE_WALL_HEIGHT) - TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.GreaterThan(WALL_Z));
        }

        [Test]
        public void TallWall_WithoutJumpHeld_IsNotClimbed()
        {
            PlaceBlocksInBox(CLIMBABLE_WALL_HEIGHT);
            PlayerSimulationState state = Standing();

            state = Step(state, Forward, true);

            for (int index = 0; index < SHORT_RUN_TICKS; index++)
            {
                state = Step(state, Forward, false);

                Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.None));
            }

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void EndlessWall_RunsOutOfStaminaAndFallsBack()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlayerSimulationState state = Standing();
            bool hasClimbed = false;

            for (int index = 0; index < ENDLESS_RUN_TICKS; index++)
            {
                state = Step(state, Forward, true);
                bool isClimbing = state.Climb.Mode == ClimbMode.Climbing;

                if (hasClimbed && isClimbing == false)
                    break;

                hasClimbed |= isClimbing;
            }

            Assert.That(hasClimbed, Is.True);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.None));
            Assert.That(state.Stamina, Is.EqualTo(0f).Within(TOLERANCE));

            state = StepMany(state, float2.zero, false, SHORT_RUN_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void NewJumpPressOnTheWall_LeapsAwayAndCostsStamina()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));

            state = Step(state, Forward, false);
            float staminaBeforeLeap = state.Stamina;
            float wallDistanceBeforeLeap = WALL_Z - state.Movement.Position.z;

            state = StepMany(state, Forward, true, LEAP_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.None));
            Assert.That(WALL_Z - state.Movement.Position.z, Is.GreaterThan(wallDistanceBeforeLeap));
            Assert.That(state.Stamina, Is.LessThanOrEqualTo(staminaBeforeLeap - _climb.LeapStaminaCost + TOLERANCE));
        }

        [Test]
        public void OnTheWall_AttackPressStartsNoAction()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            CombatCatalogData catalog = CombatCatalogDefaults.CreateBaseline();
            MeleeWeaponDefinition katana = catalog.MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));

            _tick++;
            InputCommand attack = new InputCommand(
                _tick,
                Forward,
                0f,
                0f,
                true,
                PlayerInputButtons.None,
                PlayerInputButtons.PrimaryAttack,
                0,
                (ushort)_tick
            );
            state = PlayerSimulationStep.Execute(state, attack, _body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default).WithKatana(katana));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
        }

        [Test]
        public void Climbing_ReplaysIdenticallyFromTheSameState()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);
            InputCommand input = new InputCommand(_tick + 1u, new float2(0.5f, 1f), 0f, 0f, true);

            PlayerSimulationState first = PlayerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default));
            PlayerSimulationState replay = PlayerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default));

            Assert.That(first.Movement.Position, Is.EqualTo(replay.Movement.Position));
            Assert.That(first.Stamina, Is.EqualTo(replay.Stamina));
            Assert.That(first.Climb.Mode, Is.EqualTo(replay.Climb.Mode));
        }

        [Test]
        public void HangingStill_SpendsNoStamina()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            float staminaBeforeHanging = state.Stamina;

            state = StepMany(state, float2.zero, true, LONG_RUN_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            Assert.That(state.Stamina, Is.EqualTo(staminaBeforeHanging));
        }

        [Test]
        public void SidewaysIntoAPerpendicularWall_TurnsToFaceIt()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(SIDE_WALL_X, bottom, -WALL_HALF_WIDTH), new int3(SIDE_WALL_X + 3, bottom + ENDLESS_WALL_HEIGHT, WALL_Z - 1), BlockType.Stone);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);

            state = StepMany(state, Sideways, true, SIDEWAYS_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            Assert.That(state.Climb.Wall, Is.EqualTo(ClimbWallSide.PositiveX));
            AssertOutsideBlocks(state);
        }

        [Test]
        public void SidewaysPastTheWallEnd_WrapsAroundTheOuterCorner()
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, bottom, WALL_Z), new int3(SIDE_WALL_X - 1, bottom + ENDLESS_WALL_HEIGHT, WALL_Z + WALL_DEPTH), BlockType.Stone);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);
            bool hasTurned = false;

            for (int index = 0; index < SIDEWAYS_TICKS; index++)
            {
                state = Step(state, Sideways, true);
                hasTurned |= state.Climb.Mode == ClimbMode.Shifting;
                AssertOutsideBlocks(state);
            }

            Assert.That(hasTurned, Is.True);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            Assert.That(state.Climb.Wall, Is.EqualTo(ClimbWallSide.NegativeX));
            Assert.That(state.Movement.Position.x, Is.GreaterThan(SIDE_WALL_X));
        }

        [Test]
        public void OneBlockOverhang_IsClimbedPastSlowerThanTheWall()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlaceOverhang(1);
            PlayerSimulationState state = Standing();
            int overhangTicks = 0;
            float highestFeet = state.Movement.Position.y;

            for (int index = 0; index < LONG_RUN_TICKS; index++)
            {
                state = Step(state, Forward, true);
                overhangTicks += state.Climb.Mode == ClimbMode.PassingOverhang ? 1 : 0;
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
                AssertOutsideBlocks(state);
            }

            Assert.That(overhangTicks, Is.EqualTo(_climb.OverhangTicks - 1), "перелезание идёт своим медленным ходом");
            Assert.That(highestFeet, Is.GreaterThanOrEqualTo(OverhangTop() - TOLERANCE), "персонаж выбрался на карниз");
        }

        [Test]
        public void DeepOverhang_GoesFlatAndFallsOff()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlaceOverhang(2);
            PlayerSimulationState state = Standing();
            bool hasSlipped = false;
            bool hasFallenOff = false;

            for (int index = 0; index < LONG_RUN_TICKS && hasFallenOff == false; index++)
            {
                state = Step(state, Forward, true);
                hasSlipped |= state.Climb.Mode == ClimbMode.Slipping;
                hasFallenOff = hasSlipped && state.Climb.Mode == ClimbMode.None;
                AssertOutsideBlocks(state);
            }

            Assert.That(hasSlipped, Is.True);
            Assert.That(hasFallenOff, Is.True);
            Assert.That(state.Movement.Position.y, Is.LessThan(OverhangTop() - 2f), "под глубоким карнизом наверх не выбраться");

            state = StepMany(state, float2.zero, false, SHORT_RUN_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void ClimbingDownTheOverhangFace_GoesBackUnderItToTheWall()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlaceOverhang(1);
            PlayerSimulationState state = Standing();
            bool hasPassedUp = false;

            for (int index = 0; index < LONG_RUN_TICKS && (hasPassedUp == false || state.Climb.Mode != ClimbMode.Climbing); index++)
            {
                state = Step(state, Forward, true);
                hasPassedUp |= state.Climb.Mode == ClimbMode.PassingOverhang;
            }

            Assert.That(hasPassedUp, Is.True);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            bool hasGoneUnder = false;

            for (int index = 0; index < UNDER_OVERHANG_TICKS; index++)
            {
                state = Step(state, Backward, true);
                hasGoneUnder |= state.Climb.Mode == ClimbMode.PassingOverhang && state.Climb.TransitionTo.y < state.Climb.TransitionFrom.y;
                AssertOutsideBlocks(state);
            }

            float wallFront = WALL_Z - MovementTestWorld.CHARACTER_RADIUS;
            Assert.That(hasGoneUnder, Is.True, "спуск ушёл под кромку");
            Assert.That(state.Movement.Position.z, Is.EqualTo(wallFront).Within(WallFinder.PROBE_DISTANCE), "тело снова у стены под карнизом");
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
        }

        [Test]
        public void OuterCornerTurn_StopsWithoutInput_AndGoesBackOnReverse()
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, bottom, WALL_Z), new int3(SIDE_WALL_X - 1, bottom + ENDLESS_WALL_HEIGHT, WALL_Z + WALL_DEPTH), BlockType.Stone);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);

            for (int index = 0; index < SIDEWAYS_TICKS && state.Climb.Mode != ClimbMode.Shifting; index++)
                state = Step(state, Sideways, true);

            state = StepMany(state, Sideways, true, TRANSITION_PART_TICKS);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Shifting));
            float3 heldAt = state.Movement.Position;
            float staminaWhileHeld = state.Stamina;

            state = StepMany(state, float2.zero, true, SHORT_RUN_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Shifting), "без ввода переход не доигрывается сам");
            Assert.That(state.Movement.Position, Is.EqualTo(heldAt));
            Assert.That(state.Stamina, Is.EqualTo(staminaWhileHeld), "висеть на переходе бесплатно");

            state = StepMany(state, -Sideways, true, SHORT_RUN_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            Assert.That(state.Climb.Wall, Is.EqualTo(ClimbWallSide.PositiveZ), "обратный ввод вернул на прежнюю стену");
            Assert.That(state.Movement.Position.x, Is.LessThan(SIDE_WALL_X));
        }

        [Test]
        public void OverhangPass_StopsWithoutInput_AndGoesBackOnReverse()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlaceOverhang(1);
            PlayerSimulationState state = Standing();

            for (int index = 0; index < LONG_RUN_TICKS && state.Climb.Mode != ClimbMode.PassingOverhang; index++)
                state = Step(state, Forward, true);

            state = StepMany(state, Forward, true, TRANSITION_PART_TICKS);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.PassingOverhang));
            float3 heldAt = state.Movement.Position;
            float3 startedAt = state.Climb.TransitionFrom;

            state = StepMany(state, float2.zero, true, SHORT_RUN_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.PassingOverhang), "без ввода тело висит под кромкой");
            Assert.That(state.Movement.Position, Is.EqualTo(heldAt));

            for (int index = 0; index < _climb.OverhangTicks && state.Climb.Mode == ClimbMode.PassingOverhang; index++)
                state = Step(state, Backward, true);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            Assert.That(state.Movement.Position, Is.EqualTo(startedAt), "обратный ввод вернул к стене под карнизом");
        }

        [Test]
        public void DeepOverhang_LettingGoHoldsTheTilt_AndPushingDownSwingsBack()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            PlaceOverhang(2);
            PlayerSimulationState state = Standing();

            for (int index = 0; index < LONG_RUN_TICKS && state.Climb.Mode != ClimbMode.Slipping; index++)
                state = Step(state, Forward, true);

            state = StepMany(state, Forward, true, TRANSITION_PART_TICKS);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Slipping));
            float tilt = state.Climb.TransitionProgress;

            state = StepMany(state, float2.zero, true, LONG_RUN_TICKS);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Slipping), "отпустил — тело не падает и не возвращается");
            Assert.That(state.Climb.TransitionProgress, Is.EqualTo(tilt), "наклон запомнен");

            for (int index = 0; index < _climb.SlipTicks && state.Climb.Mode == ClimbMode.Slipping; index++)
                state = Step(state, Backward, true);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing), "вниз — тело вернулось к стене");
            Assert.That(state.Climb.Wall, Is.EqualTo(ClimbWallSide.PositiveZ));
        }

        [Test]
        public void NearAnInnerCorner_BodyTurnsTowardItSmoothly()
        {
            PlaceBlocksInBox(ENDLESS_WALL_HEIGHT);
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(SIDE_WALL_X, bottom, -WALL_HALF_WIDTH), new int3(SIDE_WALL_X + 3, bottom + ENDLESS_WALL_HEIGHT, WALL_Z - 1), BlockType.Stone);
            PlayerSimulationState state = StepMany(Standing(), Forward, true, CLIMB_A_BIT_TICKS);
            float facingWall = WallFinder.YawFacing(ClimbWallSide.PositiveZ);
            Assert.That(state.Movement.Yaw, Is.EqualTo(facingWall).Within(TOLERANCE), "вдали от угла лицом в стену");
            float previousYaw = state.Movement.Yaw;

            for (int index = 0; index < SIDEWAYS_TICKS && state.Climb.Wall == ClimbWallSide.PositiveZ; index++)
                state = StepTurningSmoothly(state, ref previousYaw, index);

            float diagonal = facingWall + math.PI * 0.25f;
            Assert.That(state.Climb.Wall, Is.EqualTo(ClimbWallSide.PositiveX));
            Assert.That(state.Movement.Yaw, Is.EqualTo(diagonal).Within(CORNER_YAW_TOLERANCE), "в углу корпус смотрит в диагональ");

            for (int index = 0; index < SIDEWAYS_TICKS; index++)
                state = StepTurningSmoothly(state, ref previousYaw, index);

            float facingSideWall = WallFinder.YawFacing(ClimbWallSide.PositiveX);
            Assert.That(state.Movement.Yaw, Is.EqualTo(facingSideWall).Within(TOLERANCE), "уйдя из угла по новой стене, лицом в неё");
        }

        [Test]
        public void PullUp_SlowsDownAboveNeckHeight()
        {
            int lowLedge = ClimbTransition.MantleTicksFor(_climb.HighMantleHeight - 0.5f, _climb);
            int neckLedge = ClimbTransition.MantleTicksFor(_climb.HighMantleHeight, _climb);
            int highestLedge = ClimbTransition.MantleTicksFor(_climb.MantleMaxHeight, _climb);

            Assert.That(lowLedge, Is.EqualTo(_climb.MantleTicks));
            Assert.That(neckLedge, Is.EqualTo(_climb.MantleTicks));
            Assert.That(highestLedge, Is.EqualTo(_climb.HighMantleTicks));
            Assert.That(highestLedge, Is.GreaterThan(neckLedge));
        }

        private void AssertOutsideBlocks(PlayerSimulationState state)
        {
            bool isInsideBlocks = VoxelBox.IsBlocked(_world, state.Movement.Position, _body.Radius, _body.Height, out _, out _);

            Assert.That(isInsideBlocks, Is.False, $"тело в блоках на {state.Movement.Position}");

            bool isClimbing = state.Climb.Mode == ClimbMode.Climbing;
            bool isHolding = WallFinder.IsHolding(_world, state.Movement.Position, state.Climb.Wall, _body.Radius, _body.Height);
            Assert.That(isClimbing == false || isHolding, Is.True, $"лазание по воздуху на {state.Movement.Position}");
        }

        /// <summary>Шаг вбок, в котором корпус поворачивается в одну сторону и без рывка.</summary>
        private PlayerSimulationState StepTurningSmoothly(PlayerSimulationState state, ref float previousYaw, int index)
        {
            state = Step(state, Sideways, true);
            float turnPerTick = math.abs(state.Movement.Yaw - previousYaw);

            Assert.That(turnPerTick, Is.LessThan(MAX_CORNER_TURN_PER_TICK), $"тик {index}: рывок курса у угла");
            Assert.That(state.Movement.Yaw, Is.GreaterThanOrEqualTo(previousYaw - TOLERANCE), "у угла корпус поворачивается в одну сторону");
            previousYaw = state.Movement.Yaw;

            return state;
        }

        /// <summary>Слой карниза перед стеной на высоте <see cref="OVERHANG_HEIGHT"/> над полом, заданной глубины.</summary>
        private void PlaceOverhang(int depth)
        {
            int layer = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1 + OVERHANG_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, layer, WALL_Z - depth), new int3(WALL_HALF_WIDTH, layer, WALL_Z - 1), BlockType.Stone);
        }

        private static float OverhangTop()
        {
            return MovementTestWorld.GROUND_HEIGHT + OVERHANG_HEIGHT + 1f;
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

        /// <remarks>Каждый тик каждого сценария заодно проверяет, что тело не в блоках и не лезет по воздуху.</remarks>
        private PlayerSimulationState Step(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld)
        {
            _tick++;
            InputCommand input = new InputCommand(_tick, moveAxis, 0f, 0f, isJumpHeld);
            PlayerSimulationState next = PlayerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default));

            AssertOutsideBlocks(next);

            return next;
        }

        /// <summary>Стена поперёк пути вперёд, по <see cref="WALL_Z"/>, заданной высоты над полом.</summary>
        private void PlaceBlocksInBox(int heightInBlocks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, bottom, WALL_Z), new int3(WALL_HALF_WIDTH, top, WALL_Z + WALL_DEPTH), BlockType.Stone);
        }

        private static float GroundHeightPlus(int blocks)
        {
            return MovementTestWorld.GROUND_HEIGHT + blocks;
        }
    }
}
