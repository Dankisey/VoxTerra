using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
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
        private const uint INPUT_TICK = 10u;
        private const uint STAGGER_END_TICK = 20u;
        private const float TOLERANCE = 0.0001f;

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
                _world.MovementSettings
            );
            PlayerSimulationState replay = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings
            );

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
                MovementStep.TurnedTowards(quaternion.identity, direction, _world.MovementSettings)
            );

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings
            );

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
                _world.MovementSettings
            );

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
                1
            );

            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(1f)
            );

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                Pressing(input, PlayerInputButtons.AbilityOne),
                body,
                _world,
                _world.MovementSettings,
                DodgeDefinition.Default,
                null,
                null,
                new AbilitySlots(ability, null, null)
            );

            Assert.AreEqual(10u + CombatModeRules.ACTION_DURATION_TICKS, result.CombatModeUntilTick);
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
                1
            );

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                body,
                _world,
                _world.MovementSettings,
                DodgeDefinition.Default,
                null,
                null,
                default(AbilitySlots)
            );

            Assert.AreEqual(0u, result.CombatModeUntilTick);
        }

        /// <summary>
        /// Толчок в воздухе не тормозится, а его вертикаль отрабатывается один раз.
        /// </summary>
        /// <remarks>
        /// Это жалоба на скачок целиком. Раньше накопитель затухал каждый тик вместе
        /// с вертикалью, поэтому подъём подкачивался заново весь полёт, а горизонталь
        /// к апогею падала до трети: снаружи скачок увязал в воздухе.
        /// </remarks>
        [Test]
        public void Execute_AirborneImpulse_KeepsItsHorizontalSpeedAndSpendsLiftOnce()
        {
            const float PUSH = 32f;
            const float LIFT = 32f * 0.12f;

            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = MovementTestWorld.GroundPosition(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                PendingImpulse = new float3(0f, LIFT, PUSH)
            };
            MovementBody body = Body();
            InputCommand input = new InputCommand(1u, float2.zero, 0f, 0f, false);

            PlayerSimulationState first = PlayerSimulationStep.Execute(
                state,
                input,
                body,
                _world,
                _world.MovementSettings
            );

            Assert.That(first.Movement.IsGrounded, Is.False, "скачок обязан оторвать персонажа от земли");
            Assert.That(first.PendingImpulse.y, Is.EqualTo(0f), "вертикаль отрабатывается один раз");
            Assert.That(first.PendingImpulse.z, Is.EqualTo(PUSH), "в воздухе горизонталь не гаснет");

            PlayerSimulationState second = PlayerSimulationStep.Execute(
                first,
                new InputCommand(2u, float2.zero, 0f, 0f, false),
                body,
                _world,
                _world.MovementSettings
            );

            Assert.That(second.Movement.Velocity.z, Is.EqualTo(PUSH).Within(0.001f));
        }

        /// <remarks>
        /// На земле затухание остаётся: там горизонтальную скорость и так перезадаёт ввод,
        /// и без множителя отброс в один тик не сдвинул бы никого.
        /// </remarks>
        [Test]
        public void Execute_GroundedImpulse_FadesByItsShare()
        {
            const float PUSH = 20f;

            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = MovementTestWorld.GroundPosition(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                PendingImpulse = new float3(0f, 0f, PUSH)
            };

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                state,
                new InputCommand(1u, float2.zero, 0f, 0f, false),
                Body(),
                _world,
                _world.MovementSettings
            );

            Assert.That(result.Movement.IsGrounded, Is.True);
            Assert.That(
                result.PendingImpulse.z,
                Is.EqualTo(PUSH * _world.MovementSettings.KnockbackKeptPerTick).Within(0.001f)
            );
        }

        [Test]
        public void Execute_StaggerStopsVoluntaryMovementAndJump()
        {
            PlayerSimulationState source = StaggeredState();
            source.Movement.Velocity = new float3(SPEED, 0f, SPEED);
            source.Movement.IsJumpRequested = true;
            InputCommand input = new InputCommand(INPUT_TICK, new float2(1f, 1f), 0f, 0f, true);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings
            );

            Assert.That(result.Movement.Position, Is.EqualTo(source.Movement.Position));
            Assert.That(result.Movement.Velocity, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.IsGrounded, Is.True);
            Assert.That(result.Movement.IsJumpRequested, Is.False);
            Assert.That(result.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [Test]
        public void Execute_StaggerKeepsGravityWhileBlockingAirborneInput()
        {
            const float AIR_HEIGHT = 10f;
            const float FALL_SPEED = -2f;

            PlayerSimulationState source = StaggeredState();
            source.Movement.Position += new float3(0f, AIR_HEIGHT, 0f);
            source.Movement.Velocity = new float3(SPEED, FALL_SPEED, SPEED);
            source.Movement.IsGrounded = false;
            InputCommand input = new InputCommand(INPUT_TICK, new float2(1f, 1f), 0f, 0f, true);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings
            );

            float expectedFallSpeed = FALL_SPEED + _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(result.Movement.Velocity.y, Is.EqualTo(expectedFallSpeed).Within(TOLERANCE));
            Assert.That(result.Movement.Position.y, Is.LessThan(source.Movement.Position.y));
            Assert.That(result.Movement.Position.x, Is.EqualTo(source.Movement.Position.x));
            Assert.That(result.Movement.Position.z, Is.EqualTo(source.Movement.Position.z));
            Assert.That(result.Movement.IsJumpRequested, Is.False);
        }

        [Test]
        public void Execute_StaggerKeepsExternalImpulseAndSpendsItsLiftOnce()
        {
            const float PUSH = 12f;
            const float LIFT = 4f;

            PlayerSimulationState source = StaggeredState();
            source.PendingImpulse = new float3(PUSH, LIFT, 0f);
            InputCommand input = new InputCommand(INPUT_TICK, new float2(0f, 1f), 0f, 0f, true);

            PlayerSimulationState first = PlayerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings
            );
            PlayerSimulationState second = PlayerSimulationStep.Execute(
                first,
                new InputCommand(INPUT_TICK + 1u, new float2(0f, 1f), 0f, 0f, true),
                Body(),
                _world,
                _world.MovementSettings
            );

            float expectedSecondLift = LIFT + _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(first.Movement.Velocity.x, Is.EqualTo(PUSH).Within(TOLERANCE));
            Assert.That(first.Movement.Velocity.y, Is.EqualTo(LIFT).Within(TOLERANCE));
            Assert.That(first.Movement.Position.x, Is.GreaterThan(source.Movement.Position.x));
            Assert.That(first.Movement.Position.z, Is.EqualTo(source.Movement.Position.z));
            Assert.That(first.PendingImpulse.y, Is.EqualTo(0f));
            Assert.That(first.PendingImpulse.x, Is.EqualTo(PUSH));
            Assert.That(second.Movement.Velocity.x, Is.EqualTo(PUSH).Within(TOLERANCE));
            Assert.That(second.Movement.Velocity.y, Is.EqualTo(expectedSecondLift).Within(TOLERANCE));
        }

        [Test]
        public void Execute_DeadOwnerFreezesBodyAndConsumesPendingMovement()
        {
            const float AIR_HEIGHT = 10f;

            PlayerSimulationState source = StaggeredState();
            source.IsDead = true;
            source.Movement.Position += new float3(0f, AIR_HEIGHT, 0f);
            source.Movement.Velocity = new float3(SPEED, -JUMP_SPEED, SPEED);
            source.Movement.Direction = new float3(1f, 0f, 0f);
            source.Movement.IsGrounded = false;
            source.Movement.IsJumpRequested = true;
            source.PendingImpulse = new float3(SPEED, JUMP_SPEED, SPEED);
            InputCommand input = new InputCommand(INPUT_TICK, new float2(1f, 1f), 0f, 0f, true);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                source,
                input,
                Body(),
                _world,
                _world.MovementSettings
            );

            Assert.That(result.Movement.Position, Is.EqualTo(source.Movement.Position));
            Assert.That(result.Movement.Velocity, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(result.Movement.IsJumpRequested, Is.False);
            Assert.That(result.PendingImpulse, Is.EqualTo(float3.zero));
        }

        [Test]
        public void Execute_DodgeBufferedDuringStaggerKeepsTheRequestedForwardDirection()
        {
            PlayerSimulationState source = StaggeredState();
            source.Stamina = DodgeDefinition.Default.StaminaMax;
            source.CombatModeUntilTick = STAGGER_END_TICK + CombatModeRules.ACTION_DURATION_TICKS;
            InputCommand pressBeforeEnd = new InputCommand(
                STAGGER_END_TICK - 1u,
                new float2(0f, 1f),
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.Dodge,
                byte.MinValue,
                1
            );

            PlayerSimulationState buffered = PlayerSimulationStep.Execute(
                source,
                pressBeforeEnd,
                Body(),
                _world,
                _world.MovementSettings
            );
            PlayerSimulationState dodging = PlayerSimulationStep.Execute(
                buffered,
                new InputCommand(STAGGER_END_TICK, float2.zero, 0f, 0f, false),
                Body(),
                _world,
                _world.MovementSettings
            );

            Assert.That(buffered.Movement.Position, Is.EqualTo(source.Movement.Position));
            Assert.That(buffered.Movement.Direction, Is.EqualTo(float3.zero));
            Assert.That(buffered.Movement.Velocity, Is.EqualTo(float3.zero));
            Assert.That(buffered.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(buffered.BufferedActionYaw, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(dodging.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(dodging.Action.ActionStartedAtTick, Is.EqualTo(STAGGER_END_TICK));
            Assert.That(dodging.Action.LockedYaw, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(dodging.Movement.Position.z, Is.GreaterThan(buffered.Movement.Position.z));
            Assert.That(dodging.Movement.Position.x, Is.EqualTo(buffered.Movement.Position.x).Within(TOLERANCE));
        }

        private static PlayerSimulationState StaggeredState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = MovementTestWorld.GroundPosition(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Action = new CombatActionState
                {
                    PhaseIndex = (byte)CombatActionPhase.Stagger,
                    PhaseEndsAtTick = STAGGER_END_TICK
                }
            };
        }

        private static MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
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
                input.ClaimedTick
            );
        }
    }
}
