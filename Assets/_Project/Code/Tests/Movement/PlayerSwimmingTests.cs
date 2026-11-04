using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class PlayerSwimmingTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float SWIM_SPEED_SHARE = 0.8f;
        private const float SLOW_SWIM_SPEED_SHARE = 0.5f;
        private const float FULL_STAMINA = 100f;
        private const float TOLERANCE = 0.0001f;

        private const int POOL_DEPTH_BLOCKS = 4;

        private const int POOL_HALF_WIDTH = 5;
        private const int POOL_FAR_Z = 6;
        private const int POOL_NEAR_Z = -6;
        private const float POOL_MIDDLE_Z = 0.5f;

        private const float NEAR_THE_FAR_WALL_Z = 5.5f;

        private const float FALL_INTO_WATER_SPEED = -20f;
        private const int SWIM_TICKS = 20;
        private const int JUMP_TICKS = 25;
        private const int EXIT_TICKS = 90;

        private const int SETTLE_TICKS = 30;

        private const float DRY_GROUND_Z = -10.5f;

        private const int BANK_LENGTH = 30;

        private readonly float2 _forward = new float2(0f, 1f);

        private const ushort KICK_ABILITY_ID = 1;
        private const ushort NO_ABILITY = 0;
        private const ushort REQUEST_ID = 1;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private ClimbSettings _climb;
        private SwimSettings _swim;
        private MovementBody _body;
        private uint _tick;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerSwimmingTests()
        {
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _climb = ScriptableObject.CreateInstance<ClimbSettings>();
            _swim = ScriptableObject.CreateInstance<SwimSettings>();
            _world.MovementSettings.ApplyClimbForAuthoring(_climb);
            _world.MovementSettings.ApplySwimForAuthoring(_swim);
            _body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED,
                StepHeight = STEP_HEIGHT,
            };
            _tick = 100u;
            DigPool();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_climb);
            Object.DestroyImmediate(_swim);
        }

        [Test]
        public void SwimmerAtTheSurface_KeepsTheEyesAboveWater()
        {
            PlayerSimulationState state = AtTheSurface();
            float eyes = state.Movement.Position.y + _combatAimParamsCreator.Create().PivotOffset.y;

            Assert.That(eyes, Is.GreaterThan(WaterSurface()));
        }

        [Test]
        public void JumpUnderWater_RisesNoFasterThanTheRiseSpeed()
        {
            PlayerSimulationState state = AtPoolBottom();
            float largestRise = 0f;

            for (int index = 0; index < SWIM_TICKS; index++)
            {
                float heightBefore = state.Movement.Position.y;
                state = Step(state, float2.zero, true);
                largestRise = math.max(largestRise, state.Movement.Position.y - heightBefore);
            }

            float riseLimit = _swim.RiseSpeed * SimulationTime.TICK_DELTA;
            Assert.That(largestRise, Is.EqualTo(riseLimit).Within(TOLERANCE), "Underwater space raises the body without jumping off the bottom");
        }

        [Test]
        public void SwimmerWithoutJump_SinksAtTheSinkSpeed()
        {
            PlayerSimulationState state = AtTheSurface();
            float startFeet = state.Movement.Position.y;
            float largestDrop = 0f;

            for (int index = 0; index < SWIM_TICKS; index++)
            {
                float heightBefore = state.Movement.Position.y;
                state = Step(state, float2.zero, false);
                largestDrop = math.max(largestDrop, heightBefore - state.Movement.Position.y);
            }

            float sinkLimit = _swim.SinkSpeed * SimulationTime.TICK_DELTA;
            Assert.That(state.Movement.Position.y, Is.LessThan(startFeet));
            Assert.That(largestDrop, Is.EqualTo(sinkLimit).Within(TOLERANCE));
            Assert.That(state.Movement.IsSwimming, Is.True);
        }

        [Test]
        public void FallIntoDeepWater_StopsAtTheSinkSpeed()
        {
            PlayerSimulationState falling = AtTheSurface();
            falling.Movement.Velocity.y = FALL_INTO_WATER_SPEED;

            PlayerSimulationState state = Step(falling, float2.zero, false);

            Assert.That(state.Movement.Velocity.y, Is.EqualTo(-_swim.SinkSpeed).Within(TOLERANCE));
        }

        [Test]
        public void JumpAtTheSurface_LeapsOutOfTheWaterAsHighAsFromTheGround()
        {
            PlayerSimulationState afloat = AtTheSurface();
            PlayerSimulationState onGround = Standing(new GroundPositionFinder().At(0.5f, DRY_GROUND_Z));

            float riseFromWater = JumpRiseOf(afloat);
            float riseFromGround = JumpRiseOf(onGround);

            Assert.That(riseFromGround, Is.GreaterThan(0f));
            Assert.That(riseFromWater, Is.EqualTo(riseFromGround).Within(TOLERANCE));
        }

        [Test]
        public void SwimmingSpeed_IsTheStatShareOfRunning()
        {
            float advance = SwimAdvancePerTick(SWIM_SPEED_SHARE);
            float slowAdvance = SwimAdvancePerTick(SLOW_SWIM_SPEED_SHARE);

            Assert.That(advance, Is.EqualTo(SPEED * SWIM_SPEED_SHARE * SimulationTime.TICK_DELTA).Within(TOLERANCE));
            Assert.That(slowAdvance, Is.EqualTo(SPEED * SLOW_SWIM_SPEED_SHARE * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void WadingInShallowWater_RunsAtFullSpeed()
        {
            int floorY = MovementTestWorld.FLAT_SURFACE_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-POOL_HALF_WIDTH, floorY, POOL_FAR_Z + 2), new int3(POOL_HALF_WIDTH, floorY, POOL_FAR_Z + 8), BlockType.Water);
            _world.PlaceBlocksInBox(new int3(-POOL_HALF_WIDTH, floorY - 1, POOL_FAR_Z + 2), new int3(POOL_HALF_WIDTH, floorY - 1, POOL_FAR_Z + 8), BlockType.Stone);
            PlayerSimulationState state = Standing(new float3(0.5f, floorY, POOL_FAR_Z + 3.5f));

            state = Step(state, _forward, false);
            float zBefore = state.Movement.Position.z;
            state = Step(state, _forward, false);

            Assert.That(state.Movement.IsSwimming, Is.False, "Knee-deep water is wading");
            Assert.That(state.Movement.Position.z - zBefore, Is.EqualTo(SPEED * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void SwimmingToAFlushBankWithJumpHeld_GetsOut()
        {
            PlayerSimulationState state = AtTheSurface();
            state = StepMany(state, _forward, true, EXIT_TICKS);
            state = StepMany(state, float2.zero, false, SETTLE_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.GreaterThan(POOL_FAR_Z + 1));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Movement.IsSwimming, Is.False);
        }

        [Test]
        public void SwimmingToABankAStepAboveTheWaterWithJumpHeld_GetsOut()
        {
            PlaceBankWall(1);
            PlayerSimulationState state = AtTheSurface();
            state = StepMany(state, _forward, true, EXIT_TICKS);
            state = StepMany(state, float2.zero, false, SETTLE_TICKS);

            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 1f).Within(TOLERANCE));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Movement.IsSwimming, Is.False);
        }

        [Test]
        public void BankTooHighToStep_IsReachedByLeapingOutAndMantling()
        {
            PlaceBankWall(2);
            PlayerSimulationState state = AtTheSurface();
            state = StepMany(state, _forward, false, SWIM_TICKS * 2);

            Assert.That(state.Movement.IsSwimming, Is.True, "High bank requires a jump");

            bool hasMantled = false;

            for (int index = 0; index < EXIT_TICKS; index++)
            {
                state = Step(state, _forward, true);
                hasMantled |= state.Climb.Mode == ClimbMode.Mantling;
                bool hasFinishedMantling = hasMantled && state.Climb.Mode == ClimbMode.None;

                if (hasFinishedMantling)
                    break;
            }

            state = StepMany(state, float2.zero, false, SETTLE_TICKS);

            Assert.That(hasMantled, Is.True);
            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 2f).Within(TOLERANCE));
        }

        [Test]
        public void SwimmerSinkingAlongAPoolWall_NeitherGrabsItNorStepsOut()
        {
            PlayerSimulationState state = AtTheSurfaceAt(NEAR_THE_FAR_WALL_Z);
            bool hasGrabbed = false;

            for (int index = 0; index < SWIM_TICKS; index++)
            {
                state = Step(state, _forward, false);
                hasGrabbed |= state.Climb.Mode != ClimbMode.None;
            }

            Assert.That(hasGrabbed, Is.False);
            Assert.That(state.Movement.Position.y, Is.LessThan(RestingFeetHeight()));
            Assert.That(state.Movement.IsSwimming, Is.True);
        }

        [Test]
        public void SameSwim_RepeatsTheSameStates()
        {
            PlayerSimulationState first = AtPoolBottom();
            PlayerSimulationState second = AtPoolBottom();
            uint startTick = _tick;

            first = SwimAround(first);
            _tick = startTick;
            second = SwimAround(second);

            Assert.That(second.Movement.Position, Is.EqualTo(first.Movement.Position));
            Assert.That(second.Movement.Velocity, Is.EqualTo(first.Movement.Velocity));
            Assert.That(second.Movement.IsSwimming, Is.EqualTo(first.Movement.IsSwimming));
        }

        private float JumpRiseOf(PlayerSimulationState state)
        {
            float startFeet = state.Movement.Position.y;
            float highestFeet = startFeet;

            state = Step(state, float2.zero, true);

            for (int index = 0; index < JUMP_TICKS; index++)
            {
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
                state = Step(state, float2.zero, false);
            }

            return highestFeet - startFeet;
        }

        [Test]
        public void Swimmer_StrikesAndShoots()
        {
            PlayerSimulationState afloat = AtTheSurface();
            PlayerSimulationState withBow = afloat;
            withBow.Combat.EquippedWeaponId = (ushort)CombatActionId.Bow;

            PlayerSimulationState striking = Press(afloat, PlayerInputButtons.PrimaryAttack);
            PlayerSimulationState shooting = Press(withBow, PlayerInputButtons.PrimaryAttack);

            Assert.That(afloat.Movement.IsSwimming, Is.True);
            Assert.That(striking.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(shooting.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
        }

        [Test]
        public void Swimmer_NeitherDodgesNorUsesALandOnlyAbility()
        {
            PlayerSimulationState afloat = AtTheSurface();
            PlayerSimulationState onLand = Standing(new GroundPositionFinder().At(0.5f, DRY_GROUND_Z));
            afloat.Abilities.SlotOneCharges = 1;
            onLand.Abilities.SlotOneCharges = 1;

            PlayerSimulationState dodgingInWater = Press(afloat, PlayerInputButtons.Dodge);
            PlayerSimulationState kickingInWater = Press(afloat, PlayerInputButtons.AbilityOne);
            PlayerSimulationState dodgingOnLand = Press(onLand, PlayerInputButtons.Dodge);
            PlayerSimulationState kickingOnLand = Press(onLand, PlayerInputButtons.AbilityOne);

            Assert.That(dodgingInWater.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(dodgingInWater.Stamina.Current, Is.EqualTo(FULL_STAMINA));
            Assert.That(kickingInWater.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(kickingInWater.Abilities.SlotOneCharges, Is.EqualTo(1));
            Assert.That(dodgingOnLand.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(kickingOnLand.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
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

        private PlayerSimulationState SwimAround(PlayerSimulationState state)
        {
            state = StepMany(state, float2.zero, true, SWIM_TICKS);
            state = StepMany(state, new float2(1f, 0f), false, SWIM_TICKS);
            state = StepMany(state, _forward, false, SWIM_TICKS);

            return StepMany(state, float2.zero, true, JUMP_TICKS);
        }

        private float SwimAdvancePerTick(float swimSpeedShare)
        {
            PlayerSimulationState state = AtTheSurface();
            state.Stats.SwimSpeedShare = swimSpeedShare;
            state = Step(state, _forward, false);
            float zBefore = state.Movement.Position.z;
            state = Step(state, _forward, false);

            return state.Movement.Position.z - zBefore;
        }

        private PlayerSimulationState AtTheSurface()
        {
            return AtTheSurfaceAt(POOL_MIDDLE_Z);
        }

        private PlayerSimulationState AtTheSurfaceAt(float z)
        {
            PlayerSimulationState state = Standing(new float3(0.5f, RestingFeetHeight(), z));
            state.Movement.IsGrounded = false;
            state.Movement.IsSwimming = true;

            return state;
        }

        private PlayerSimulationState AtPoolBottom()
        {
            return AtPoolBottomAt(POOL_MIDDLE_Z);
        }

        private PlayerSimulationState AtPoolBottomAt(float z)
        {
            return Standing(new float3(0.5f, PoolBottomFeet(), z));
        }

        private PlayerSimulationState Standing(float3 feet)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = feet,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stats = { SwimSpeedShare = SWIM_SPEED_SHARE },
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

        private void DigPool()
        {
            int top = MovementTestWorld.FLAT_SURFACE_HEIGHT;
            int bottom = top - POOL_DEPTH_BLOCKS + 1;
            _world.PlaceBlocksInBox(new int3(-POOL_HALF_WIDTH, bottom, POOL_NEAR_Z), new int3(POOL_HALF_WIDTH, top, POOL_FAR_Z), BlockType.Water);
        }

        private void PlaceBankWall(int heightInBlocks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceBlocksInBox(new int3(-POOL_HALF_WIDTH, bottom, POOL_FAR_Z + 1), new int3(POOL_HALF_WIDTH, top, POOL_FAR_Z + BANK_LENGTH), BlockType.Stone);
        }

        private float PoolBottomFeet()
        {
            return MovementTestWorld.FLAT_SURFACE_HEIGHT - POOL_DEPTH_BLOCKS + 1;
        }

        private float WaterSurface()
        {
            return MovementTestWorld.GROUND_HEIGHT;
        }

        private float RestingFeetHeight()
        {
            return WaterSurface() - _body.Height * _swim.FloatDepthShare;
        }
    }
}
