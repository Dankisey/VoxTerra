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
        private const int COMBO_GRACE_TICKS = 15;
        private const int CONTINUE_WINDOW_TICKS = 2;
        private const uint BUFFER_TICKS = 12u;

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
        public void Katana_UsesCatalogPhasesAndWaitsForTheWindowInsteadOfCuttingTheStrike()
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

            // Нажатие в середине отхода не обрывает удар, а ждёт: окно продолжения открывается
            // в двух тиках от конца, то есть в тике 10 из двенадцати.
            state = CombatActionStateMachine.AcceptInput(state, Command(8u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(8u), DodgeDefinition.Default, katana);
            Assert.That(state.ComboIndex, Is.EqualTo(0), "Второй удар начался поверх первого");

            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(10u), DodgeDefinition.Default, katana);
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

        /// <remarks>
        /// Это и есть разница между «нажимаю» и «спамлю». Удар кончается в тике 12, игрок
        /// жмёт в 14 — то есть опоздал, — и связка обязана продолжиться вторым ударом,
        /// а не начаться заново с первого.
        /// </remarks>
        [Test]
        public void TryStartBufferedAction_ContinuesComboAfterActionEndedWithinGrace()
        {
            PlayerSimulationState state = AfterFirstStrike(12u);

            state = CombatActionStateMachine.AcceptInput(state, Command(14u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(14u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(1));
        }

        [Test]
        public void TryStartBufferedAction_RestartsComboWhenGraceExpired()
        {
            PlayerSimulationState state = AfterFirstStrike(12u);

            state = CombatActionStateMachine.AcceptInput(state, Command(40u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(40u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(0));
        }

        /// <remarks>
        /// После последнего удара связки нажатие обязано начать новую, а не пропасть:
        /// съеденный ввод читается как «игра не отвечает».
        /// </remarks>
        [Test]
        public void TryStartBufferedAction_StartsNewComboAfterLastStrike()
        {
            PlayerSimulationState state = AfterFirstStrike(12u);
            state.ComboIndex = 2;

            state = CombatActionStateMachine.AcceptInput(state, Command(14u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(14u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(0));
        }

        /// <remarks>
        /// Рывок и способность проходят общим путём очистки действия, и память связки там
        /// обязана гаснуть: иначе после переката игрок получил бы третий удар на ровном месте.
        /// </remarks>
        [Test]
        public void Advance_DodgeForgetsRememberedCombo()
        {
            PlayerSimulationState state = AfterFirstStrike(12u);

            state = CombatActionStateMachine.AcceptInput(state, Command(13u, PlayerInputButtons.Dodge));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(13u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.ComboGraceUntilTick, Is.EqualTo(0u));
        }

        /// <summary>
        /// Карта «когда нажал — что получил» для всей связки. Это и есть ощущение комбо
        /// в числах.
        /// </summary>
        /// <remarks>
        /// Первый удар длится 12 тиков: замах 0-3, активная 4-5, отход 6-11. Проверяется
        /// три вещи, и каждая из них — отдельная жалоба, на которую уже наступали:
        ///
        /// <list type="bullet">
        /// <item>нажатие в начале удара не пропадает, а <b>ждёт</b> в буфере;</item>
        /// <item>второй удар не начинается раньше конца первого — иначе удары налезают
        /// друг на друга и промежуток читается как слишком короткий;</item>
        /// <item>нажатие, опоздавшее на несколько тиков после конца удара, ещё продолжает
        /// связку, а не начинает её заново.</item>
        /// </list>
        /// </remarks>
        [Test]
        public void ComboTimeline_AcceptsEarlyAndLatePressesButNeverStartsBeforeStrikeEnds()
        {
            for (uint pressTick = 1u; pressTick <= 26u; pressTick++)
            {
                Assert.That(
                    SecondStrikeTick(pressTick),
                    Is.InRange(10u, 26u),
                    "Нажатие в тике " + pressTick + " не дало второй удар в конце первого");
            }

            Assert.That(SecondStrikeTick(27u), Is.EqualTo(uint.MaxValue), "Память связки не истекла вовремя");
        }

        /// <summary>
        /// Прогоняет связку с одним нажатием и возвращает тик, в котором начался второй удар.
        /// <see cref="uint.MaxValue"/> означает «связка не продолжилась».
        /// </summary>
        private static uint SecondStrikeTick(uint pressTick)
        {
            WeaponDefinition katana = Katana();
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.EquippedWeaponId = (ushort)CombatActionId.Katana;

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, katana);

            Assert.That(state.ComboIndex, Is.EqualTo(0), "Первый удар не начался");

            for (uint tick = 1u; tick <= 40u; tick++)
            {
                PlayerInputButtons pressed = tick == pressTick
                    ? PlayerInputButtons.PrimaryAttack
                    : PlayerInputButtons.None;

                state = CombatActionStateMachine.AcceptInput(state, Command(tick, pressed), BUFFER_TICKS);
                state = CombatActionStateMachine.TryStartBufferedAction(state, Command(tick), DodgeDefinition.Default, katana);

                if (state.ComboIndex == 1 && state.ActionStartedAtTick == tick)
                    return tick;

                state = CombatActionStateMachine.Advance(state, tick, DodgeDefinition.Default, katana);
            }

            return uint.MaxValue;
        }

        /// <summary>Состояние сразу после того, как первый удар доиграл и очистился.</summary>
        private static PlayerSimulationState AfterFirstStrike(uint endedAtTick)
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.ActionId = (ushort)CombatActionId.Katana;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Recovery;
            state.ActionPhaseEndsAtTick = endedAtTick;
            state.ComboIndex = 0;
            state.EquippedWeaponId = (ushort)CombatActionId.Katana;

            return CombatActionStateMachine.Advance(state, endedAtTick - 1u, DodgeDefinition.Default, Katana());
        }

        private static WeaponDefinition Katana()
        {
            return new WeaponDefinition(
                (ushort)CombatActionId.Katana,
                Strike(1, 4, 2, 6),
                Strike(2, 5, 2, 6),
                Strike(3, 7, 3, 7));
        }

        private static CombatActionTiming Strike(ushort cueId, int windup, int active, int recovery)
        {
            return new CombatActionTiming(cueId, windup, active, recovery, CONTINUE_WINDOW_TICKS, COMBO_GRACE_TICKS, null);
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
