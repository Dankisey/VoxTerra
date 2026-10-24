using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PlayerGlidingTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float STEP_SPEED = 6f;
        private const float FULL_STAMINA = 100f;
        private const float TOLERANCE = 0.001f;

        private const float ALONG_X = math.PI / 2f;

        private const float START_X = -28.5f;
        private const float START_Z = 0.5f;
        private const float HIGH_UP = 45f;

        private const int JUMP_HOLD_TICKS = 10;
        private const int GROUND_JUMP_HOLD_TICKS = 5;
        private const int LEVEL_FLIGHT_TICKS = 60;
        private const int DIVE_TICKS = 45;
        private const int PULL_UP_TICKS = 90;
        private const int STALL_TICKS = 150;
        private const int TURN_TICKS = 20;
        private const int FALL_TO_GROUND_TICKS = 120;
        private const int AFTER_LANDING_TICKS = 10;
        private const int LONG_FLIGHT_TICKS = 150;

        private const float FAST_SPEED = 24f;
        private const float DIVE_SPEED_GAIN = 3f;
        private const float PULL_UP_RISE = 4f;
        private const float BANK_SPEED_LOSS = 0.5f;
        private const int WALL_X = -18;
        private const int WALL_HALF_WIDTH = 6;
        private const int WALL_TOP = 60;
        private const int STAGGER_TICKS = 10;

        private const int UPDRAFT_TOP = 35;
        private const int UPDRAFT_END_X = -5;
        private const int UPDRAFT_HALF_WIDTH = 4;
        private const float UPDRAFT_ENTRY_HEIGHT = 28f;
        private const float OVERSHOOT_ABOVE_UPDRAFT = 2f;
        private const int FALL_THROUGH_TICKS = 20;

        private const ushort NO_ABILITY = 0;
        private const ushort KICK_ABILITY_ID = 1;
        private const ushort REQUEST_ID = 1;

        private readonly float2 _forward = new float2(0f, 1f);
        private readonly float2 _back = new float2(0f, -1f);
        private readonly float2 _right = new float2(1f, 0f);

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private ClimbSettings _climb;
        private SwimSettings _swim;
        private GlideSettings _glide;
        private MovementBody _body;
        private uint _tick;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly GlideStep _glideStep;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerGlidingTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _glideStep = _testComposition.Get<GlideStep>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _world.AddAirLayerAbove();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _climb = ScriptableObject.CreateInstance<ClimbSettings>();
            _swim = ScriptableObject.CreateInstance<SwimSettings>();
            _glide = ScriptableObject.CreateInstance<GlideSettings>();
            _world.MovementSettings.ApplyClimbForAuthoring(_climb);
            _world.MovementSettings.ApplySwimForAuthoring(_swim);
            _world.MovementSettings.ApplyGlideForAuthoring(_glide);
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
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_climb);
            Object.DestroyImmediate(_swim);
            Object.DestroyImmediate(_glide);
        }

        [Test]
        public void JumpFromTheGround_OnlyJumps_AndAHeldNewPressInTheAirOpens()
        {
            PlayerSimulationState state = Standing();
            bool hasOpenedWhileHeld = false;

            for (int index = 0; index < GROUND_JUMP_HOLD_TICKS; index++)
            {
                state = Step(state, float2.zero, true);
                hasOpenedWhileHeld |= state.Glide.IsOpen;
            }

            state = Step(state, float2.zero, false);
            state = StepMany(state, float2.zero, true, _glide.OpenHoldTicks);

            Assert.That(hasOpenedWhileHeld, Is.False, "The jump press does not open the glider");
            Assert.That(state.Movement.IsGrounded, Is.False);
            Assert.That(state.Glide.IsOpen, Is.True);
        }

        [Test]
        public void ShortTapInTheAir_DoesNotOpen()
        {
            PlayerSimulationState state = StepMany(Falling(new float3(SPEED, 0f, 0f)), float2.zero, true, _glide.OpenHoldTicks - 1);
            state = Step(state, float2.zero, false);

            Assert.That(state.Glide.IsOpen, Is.False);

            state = StepMany(state, float2.zero, true, _glide.OpenHoldTicks);

            Assert.That(state.Glide.IsOpen, Is.True, "A new press restarts the hold timer");
        }

        [Test]
        public void OpenGlider_FliesWithoutHolding_AndTheNextPressFoldsIt()
        {
            PlayerSimulationState state = StepMany(Falling(new float3(SPEED, 0f, 0f)), float2.zero, true, _glide.OpenHoldTicks);
            state = StepMany(state, float2.zero, false, LEVEL_FLIGHT_TICKS / 2);

            Assert.That(state.Glide.IsOpen, Is.True, "Releasing space keeps the glider open");

            float sinkWhileGliding = state.Movement.Velocity.y;
            state = Step(state, float2.zero, true);

            Assert.That(state.Glide.IsOpen, Is.False, "A new press closes it at once");

            state = StepMany(state, float2.zero, true, JUMP_HOLD_TICKS);

            Assert.That(state.Glide.IsOpen, Is.False, "The closing press does not reopen it");
            Assert.That(state.Movement.Velocity.y, Is.LessThan(sinkWhileGliding - 1f), "A closed glider falls under gravity");
        }

        [Test]
        public void FoldingPressHeldUntilLanding_DoesNotBounce()
        {
            PlayerSimulationState state = Gliding(new float3(_glide.LevelSpeed, 0f, 0f), MovementTestWorld.GROUND_HEIGHT + 3f);
            state = Step(state, float2.zero, false);
            state = StepMany(state, float2.zero, true, FALL_TO_GROUND_TICKS);
            float landedFeet = state.Movement.Position.y;
            state = StepMany(state, float2.zero, true, AFTER_LANDING_TICKS);

            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Movement.Position.y, Is.EqualTo(landedFeet).Within(TOLERANCE));
        }

        [Test]
        public void LevelFlight_KeepsTheLevelSpeedAndSinksSlowly()
        {
            PlayerSimulationState state = Gliding(new float3(_glide.LevelSpeed, 0f, 0f));

            for (int index = 0; index < LEVEL_FLIGHT_TICKS; index++)
            {
                float3 before = state.Movement.Position;
                state = Step(state, float2.zero, false);
                float3 moved = state.Movement.Position - before;

                Assert.That(moved.x, Is.EqualTo(_glide.LevelSpeed * SimulationTime.TICK_DELTA).Within(TOLERANCE), $"tick {index}");
                Assert.That(moved.y, Is.EqualTo(-_glide.SinkSpeed * SimulationTime.TICK_DELTA).Within(TOLERANCE), $"tick {index}");
            }

            Assert.That(state.Glide.IsOpen, Is.True);
        }

        [Test]
        public void DiveSpeedsUp_AndPullingUpTradesTheSpeedForHeight()
        {
            PlayerSimulationState state = StepMany(Gliding(new float3(_glide.LevelSpeed, 0f, 0f)), _forward, false, DIVE_TICKS);
            float diveSpeed = state.Glide.Speed;
            float lowestFeet = state.Movement.Position.y;
            float largestRise = 0f;

            for (int index = 0; index < PULL_UP_TICKS; index++)
            {
                state = Step(state, _back, false);
                lowestFeet = math.min(lowestFeet, state.Movement.Position.y);
                largestRise = math.max(largestRise, state.Movement.Position.y - lowestFeet);
            }

            Assert.That(diveSpeed, Is.GreaterThan(_glide.LevelSpeed + DIVE_SPEED_GAIN), "Diving gains speed");
            Assert.That(largestRise, Is.GreaterThan(PULL_UP_RISE), "Pulling up after a dive raises the body");
            Assert.That(state.Glide.Speed, Is.LessThan(diveSpeed), "Gaining height spends speed");
        }

        [Test]
        public void SlowGlider_StallsWithTheNoseDown_AndRecovers()
        {
            PlayerSimulationState state = Gliding(float3.zero);
            bool hasStalled = false;
            bool hasDroppedTheNose = false;
            bool hasRecovered = false;

            for (int index = 0; index < STALL_TICKS; index++)
            {
                state = Step(state, _back, false);
                hasRecovered |= hasStalled && state.Glide.IsStalled == false;
                hasStalled |= state.Glide.IsStalled;
                hasDroppedTheNose |= state.Glide.IsStalled && state.Glide.Pitch < 0f;
            }

            Assert.That(hasStalled, Is.True, "Pitching up at low speed stalls the glider");
            Assert.That(hasDroppedTheNose, Is.True);
            Assert.That(hasRecovered, Is.True, "Dive speed restores glider control");
        }

        [Test]
        public void Bank_TurnsRight_AndAFastGliderTurnsWider()
        {
            float slowTurn = TurnAfterBanking(_glide.LevelSpeed);
            float fastTurn = TurnAfterBanking(FAST_SPEED);

            Assert.That(slowTurn, Is.GreaterThan(0f), "Banking right turns right");
            Assert.That(fastTurn, Is.GreaterThan(0f));
            Assert.That(fastTurn, Is.LessThan(slowTurn), "A fast glider turns wider");
        }

        [Test]
        public void FullBank_CostsSpeed()
        {
            PlayerSimulationState straight = StepMany(Gliding(new float3(_glide.LevelSpeed, 0f, 0f)), float2.zero, false, LEVEL_FLIGHT_TICKS);
            PlayerSimulationState banked = StepMany(Gliding(new float3(_glide.LevelSpeed, 0f, 0f)), _right, false, LEVEL_FLIGHT_TICKS);

            Assert.That(banked.Glide.Speed, Is.LessThan(straight.Glide.Speed - BANK_SPEED_LOSS));
        }

        [Test]
        public void Landing_FoldsTheGlider_AndTheHeldJumpDoesNotBounce()
        {
            PlayerSimulationState state = Gliding(new float3(_glide.LevelSpeed, 0f, 0f), MovementTestWorld.GROUND_HEIGHT + 1.5f);
            state = StepMany(state, _forward, true, FALL_TO_GROUND_TICKS);

            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Glide.IsOpen, Is.False);

            float landedFeet = state.Movement.Position.y;
            float highestFeet = landedFeet;

            for (int index = 0; index < AFTER_LANDING_TICKS; index++)
            {
                state = Step(state, float2.zero, true);
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            Assert.That(highestFeet, Is.EqualTo(landedFeet).Within(TOLERANCE), "Held space after landing does not jump");

            state = Step(state, float2.zero, false);
            state = StepMany(state, float2.zero, true, AFTER_LANDING_TICKS);

            Assert.That(state.Movement.Position.y, Is.GreaterThan(landedFeet + 0.5f), "A new press jumps");
        }

        [Test]
        public void FlyingIntoAWall_StaggersAndFalls()
        {
            _world.PlaceBlocksInBox(
                new int3(WALL_X, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, -WALL_HALF_WIDTH),
                new int3(WALL_X + 2, WALL_TOP, WALL_HALF_WIDTH),
                BlockType.Stone
            );
            PlayerSimulationState state = Gliding(new float3(_glide.LevelSpeed, 0f, 0f));
            bool hasCrashed = false;

            for (int index = 0; index < LEVEL_FLIGHT_TICKS && hasCrashed == false; index++)
            {
                state = Step(state, float2.zero, true);
                hasCrashed = _characterCapabilityRules.IsStaggered(state.Combat.Action);
            }

            float feetAtCrash = state.Movement.Position.y;
            state = StepMany(state, float2.zero, true, _glide.CrashStaggerTicks / 2);

            Assert.That(hasCrashed, Is.True, "Hitting a wall staggers the player");
            Assert.That(state.Glide.IsOpen, Is.False);
            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.None), "No wall grab after a crash");
            Assert.That(state.Movement.Position.y, Is.LessThan(feetAtCrash - 1f), "Body falls");
        }

        [Test]
        public void Updraft_LiftsTheOpenGliderUpToItsTop_NoFasterThanTheWind()
        {
            PlaceUpdraft();
            PlayerSimulationState state = Gliding(new float3(_glide.LevelSpeed, 0f, 0f), UPDRAFT_ENTRY_HEIGHT);
            float largestRise = 0f;
            float highestFeet = state.Movement.Position.y;

            for (int index = 0; index < LEVEL_FLIGHT_TICKS; index++)
            {
                float feetBefore = state.Movement.Position.y;
                state = Step(state, float2.zero, false);
                largestRise = math.max(largestRise, state.Movement.Position.y - feetBefore);
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            float windLimit = (_glide.UpdraftRiseSpeed - _glide.SinkSpeed) * SimulationTime.TICK_DELTA;
            Assert.That(highestFeet, Is.GreaterThan(UPDRAFT_TOP - 1f), "Updraft raised the glider near its top");
            Assert.That(highestFeet, Is.LessThan(UPDRAFT_TOP + 1f + OVERSHOOT_ABOVE_UPDRAFT), "Lift fades above the updraft");
            Assert.That(largestRise, Is.LessThanOrEqualTo(windLimit + TOLERANCE));
        }

        [Test]
        public void FoldedBody_FallsThroughTheUpdraft()
        {
            PlaceUpdraft();
            PlayerSimulationState state = Falling(float3.zero, UPDRAFT_ENTRY_HEIGHT);

            state = StepMany(state, float2.zero, false, FALL_THROUGH_TICKS);

            Assert.That(state.Glide.IsOpen, Is.False);
            Assert.That(state.Movement.Velocity.y, Is.LessThan(-_glide.UpdraftRiseSpeed), "Updraft does not support a closed glider");
        }

        [Test]
        public void Stagger_FoldsTheGlider()
        {
            PlayerSimulationState state = StepMany(Gliding(new float3(_glide.LevelSpeed, 0f, 0f)), float2.zero, false, JUMP_HOLD_TICKS);
            state.Combat.Action = _combatActionStateMachine.Staggered(state.Combat.Action, _tick + 1u, STAGGER_TICKS);

            state = Step(state, float2.zero, true);

            Assert.That(state.Glide.IsOpen, Is.False);
        }

        [Test]
        public void Glider_NeitherStrikesNorUsesAbilities()
        {
            PlayerSimulationState state = StepMany(Gliding(new float3(_glide.LevelSpeed, 0f, 0f)), float2.zero, false, JUMP_HOLD_TICKS);
            state.Abilities.SlotOneCharges = 1;

            PlayerSimulationState striking = Press(state, PlayerInputButtons.PrimaryAttack);
            PlayerSimulationState kicking = Press(state, PlayerInputButtons.AbilityOne);

            Assert.That(striking.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(striking.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.None), "Press is not buffered");
            Assert.That(kicking.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(kicking.Abilities.SlotOneCharges, Is.EqualTo(1));
            Assert.That(striking.Glide.IsOpen, Is.True);
        }

        [Test]
        public void SameInput_ReplaysTheSameFlight()
        {
            PlayerSimulationState first = FlyAround();
            PlayerSimulationState second = FlyAround();

            Assert.That(second.Movement.Position, Is.EqualTo(first.Movement.Position));
            Assert.That(second.Movement.Yaw, Is.EqualTo(first.Movement.Yaw));
            Assert.That(second.Glide.Speed, Is.EqualTo(first.Glide.Speed));
            Assert.That(second.Glide.Pitch, Is.EqualTo(first.Glide.Pitch));
            Assert.That(second.Glide.Bank, Is.EqualTo(first.Glide.Bank));
        }

        [Test]
        public void WithoutGlideSettings_JumpInTheAirDoesNothing()
        {
            _world.MovementSettings.ApplyGlideForAuthoring(null);

            PlayerSimulationState state = StepMany(Falling(new float3(SPEED, 0f, 0f)), float2.zero, true, JUMP_HOLD_TICKS);

            Assert.That(state.Glide.IsOpen, Is.False);
        }

        private void PlaceUpdraft()
        {
            _world.PlaceBlocksInBox(
                new int3((int)math.floor(START_X), MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, -UPDRAFT_HALF_WIDTH),
                new int3(UPDRAFT_END_X, UPDRAFT_TOP, UPDRAFT_HALF_WIDTH),
                BlockType.Updraft
            );
        }

        private float TurnAfterBanking(float speed)
        {
            PlayerSimulationState state = Gliding(new float3(speed, 0f, 0f));
            state = Step(state, float2.zero, false);
            float yawBefore = state.Movement.Yaw;
            state = StepMany(state, _right, false, TURN_TICKS);

            return state.Movement.Yaw - yawBefore;
        }

        private PlayerSimulationState FlyAround()
        {
            _tick = 100u;
            PlayerSimulationState state = StepMany(Falling(new float3(_glide.LevelSpeed, -1f, 0f)), float2.zero, true, _glide.OpenHoldTicks);
            state = StepMany(state, _forward, false, DIVE_TICKS);
            state = StepMany(state, new float2(0.5f, -1f), false, PULL_UP_TICKS);

            return StepMany(state, new float2(-1f, 0f), false, LONG_FLIGHT_TICKS - DIVE_TICKS - PULL_UP_TICKS);
        }

        private PlayerSimulationState Press(PlayerSimulationState state, PlayerInputButtons button)
        {
            _tick++;
            CombatCatalogData definitions = _catalog.Definitions;
            AbilitySlots abilities = new AbilitySlots(definitions, KICK_ABILITY_ID, NO_ABILITY, NO_ABILITY);
            InputCommand input = new InputCommand(_tick, float2.zero, 0f, 0f, false, button, button, byte.MinValue, REQUEST_ID);

            return _playerSimulationStep.Execute(
                state,
                input,
                _body,
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(definitions.Dodge)
                    .WithKatana(definitions.MeleeWeaponById((ushort)CombatActionId.Katana))
                    .WithBow(definitions.BowWeaponById((ushort)CombatActionId.Bow))
                    .WithAbilities(abilities)
            );
        }

        private PlayerSimulationState Standing()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(START_X, START_Z),
                    Rotation = quaternion.RotateY(ALONG_X),
                    Yaw = ALONG_X,
                    IsGrounded = true
                },
                Stamina = { Current = FULL_STAMINA },
            };
        }

        private PlayerSimulationState Falling(float3 velocity, float feetHeight = HIGH_UP)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new float3(START_X, feetHeight, START_Z),
                    Velocity = velocity,
                    Rotation = quaternion.RotateY(ALONG_X),
                    Yaw = ALONG_X
                },
                Stamina = { Current = FULL_STAMINA },
                Glide = new GlideState { HasReleasedJump = true }
            };
        }

        private PlayerSimulationState Gliding(float3 velocity, float feetHeight = HIGH_UP)
        {
            PlayerSimulationState state = Falling(velocity, feetHeight);
            state.Glide = _glideStep.Opened(default(GlideState), velocity, _glide);

            return state;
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
            InputCommand input = new InputCommand(_tick, moveAxis, 0f, 0f, isJumpHeld, PlayerInputButtons.None, PlayerInputButtons.None, byte.MinValue, 0);
            PlayerSimulationState next = _playerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(new DodgeDefinition()));
            bool isInsideBlocks = default(VoxelBox).IsBlocked(_world, next.Movement.Position, _body.Radius, _body.Height, out _, out _);

            Assert.That(isInsideBlocks, Is.False, $"tick {_tick}: body inside blocks at {next.Movement.Position}");

            return next;
        }
    }
}
