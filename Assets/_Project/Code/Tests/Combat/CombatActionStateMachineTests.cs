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
        private const int FINISH_TICKS = 10;
        private const int CONTINUE_WINDOW_TICKS = 7;
        private const uint BUFFER_TICKS = 15u;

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
        public void TryStartBufferedAction_DodgeCancelsKatanaFinishToo()
        {
            PlayerSimulationState finish = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            finish.ActionId = (ushort)CombatActionId.Katana;
            finish.ActionPhaseIndex = (byte)CombatActionPhase.Finish;
            finish.Stamina = DodgeDefinition.Default.StaminaMax;

            finish = CombatActionStateMachine.AcceptInput(finish, Command(0u, PlayerInputButtons.Dodge));
            finish = CombatActionStateMachine.TryStartBufferedAction(finish, Command(0u), DodgeDefinition.Default);

            Assert.That(finish.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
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
        public void StrikeFromFreeMode_AimsWhereTheCameraLooksNotWhereTheBodyRuns()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.Movement.Direction = new float3(1f, 0f, 0f);

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            PlayerSimulationState started = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, Katana());

            Assert.That(started.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(started.LockedYaw, Is.EqualTo(0f).Within(0.0001f));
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
            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, katana);

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(0));
            Assert.That(state.ActionPhaseEndsAtTick, Is.EqualTo(6u));

            state = CombatActionStateMachine.Advance(state, 5u, DodgeDefinition.Default, katana);
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Active));

            state = CombatActionStateMachine.Advance(state, 7u, DodgeDefinition.Default, katana);
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Recovery));

            state = CombatActionStateMachine.Advance(state, 11u, DodgeDefinition.Default, katana);
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Finish));
            Assert.That(state.ActionPhaseEndsAtTick, Is.EqualTo(30u), "фиксация первого удара кончается не там");

            // Нажатие в начале фиксации не обрывает её, а ждёт: окно продолжения открывается
            // за тринадцать тиков до конца, то есть в тике 17. Разница между фиксацией и окном
            // и есть те пять тиков, которые персонаж обязан простоять в финальной позе.
            state = CombatActionStateMachine.AcceptInput(state, Command(14u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(14u), DodgeDefinition.Default, katana);
            Assert.That(state.ComboIndex, Is.EqualTo(0), "Второй удар начался поверх фиксации первого");

            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(17u), DodgeDefinition.Default, katana);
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
        /// Это и есть разница между «нажимаю» и «спамлю». Удар доигран и стоит в фиксации,
        /// которая кончается в тике 22; окно продолжения открыто с тика 15, и нажатие в 16
        /// обязано дать второй удар связки, а не первый заново.
        /// </remarks>
        [Test]
        public void TryStartBufferedAction_ContinuesComboInsideFinishWindow()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = CombatActionStateMachine.AcceptInput(state, Command(16u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(16u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(1));
        }

        /// <remarks>
        /// Первые тики фиксации связку не продолжают: ради них она и существует. Нажатие
        /// при этом не пропадает — оно ждёт в буфере и сработает, когда окно откроется.
        /// </remarks>
        [Test]
        public void TryStartBufferedAction_HoldsTheFinishPoseBeforeTheWindowOpens()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = CombatActionStateMachine.AcceptInput(state, Command(13u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(13u), DodgeDefinition.Default, Katana());

            Assert.That(state.ComboIndex, Is.EqualTo(0), "второй удар начался раньше окна");
            Assert.That(state.ActionPhaseIndex, Is.EqualTo((byte)CombatActionPhase.Finish));
            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.PrimaryAttack), "нажатие пропало");
        }

        [Test]
        public void TryStartBufferedAction_StartsComboAnewAfterActionEnded()
        {
            PlayerSimulationState state = AfterFirstStrike(22u);

            state = CombatActionStateMachine.AcceptInput(state, Command(24u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(24u), DodgeDefinition.Default, Katana());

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
            PlayerSimulationState state = InFirstStrikeFinish(22u);
            state.ComboIndex = 2;

            state = CombatActionStateMachine.AcceptInput(state, Command(16u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(16u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.ComboIndex, Is.EqualTo(0));
        }

        /// <remarks>
        /// Рывок отменяет фиксацию и забывает связку: иначе после переката игрок получил бы
        /// третий удар на ровном месте. Держать финальную позу приятно ровно до тех пор,
        /// пока из неё можно уйти, поэтому фиксация рывком отменяется наравне с отходом.
        /// </remarks>
        [Test]
        public void Dodge_CancelsTheFinishPoseAndForgetsTheCombo()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = CombatActionStateMachine.AcceptInput(state, Command(13u, PlayerInputButtons.Dodge));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(13u), DodgeDefinition.Default, Katana());

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.ComboIndex, Is.EqualTo(0));
        }

        /// <summary>
        /// Карта «когда нажал — что получил» для всей связки. Это и есть ощущение комбо
        /// в числах.
        /// </summary>
        /// <remarks>
        /// Первый удар тестовой катаны длится 22 тика: замах 0-3, активная 4-5, отход 6-11,
        /// фиксация 12-21. Окно продолжения открывается в тике 15. Проверяется три вещи,
        /// и каждая из них — отдельная жалоба, на которую уже наступали:
        ///
        /// <list type="bullet">
        /// <item>нажатие в начале удара не пропадает, а <b>ждёт</b> в буфере;</item>
        /// <item>второй удар не начинается раньше окна — иначе финальная поза не видна,
        /// удары налезают друг на друга и промежуток читается как слишком короткий;</item>
        /// <item>нажатие в любой момент до конца фиксации продолжает связку, а не начинает
        /// её заново.</item>
        /// </list>
        /// </remarks>
        [Test]
        public void ComboTimeline_AcceptsEarlyAndLatePressesButNeverStartsBeforeTheWindow()
        {
            for (uint pressTick = 1u; pressTick <= 21u; pressTick++)
            {
                Assert.That(
                    SecondStrikeTick(pressTick),
                    Is.InRange(15u, 21u),
                    "Нажатие в тике " + pressTick + " не дало второй удар в окне фиксации"
                );
            }

            Assert.That(SecondStrikeTick(22u), Is.EqualTo(uint.MaxValue), "Действие не кончилось вовремя");
        }

        /// <summary>
        /// Прогоняет связку с одним нажатием и возвращает тик, в котором начался второй удар.
        /// <see cref="uint.MaxValue"/> означает «связка не продолжилась».
        /// </summary>
        private static uint SecondStrikeTick(uint pressTick)
        {
            MeleeWeaponDefinition katana = Katana();
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.EquippedWeaponId = (ushort)CombatActionId.Katana;

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), BUFFER_TICKS);
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, katana);

            Assert.That(state.ComboIndex, Is.EqualTo(0), "Первый удар не начался");

            for (uint tick = 1u; tick <= 60u; tick++)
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

        /// <summary>Состояние в фиксации первого удара: он доигран, но действие ещё идёт.</summary>
        private static PlayerSimulationState InFirstStrikeFinish(uint endsAtTick)
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.ActionId = (ushort)CombatActionId.Katana;
            state.ActionPhaseIndex = (byte)CombatActionPhase.Finish;
            state.ActionPhaseEndsAtTick = endsAtTick;
            state.ComboIndex = 0;
            state.EquippedWeaponId = (ushort)CombatActionId.Katana;

            return state;
        }

        /// <summary>Состояние сразу после того, как первый удар доиграл вместе с фиксацией.</summary>
        private static PlayerSimulationState AfterFirstStrike(uint endedAtTick)
        {
            PlayerSimulationState state = InFirstStrikeFinish(endedAtTick);

            return CombatActionStateMachine.Advance(state, endedAtTick - 1u, DodgeDefinition.Default, Katana());
        }

        private static MeleeWeaponDefinition Katana()
        {
            return MeleeWeaponDefinition.Create(
                (ushort)CombatActionId.Katana,
                Strike(4, 2, 6),
                Strike(5, 2, 6),
                Strike(7, 3, 7)
            );
        }

        private static CombatActionTiming Strike(int windup, int active, int recovery)
        {
            return new CombatActionTiming(
                windup,
                active,
                recovery,
                FINISH_TICKS,
                CONTINUE_WINDOW_TICKS,
                null
            );
        }

        /// <remarks>
        /// Зажатая кнопка продолжает связку сама, по той же логике, что зажатый прыжок
        /// повторяется после касания земли: доиграл удар — пошёл следующий, пока держат.
        /// Проверяется именно то, что нового нажатия для этого не требуется.
        /// </remarks>
        [Test]
        public void HeldAttack_ContinuesTheComboWithoutANewPress()
        {
            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, katana);

            Assert.That(state.ComboIndex, Is.EqualTo(0));

            for (uint tick = 1u; tick <= 20u; tick++)
            {
                InputCommand held = Held(tick, PlayerInputButtons.PrimaryAttack);

                state = CombatActionStateMachine.Advance(state, tick, DodgeDefinition.Default, katana);
                state = CombatActionStateMachine.AcceptInput(state, held);
                state = CombatActionStateMachine.TryStartBufferedAction(state, held, DodgeDefinition.Default, katana);
            }

            Assert.That(state.ComboIndex, Is.EqualTo(1), "связка не продолжилась удержанием");
        }

        /// <remarks>
        /// Обратная половина того же правила. У лука то же удержание левой кнопки означает
        /// натяжение, а не выстрел, поэтому продолжение по удержанию обязано работать только
        /// у катаны — иначе лук начал бы стрелять сам.
        /// </remarks>
        [Test]
        public void HeldAttack_StartsNothingOnItsOwn()
        {
            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));

            for (uint tick = 0u; tick <= 10u; tick++)
            {
                InputCommand held = Held(tick, PlayerInputButtons.PrimaryAttack);

                state = CombatActionStateMachine.AcceptInput(state, held);
                state = CombatActionStateMachine.TryStartBufferedAction(state, held, DodgeDefinition.Default, katana);
            }

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.None), "удержание начало удар само");
        }

        /// <remarks>
        /// Жалоба глазами: одиночное нажатие проигрывало два удара. Кнопка физически зажата
        /// ещё несколько тиков после клика, и продолжение по удержанию клало в буфер полные
        /// двенадцать тиков — как раз до окна продолжения связки. Теперь удержание наполняет
        /// только пустой буфер и только на текущий тик, поэтому короткий клик остаётся одним
        /// ударом.
        /// </remarks>
        [Test]
        public void ShortClick_PlaysExactlyOneStrike()
        {
            const uint CLICK_TICKS = 3u;

            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));

            state = CombatActionStateMachine.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack));
            state = CombatActionStateMachine.TryStartBufferedAction(state, Command(0u), DodgeDefinition.Default, katana);

            for (uint tick = 1u; tick <= 34u; tick++)
            {
                InputCommand input = tick <= CLICK_TICKS
                    ? Held(tick, PlayerInputButtons.PrimaryAttack)
                    : Command(tick);

                state = CombatActionStateMachine.Advance(state, tick, DodgeDefinition.Default, katana);
                state = CombatActionStateMachine.AcceptInput(state, input);
                state = CombatActionStateMachine.TryStartBufferedAction(state, input, DodgeDefinition.Default, katana);
            }

            Assert.That(state.ActionInstanceId, Is.EqualTo(1u), "одиночный клик дал больше одного удара");
        }

        private static InputCommand Held(uint tick, PlayerInputButtons held)
        {
            return new InputCommand(tick, default(float2), 0f, 0f, false, held, PlayerInputButtons.None, 0, 0);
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
