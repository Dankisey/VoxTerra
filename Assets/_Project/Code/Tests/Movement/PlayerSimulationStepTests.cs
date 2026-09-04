using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Базовый шаг M5 сохраняет детерминизм движения M4.</summary>
    [TestFixture]
    public sealed class PlayerSimulationStepTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        private MovementTestWorld _world;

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
        public void Execute_ReplayOfTheSameStateAndInputIsIdentical()
        {
            float3 position = MovementTestWorld.GroundPosition(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Velocity = float3.zero,
                    Direction = float3.zero,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                CombatModeUntilTick = 90u,
                Stamina = 70f,
                AbilityOneCharges = 2
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(1u, new float2(1f, 0f), 0.2f, 0f, false);

            PlayerSimulationState first = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings);
            PlayerSimulationState replay = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings);

            Assert.That(first.Movement.Position, Is.EqualTo(replay.Movement.Position));
            Assert.That(first.Movement.Velocity, Is.EqualTo(replay.Movement.Velocity));
            Assert.That(first.Movement.Yaw, Is.EqualTo(replay.Movement.Yaw));
            Assert.That(first.CombatModeUntilTick, Is.EqualTo(source.CombatModeUntilTick));
            Assert.That(first.Stamina, Is.EqualTo(source.Stamina + DodgeDefinition.Default.StaminaRegenPerTick));
            Assert.That(first.AbilityOneCharges, Is.EqualTo(source.AbilityOneCharges));
        }

        [Test]
        public void Execute_FreeModeTurnsTheBodyTowardMovementDirection()
        {
            float3 position = MovementTestWorld.GroundPosition(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(10u, new float2(0f, 1f), math.radians(90f), 0f, false);
            float3 direction = MovementStep.WorldDirectionOf(input.MoveAxis, input.Yaw);
            float expectedYaw = MovementStep.YawOf(
                MovementStep.TurnedTowards(quaternion.identity, direction, _world.MovementSettings));

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings);

            Assert.AreEqual(expectedYaw, result.Movement.Yaw, 0.0001f);
        }

        [Test]
        public void Execute_CombatModeTurnsTheBodyToLookWithinTheSameTick()
        {
            float3 position = MovementTestWorld.GroundPosition(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                CombatModeUntilTick = 20u
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(10u, float2.zero, math.radians(-120f), 0f, false);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings);

            Assert.AreEqual(input.Yaw, result.Movement.Yaw, 0.0001f);
        }

        [Test]
        public void Execute_StartedAbilityStartsCombatModeAndUsesLookYawInTheSameTick()
        {
            float3 position = MovementTestWorld.GroundPosition(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(
                10u,
                float2.zero,
                math.radians(75f),
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.PrimaryAttack,
                byte.MinValue,
                1);

            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(1f));

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                Pressing(input, PlayerInputButtons.AbilityOne),
                body,
                _world,
                _world.MovementSettings,
                DodgeDefinition.Default,
                null,
                null,
                new AbilitySlots(ability, null, null));

            Assert.AreEqual(10u + CombatMode.ACTION_DURATION_TICKS, result.CombatModeUntilTick);
            Assert.AreEqual(input.Yaw, result.Movement.Yaw, 0.0001f);
        }

        /// <remarks>
        /// Нажатие само по себе боевого режима не включает: пустой слот, откат и клик в чужое
        /// действие — это промах мимо механики, а не бой. Раньше камера отбиралась на три
        /// секунды за любое нажатие, включая заведомо невозможное.
        /// </remarks>
        [Test]
        public void Execute_AbilityThatCannotStart_LeavesTheCameraAlone()
        {
            float3 position = MovementTestWorld.GroundPosition(0.5f, 0.5f);
            PlayerSimulationState source = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            InputCommand input = new InputCommand(
                10u,
                float2.zero,
                math.radians(75f),
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.AbilityOne,
                byte.MinValue,
                1);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                DodgeDefinition.Default,
                null,
                null,
                default(AbilitySlots));

            Assert.AreEqual(0u, result.CombatModeUntilTick);
        }

        /// <summary>Та же команда, но с другой нажатой кнопкой.</summary>
        private static InputCommand Pressing(InputCommand input, PlayerInputButtons button)
        {
            return new InputCommand(
                input.Tick,
                input.MoveAxis,
                input.Yaw,
                input.Pitch,
                input.IsJumpHeld,
                input.HeldButtons,
                button,
                input.CombatZoom,
                input.RequestId,
                input.ClaimedTick);
        }
    }
}
