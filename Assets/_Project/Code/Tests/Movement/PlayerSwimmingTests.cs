using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Игрок плавает внутри предсказываемого шага: всплывает, ныряет, плывёт медленнее бега и выходит на берег.</summary>
    [TestFixture]
    public sealed class PlayerSwimmingTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float STEP_SPEED = 6f;
        private const float SWIM_SPEED_SHARE = 0.8f;
        private const float SLOW_SWIM_SPEED_SHARE = 0.5f;
        private const float FULL_STAMINA = 100f;
        private const float TOLERANCE = 0.0001f;

        /// <summary>Бассейн вырыт в полу: вода до верха пола, берег вровень с поверхностью.</summary>
        private const int POOL_DEPTH_BLOCKS = 4;

        private const int POOL_HALF_WIDTH = 5;
        private const int POOL_FAR_Z = 6;
        private const int POOL_NEAR_Z = -6;
        private const float POOL_MIDDLE_Z = 0.5f;

        /// <summary>Метр до дальней стены бассейна: пловец доходит до неё, не успев нырнуть ниже края подтягивания.</summary>
        private const float NEAR_THE_FAR_WALL_Z = 5.5f;

        private const int FLOAT_TICKS = 90;
        private const int SWIM_TICKS = 20;
        private const int JUMP_TICKS = 25;
        private const int EXIT_TICKS = 90;

        private const int SETTLE_TICKS = 30;

        /// <summary>Пол без воды, вдали от бассейна.</summary>
        private const float DRY_GROUND_Z = -10.5f;

        /// <summary>Берег длиннее пути, который тело проходит за тест: иначе оно сходит с его дальнего края.</summary>
        private const int BANK_LENGTH = 30;

        private static readonly float2 Forward = new float2(0f, 1f);

        private const ushort KICK_ABILITY_ID = 1;
        private const ushort NO_ABILITY = 0;
        private const ushort REQUEST_ID = 1;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private ClimbSettings _climb;
        private SwimSettings _swim;
        private MovementBody _body;
        private uint _tick;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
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
                StepSpeed = STEP_SPEED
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
        public void DeepWater_FloatsUpToTheRestingDepthWithoutBobbingAboveIt()
        {
            PlayerSimulationState state = AtPoolBottom();
            float restingFeet = RestingFeetHeight();
            float highestFeet = state.Movement.Position.y;

            for (int index = 0; index < FLOAT_TICKS; index++)
            {
                state = Step(state, float2.zero, false, false);
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
            }

            Assert.That(state.Movement.Position.y, Is.EqualTo(restingFeet).Within(TOLERANCE));
            Assert.That(highestFeet, Is.LessThanOrEqualTo(restingFeet + TOLERANCE), "подскока над глубиной покоя нет");
            Assert.That(state.Movement.Velocity.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(state.Movement.IsSwimming, Is.True);
        }

        [Test]
        public void RestingSwimmer_KeepsTheEyesAboveWater()
        {
            PlayerSimulationState state = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            float eyes = state.Movement.Position.y + CombatAimParams.Default.PivotOffset.y;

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
                state = Step(state, float2.zero, true, false);
                largestRise = math.max(largestRise, state.Movement.Position.y - heightBefore);
            }

            float riseLimit = _swim.RiseSpeed * SimulationTime.TICK_DELTA;
            Assert.That(largestRise, Is.EqualTo(riseLimit).Within(TOLERANCE), "под водой пробел поднимает, а не прыгает со дна");
        }

        [Test]
        public void DiveFromTheSurface_SinksNoFasterThanTheDiveSpeed()
        {
            PlayerSimulationState state = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            float startFeet = state.Movement.Position.y;
            float largestDrop = 0f;

            for (int index = 0; index < SWIM_TICKS; index++)
            {
                float heightBefore = state.Movement.Position.y;
                state = Step(state, float2.zero, false, true);
                largestDrop = math.max(largestDrop, heightBefore - state.Movement.Position.y);
            }

            float diveLimit = _swim.DiveSpeed * SimulationTime.TICK_DELTA;
            Assert.That(state.Movement.Position.y, Is.LessThan(startFeet));
            Assert.That(largestDrop, Is.LessThanOrEqualTo(diveLimit + TOLERANCE));
        }

        [Test]
        public void JumpAtTheSurface_LeapsOutOfTheWaterAsHighAsFromTheGround()
        {
            PlayerSimulationState afloat = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            PlayerSimulationState onGround = Standing(MovementTestWorld.GroundPosition(0.5f, DRY_GROUND_Z));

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
            _world.PlaceWall(new int3(-POOL_HALF_WIDTH, floorY, POOL_FAR_Z + 2), new int3(POOL_HALF_WIDTH, floorY, POOL_FAR_Z + 8), BlockType.Water);
            _world.PlaceWall(new int3(-POOL_HALF_WIDTH, floorY - 1, POOL_FAR_Z + 2), new int3(POOL_HALF_WIDTH, floorY - 1, POOL_FAR_Z + 8), BlockType.Stone);
            PlayerSimulationState state = Standing(new float3(0.5f, floorY, POOL_FAR_Z + 3.5f));

            state = Step(state, Forward, false, false);
            float zBefore = state.Movement.Position.z;
            state = Step(state, Forward, false, false);

            Assert.That(state.Movement.IsSwimming, Is.False, "вода по колено — брод");
            Assert.That(state.Movement.Position.z - zBefore, Is.EqualTo(SPEED * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void SwimmingToAFlushBank_PullsItselfOutWithoutJumping()
        {
            PlayerSimulationState state = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            bool hasMantled = false;

            for (int index = 0; index < EXIT_TICKS; index++)
            {
                state = Step(state, Forward, false, false);
                hasMantled |= state.Climb.Mode == ClimbMode.Mantling;
            }

            Assert.That(hasMantled, Is.True, "из воды игрок выбирается подтягиванием");
            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(state.Movement.Position.z, Is.GreaterThan(POOL_FAR_Z + 1));
            Assert.That(state.Movement.IsGrounded, Is.True);
            Assert.That(state.Movement.IsSwimming, Is.False);
        }

        [Test]
        public void SwimmingToABankAStepAboveTheWater_PullsItselfOut()
        {
            PlaceBankWall(1);
            PlayerSimulationState state = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            bool hasMantled = false;

            for (int index = 0; index < EXIT_TICKS; index++)
            {
                state = Step(state, Forward, false, false);
                hasMantled |= state.Climb.Mode == ClimbMode.Mantling;
            }

            Assert.That(hasMantled, Is.True);
            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 1f).Within(TOLERANCE));
            Assert.That(state.Movement.IsGrounded, Is.True);
        }

        [Test]
        public void BankTooHighToStep_IsReachedByLeapingOutAndMantling()
        {
            PlaceBankWall(2);
            PlayerSimulationState state = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            state = StepMany(state, Forward, false, false, SWIM_TICKS * 2);

            Assert.That(state.Movement.IsSwimming, Is.True, "без прыжка высокий берег не проходится");

            bool hasMantled = false;

            for (int index = 0; index < EXIT_TICKS; index++)
            {
                state = Step(state, Forward, true, false);
                hasMantled |= state.Climb.Mode == ClimbMode.Mantling;
                bool hasFinishedMantling = hasMantled && state.Climb.Mode == ClimbMode.None;

                if (hasFinishedMantling)
                    break;
            }

            state = StepMany(state, float2.zero, false, false, SETTLE_TICKS);

            Assert.That(hasMantled, Is.True);
            Assert.That(state.Movement.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + 2f).Within(TOLERANCE));
        }

        /// <remarks>
        /// Ныряя у стены бассейна, тело проходит высоту, с которой из прыжка подтянулось бы на край.
        /// Нырок у берега к тому же не выводит на берег ступенью.
        /// </remarks>
        [Test]
        public void SwimmerDivingAlongAPoolWall_NeitherGrabsItNorStepsOut()
        {
            PlayerSimulationState state = StepMany(AtPoolBottomAt(NEAR_THE_FAR_WALL_Z), float2.zero, false, false, FLOAT_TICKS);
            bool hasGrabbed = false;

            for (int index = 0; index < SWIM_TICKS; index++)
            {
                state = Step(state, Forward, false, true);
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

            state = Step(state, float2.zero, true, false);

            for (int index = 0; index < JUMP_TICKS; index++)
            {
                highestFeet = math.max(highestFeet, state.Movement.Position.y);
                state = Step(state, float2.zero, false, false);
            }

            return highestFeet - startFeet;
        }

        [Test]
        public void Swimmer_StrikesAndShoots()
        {
            PlayerSimulationState afloat = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            PlayerSimulationState withBow = afloat;
            withBow.EquippedWeaponId = (ushort)CombatActionId.Bow;

            PlayerSimulationState striking = Press(afloat, PlayerInputButtons.PrimaryAttack);
            PlayerSimulationState shooting = Press(withBow, PlayerInputButtons.PrimaryAttack);

            Assert.That(afloat.Movement.IsSwimming, Is.True);
            Assert.That(striking.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(shooting.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
        }

        /// <remarks>На суше те же нажатия срабатывают: запрещает именно вода.</remarks>
        [Test]
        public void Swimmer_NeitherDodgesNorUsesALandOnlyAbility()
        {
            PlayerSimulationState afloat = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            PlayerSimulationState onLand = Standing(MovementTestWorld.GroundPosition(0.5f, DRY_GROUND_Z));
            afloat.AbilityOneCharges = 1;
            onLand.AbilityOneCharges = 1;

            PlayerSimulationState dodgingInWater = Press(afloat, PlayerInputButtons.Dodge);
            PlayerSimulationState kickingInWater = Press(afloat, PlayerInputButtons.AbilityOne);
            PlayerSimulationState dodgingOnLand = Press(onLand, PlayerInputButtons.Dodge);
            PlayerSimulationState kickingOnLand = Press(onLand, PlayerInputButtons.AbilityOne);

            Assert.That(dodgingInWater.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(dodgingInWater.Stamina, Is.EqualTo(FULL_STAMINA));
            Assert.That(kickingInWater.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(kickingInWater.AbilityOneCharges, Is.EqualTo(1));
            Assert.That(dodgingOnLand.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(kickingOnLand.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
        }

        private PlayerSimulationState Press(PlayerSimulationState state, PlayerInputButtons button)
        {
            _tick++;
            CombatCatalogData definitions = _catalog.Definitions;
            AbilitySlots abilities = AbilitySlots.FromCatalog(definitions, KICK_ABILITY_ID, NO_ABILITY, NO_ABILITY);
            // Кнопка нажата и держится: лук без удержания сразу отменяет натяжение.
            InputCommand input = new InputCommand(_tick, float2.zero, 0f, 0f, false, button, button, byte.MinValue, REQUEST_ID);

            return PlayerSimulationStep.Execute(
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
            state = StepMany(state, float2.zero, true, false, SWIM_TICKS);
            state = StepMany(state, new float2(1f, 0f), false, true, SWIM_TICKS);
            state = StepMany(state, Forward, false, false, SWIM_TICKS);

            return StepMany(state, float2.zero, true, false, JUMP_TICKS);
        }

        private float SwimAdvancePerTick(float swimSpeedShare)
        {
            PlayerSimulationState state = StepMany(AtPoolBottom(), float2.zero, false, false, FLOAT_TICKS);
            state.SwimSpeedShare = swimSpeedShare;
            state = Step(state, Forward, false, false);
            float zBefore = state.Movement.Position.z;
            state = Step(state, Forward, false, false);

            return state.Movement.Position.z - zBefore;
        }

        private PlayerSimulationState AtPoolBottom()
        {
            return AtPoolBottomAt(POOL_MIDDLE_Z);
        }

        private PlayerSimulationState AtPoolBottomAt(float z)
        {
            return Standing(new float3(0.5f, PoolBottomFeet(), z));
        }

        private static PlayerSimulationState Standing(float3 feet)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = feet,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = FULL_STAMINA,
                SwimSpeedShare = SWIM_SPEED_SHARE
            };
        }

        private PlayerSimulationState StepMany(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld, bool isDiveHeld, int ticks)
        {
            for (int index = 0; index < ticks; index++)
                state = Step(state, moveAxis, isJumpHeld, isDiveHeld);

            return state;
        }

        /// <remarks>Каждый тик заодно проверяет, что тело не в блоках.</remarks>
        private PlayerSimulationState Step(PlayerSimulationState state, float2 moveAxis, bool isJumpHeld, bool isDiveHeld)
        {
            _tick++;
            PlayerInputButtons held = isDiveHeld ? PlayerInputButtons.SwimDown : PlayerInputButtons.None;
            InputCommand input = new InputCommand(_tick, moveAxis, 0f, 0f, isJumpHeld, held, PlayerInputButtons.None, byte.MinValue, 0);
            PlayerSimulationState next = PlayerSimulationStep.Execute(state, input, _body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default));
            bool isInsideBlocks = VoxelBox.IsBlocked(_world, next.Movement.Position, _body.Radius, _body.Height, out _, out _);

            Assert.That(isInsideBlocks, Is.False, $"тик {_tick}: тело в блоках на {next.Movement.Position}");

            return next;
        }

        /// <summary>Вода заменяет верхние блоки пола; поверхность вровень с полом вокруг.</summary>
        private void DigPool()
        {
            int top = MovementTestWorld.FLAT_SURFACE_HEIGHT;
            int bottom = top - POOL_DEPTH_BLOCKS + 1;
            _world.PlaceWall(new int3(-POOL_HALF_WIDTH, bottom, POOL_NEAR_Z), new int3(POOL_HALF_WIDTH, top, POOL_FAR_Z), BlockType.Water);
        }

        /// <summary>Стена берега у дальнего края бассейна заданной высоты над водой.</summary>
        private void PlaceBankWall(int heightInBlocks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + heightInBlocks - 1;
            _world.PlaceWall(new int3(-POOL_HALF_WIDTH, bottom, POOL_FAR_Z + 1), new int3(POOL_HALF_WIDTH, top, POOL_FAR_Z + BANK_LENGTH), BlockType.Stone);
        }

        private static float PoolBottomFeet()
        {
            return MovementTestWorld.FLAT_SURFACE_HEIGHT - POOL_DEPTH_BLOCKS + 1;
        }

        private static float WaterSurface()
        {
            return MovementTestWorld.GROUND_HEIGHT;
        }

        private float RestingFeetHeight()
        {
            return WaterSurface() - _body.Height * _swim.FloatDepthShare;
        }
    }
}
