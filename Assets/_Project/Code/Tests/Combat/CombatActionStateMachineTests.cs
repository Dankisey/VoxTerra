using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Переходы действий владельца до появления конкретных оружейных действий.</summary>
    [TestFixture]
    public sealed class CombatActionStateMachineTests
    {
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
        public void TryStartBufferedAction_DodgeCancelsKatanaRecoveryButNotActive()
        {
            PlayerSimulationState active = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            active.ActionId = (ushort)CombatActionId.Katana;
            active.ActionPhaseIndex = (byte)CombatActionPhase.Active;
            active.BufferedButtons = PlayerInputButtons.Dodge;
            active.BufferedInputUntilTick = 10u;

            PlayerSimulationState blocked = CombatActionStateMachine.TryStartBufferedAction(active, Command(5u), DodgeDefinition.Default);

            Assert.That(blocked.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));

            active.ActionPhaseIndex = (byte)CombatActionPhase.Recovery;

            PlayerSimulationState allowed = CombatActionStateMachine.TryStartBufferedAction(active, Command(5u), DodgeDefinition.Default);

            Assert.That(allowed.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void AcceptInput_HigherPriorityRemainsWhenTwoButtonsAreBuffered()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.ActionId = (ushort)CombatActionId.Katana;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Active;

            state = CombatActionStateMachine.AcceptInput(state, Command(5u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.AcceptInput(state, Command(6u, PlayerInputButtons.Dodge));

            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));

            state.ActionId = (ushort)CombatActionId.None;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Neutral;
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(6u), DodgeDefinition.Default);

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void Advance_ExpiredOrZeroDurationActionReturnsToNeutral()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.ActionId = (ushort)CombatActionId.Dodge;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Dodge;
            state.ActionPhaseEndsAtTick = 5u;

            PlayerSimulationState result = CombatActionStateMachine.Advance(state, 5u, DodgeDefinition.Default);

            Assert.That(result.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(result.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void Execute_ThreeDodgesSpendStaminaAndFourthIsRejected()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            MovementBody body = Body();

            for (uint tick = 0u; tick < 36u; tick++)
            {
                PlayerInputButtons pressed = tick % 12u == 0u ? PlayerInputButtons.Dodge : PlayerInputButtons.None;
                state = Execute(state, Command(tick, pressed), body);
            }

            Assert.That(state.Stamina, Is.EqualTo(10f));

            state = Execute(state, Command(36u, PlayerInputButtons.Dodge), body);

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Stamina, Is.EqualTo(10f));
        }

        [Test]
        public void Execute_DodgeStopsAtVoxelWallAndReplaysIdentically()
        {
            _world.PlaceWall(new int3(0, 11, 2), new int3(0, 12, 2), BlockType.Stone);
            PlayerSimulationState source = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            MovementBody body = Body();
            InputCommand input = Command(0u, PlayerInputButtons.Dodge, new float2(0f, 1f));

            PlayerSimulationState first = source;
            PlayerSimulationState replay = source;

            for (uint tick = 0u; tick < 12u; tick++)
            {
                InputCommand tickInput = tick == 0u ? input : Command(tick, moveAxis: new float2(0f, 1f));
                first = Execute(first, tickInput, body);
                replay = Execute(replay, tickInput, body);
            }

            Assert.That(first.Movement.Position.z, Is.LessThanOrEqualTo(1.6f));
            Assert.That(first.Movement.Position, Is.EqualTo(replay.Movement.Position));
            Assert.That(first.Movement.Velocity, Is.EqualTo(replay.Movement.Velocity));
            Assert.That(first.ActionPhaseEndsAtTick, Is.EqualTo(replay.ActionPhaseEndsAtTick));
            Assert.That(first.Stamina, Is.EqualTo(replay.Stamina));
        }

        [Test]
        public void Execute_DodgeCapturesWorldDirectionWithoutStartingCombatMode()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            MovementBody body = Body();
            InputCommand press = Command(0u, PlayerInputButtons.Dodge, new float2(1f, 0f));

            PlayerSimulationState started = Execute(state, press, body);
            PlayerSimulationState continued = Execute(started, Command(1u), body);

            Assert.That(started.LockedYaw, Is.EqualTo(math.radians(90f)).Within(0.0001f));
            Assert.That(started.CombatModeUntilTick, Is.EqualTo(0u));
            Assert.That(continued.Movement.Position.x, Is.GreaterThan(started.Movement.Position.x));
            Assert.That(continued.Movement.Position.z, Is.EqualTo(started.Movement.Position.z).Within(0.0001f));
        }

        [Test]
        public void TryStartBufferedAction_IFramesAndRegenDelayUseAbsoluteTicks()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.BufferedButtons = PlayerInputButtons.Dodge;
            state.BufferedInputUntilTick = 16u;
            state.StaminaRegenBlockedUntilTick = 30u;

            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(10u), DodgeDefinition.Default);

            Assert.That(CombatActionStateMachine.HasDodgeIFrames(state, 10u, DodgeDefinition.Default), Is.False);
            Assert.That(CombatActionStateMachine.HasDodgeIFrames(state, 11u, DodgeDefinition.Default), Is.True);
            Assert.That(CombatActionStateMachine.HasDodgeIFrames(state, 18u, DodgeDefinition.Default), Is.False);
            Assert.That(state.StaminaRegenBlockedUntilTick, Is.EqualTo(30u));
        }

        [Test]
        public void Katana_UsesCatalogPhasesAndContinuesOnlyInsideRecoveryWindow()
        {
            WeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().WeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, katana);

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(0));
            Assert.That(state.ActionPhaseEndsAtTick, Is.EqualTo(4u));

            state = CombatActionStateMachine.Advance(state, 3u, DodgeDefinition.Default, katana);
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Active));

            state = CombatActionStateMachine.Advance(state, 5u, DodgeDefinition.Default, katana);
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Recovery));

            state = CombatActionStateMachine.AcceptInput(state, Command(8u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(8u), DodgeDefinition.Default, katana);
            Assert.That(state.ComboIndex, Is.EqualTo(1));
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Windup));
            Assert.That(state.ActionInstanceId, Is.EqualTo(2u));
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input, MovementBody body)
        {
            return PlayerSimulationStep.Execute(state, input, body, _world, _world.MovementSettings, DodgeDefinition.Default);
        }

        private static MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = 6f,
                JumpSpeed = 9f
            };
        }

        private static InputCommand Command(uint tick, PlayerInputButtons pressed = PlayerInputButtons.None, float2 moveAxis = default)
        {
            return new InputCommand(tick, moveAxis, 0f, 0f, false, PlayerInputButtons.None, pressed, 0, 0);
        }

        private static PlayerSimulationState StateAt(float3 position)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = DodgeDefinition.Default.StaminaMax
            };
        }
    }
}
