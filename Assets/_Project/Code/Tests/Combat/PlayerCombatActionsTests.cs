using _Project.Code.Shared.Combat;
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
    public sealed class PlayerCombatActionsTests
    {
        private const int FINISH_TICKS = 10;
        private const int CONTINUE_WINDOW_TICKS = 7;
        private const uint BUFFER_TICKS = 15u;
        private const ushort FIRST_STRIKE_ID = 101;
        private const ushort SECOND_STRIKE_ID = 102;
        private const ushort THIRD_STRIKE_ID = 103;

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
            finish.Action.ActionId = (ushort)CombatActionId.Katana;
            finish.Action.PhaseIndex = (byte)CombatActionPhase.Finish;
            finish.Stamina = DodgeDefinition.Default.StaminaMax;

            finish = PlayerCombatActions.AcceptInput(finish, Command(0u, PlayerInputButtons.Dodge), DodgeContent());
            finish = PlayerCombatActions.TryStartBufferedAction(finish, Command(0u), DodgeContent());

            Assert.That(finish.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void TryStartBufferedAction_DodgeCancelsKatanaRecoveryButNotActive()
        {
            PlayerSimulationState active = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            active.Action.ActionId = (ushort)CombatActionId.Katana;
            active.Action.PhaseIndex = (byte)CombatActionPhase.Active;
            active.BufferedButtons = PlayerInputButtons.Dodge;
            active.BufferedInputUntilTick = 10u;

            PlayerSimulationState blocked = PlayerCombatActions.TryStartBufferedAction(active, Command(5u), DodgeContent());

            Assert.That(blocked.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));

            active.Action.PhaseIndex = (byte)CombatActionPhase.Recovery;

            PlayerSimulationState allowed = PlayerCombatActions.TryStartBufferedAction(active, Command(5u), DodgeContent());

            Assert.That(allowed.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void AcceptInput_HigherPriorityRemainsWhenTwoButtonsAreBuffered()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.Action.ActionId = (ushort)CombatActionId.Katana;
            state.Action.PhaseIndex = (byte)CombatActionPhase.Active;

            state = PlayerCombatActions.AcceptInput(state, Command(5u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            state = PlayerCombatActions.AcceptInput(state, Command(6u, PlayerInputButtons.Dodge), DodgeContent());

            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));

            state.Action.ActionId = (ushort)CombatActionId.None;
            state.Action.PhaseIndex = (byte)CombatActionPhase.Neutral;
            state = PlayerCombatActions.TryStartBufferedAction(state, Command(6u), DodgeContent());

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void Advance_ExpiredOrZeroDurationActionReturnsToNeutral()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.Action.ActionId = (ushort)CombatActionId.Dodge;
            state.Action.PhaseIndex = (byte)CombatActionPhase.Dodge;
            state.Action.PhaseEndsAtTick = 5u;

            PlayerSimulationState result = PlayerCombatActions.Advance(state, default(InputCommand), 5u, DodgeContent());

            Assert.That(result.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(result.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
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

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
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
            Assert.That(first.Action.PhaseEndsAtTick, Is.EqualTo(replay.Action.PhaseEndsAtTick));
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

            Assert.That(started.Action.LockedYaw, Is.EqualTo(math.radians(90f)).Within(0.0001f));
            Assert.That(started.CombatModeUntilTick, Is.EqualTo(0u));
            Assert.That(continued.Movement.Position.x, Is.GreaterThan(started.Movement.Position.x));
            Assert.That(continued.Movement.Position.z, Is.EqualTo(started.Movement.Position.z).Within(0.0001f));
        }

        [Test]
        public void StrikeFromFreeMode_AimsWhereTheCameraLooksNotWhereTheBodyRuns()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            InputCommand input = Command(0u, PlayerInputButtons.PrimaryAttack, new float2(1f, 0f));

            state = PlayerCombatActions.AcceptInput(
                state,
                input,
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            PlayerSimulationState started = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(0u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(started.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(started.Action.LockedYaw, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void TryStartBufferedAction_RegenDelayUsesAbsoluteTicks()
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.BufferedButtons = PlayerInputButtons.Dodge;
            state.BufferedInputUntilTick = 16u;
            state.StaminaRegenBlockedUntilTick = 30u;

            state = PlayerCombatActions.TryStartBufferedAction(state, Command(10u), DodgeContent());

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.Action.ActionStartedAtTick, Is.EqualTo(10u));
            Assert.That(state.StaminaRegenBlockedUntilTick, Is.EqualTo(30u));
        }

        [Test]
        public void Katana_UsesCatalogPhasesAndWaitsForTheWindowInsteadOfCuttingTheStrike()
        {
            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));

            state = PlayerCombatActions.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Action.ComboIndex, Is.EqualTo(0));
            Assert.That(state.Action.PhaseEndsAtTick, Is.EqualTo(6u));

            state = PlayerCombatActions.Advance(
                state,
                default(InputCommand),
                5u,
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Active));

            state = PlayerCombatActions.Advance(
                state,
                default(InputCommand),
                7u,
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Recovery));

            state = PlayerCombatActions.Advance(
                state,
                default(InputCommand),
                11u,
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Finish));
            Assert.That(state.Action.PhaseEndsAtTick, Is.EqualTo(30u), "фиксация первого удара кончается не там");

            // Нажатие в начале фиксации не обрывает её, а ждёт: окно продолжения открывается
            // за тринадцать тиков до конца, то есть в тике 17. Разница между фиксацией и окном
            // и есть те пять тиков, которые персонаж обязан простоять в финальной позе.
            state = PlayerCombatActions.AcceptInput(
                state,
                Command(14u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(14u),
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Action.ComboIndex, Is.EqualTo(0), "Второй удар начался поверх фиксации первого");

            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(17u),
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Action.ComboIndex, Is.EqualTo(1));
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Windup));
            Assert.That(state.Action.ActionInstanceId, Is.EqualTo(2u));
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input, MovementBody body)
        {
            return PlayerSimulationStep.Execute(state, input, body, _world, _world.MovementSettings, DodgeContent());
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

            state = PlayerCombatActions.AcceptInput(
                state,
                Command(16u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(16u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Action.ComboIndex, Is.EqualTo(1));
        }

        /// <remarks>
        /// Первые тики фиксации связку не продолжают: ради них она и существует. Нажатие
        /// при этом не пропадает — оно ждёт в буфере и сработает, когда окно откроется.
        /// </remarks>
        [Test]
        public void TryStartBufferedAction_HoldsTheFinishPoseBeforeTheWindowOpens()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = PlayerCombatActions.AcceptInput(
                state,
                Command(13u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(13u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Action.ComboIndex, Is.EqualTo(0), "второй удар начался раньше окна");
            Assert.That(state.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Finish));
            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.PrimaryAttack), "нажатие пропало");
        }

        [Test]
        public void TryStartBufferedAction_StartsComboAnewAfterActionEnded()
        {
            PlayerSimulationState state = AfterFirstStrike(22u);

            state = PlayerCombatActions.AcceptInput(
                state,
                Command(24u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(24u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Action.ComboIndex, Is.EqualTo(0));
        }

        /// <remarks>
        /// После последнего удара связки нажатие обязано начать новую, а не пропасть:
        /// съеденный ввод читается как «игра не отвечает».
        /// </remarks>
        [Test]
        public void TryStartBufferedAction_StartsNewComboAfterLastStrike()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);
            state.Action.ComboIndex = 2;

            state = PlayerCombatActions.AcceptInput(
                state,
                Command(16u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(16u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Action.ComboIndex, Is.EqualTo(0));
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

            state = PlayerCombatActions.AcceptInput(state, Command(13u, PlayerInputButtons.Dodge), DodgeContent());
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(13u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.Action.ComboIndex, Is.EqualTo(0));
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

            state = PlayerCombatActions.AcceptInput(
                state,
                Command(0u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            Assert.That(state.Action.ComboIndex, Is.EqualTo(0), "Первый удар не начался");

            for (uint tick = 1u; tick <= 60u; tick++)
            {
                PlayerInputButtons pressed = tick == pressTick
                    ? PlayerInputButtons.PrimaryAttack
                    : PlayerInputButtons.None;

                state = PlayerCombatActions.AcceptInput(
                    state,
                    Command(tick, pressed),
                    DodgeContent()
                        .WithInputBufferTicks(BUFFER_TICKS)
                );
                state = PlayerCombatActions.TryStartBufferedAction(
                    state,
                    Command(tick),
                    DodgeContent()
                        .WithKatana(katana)
                );

                if (state.Action.ComboIndex == 1 && state.Action.ActionStartedAtTick == tick)
                    return tick;

                state = PlayerCombatActions.Advance(
                    state,
                    default(InputCommand),
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            return uint.MaxValue;
        }

        /// <summary>Состояние в фиксации первого удара: он доигран, но действие ещё идёт.</summary>
        private static PlayerSimulationState InFirstStrikeFinish(uint endsAtTick)
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.Action.ActionId = (ushort)CombatActionId.Katana;
            state.Action.PhaseIndex = (byte)CombatActionPhase.Finish;
            state.Action.PhaseEndsAtTick = endsAtTick;
            state.Action.ComboIndex = 0;
            state.EquippedWeaponId = (ushort)CombatActionId.Katana;

            return state;
        }

        /// <summary>Состояние сразу после того, как первый удар доиграл вместе с фиксацией.</summary>
        private static PlayerSimulationState AfterFirstStrike(uint endedAtTick)
        {
            PlayerSimulationState state = InFirstStrikeFinish(endedAtTick);

            return PlayerCombatActions.Advance(
                state,
                default(InputCommand),
                endedAtTick - 1u,
                DodgeContent()
                    .WithKatana(Katana())
            );
        }

        private static MeleeWeaponDefinition Katana()
        {
            return MeleeWeaponDefinition.Create(
                (ushort)CombatActionId.Katana,
                Strike(FIRST_STRIKE_ID, 4, 2, 6),
                Strike(SECOND_STRIKE_ID, 5, 2, 6),
                Strike(THIRD_STRIKE_ID, 7, 3, 7)
            );
        }

        private static ComboStrike Strike(ushort id, int windup, int active, int recovery)
        {
            CombatActionDefinition action = CombatActionDefinition.Create(id)
                .WithWindupTicks(windup)
                .WithActiveTicks(active)
                .WithRecoveryTicks(recovery)
                .WithFinishTicks(FINISH_TICKS);

            return new ComboStrike(action, CONTINUE_WINDOW_TICKS);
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

            state = PlayerCombatActions.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            Assert.That(state.Action.ComboIndex, Is.EqualTo(0));

            for (uint tick = 1u; tick <= 20u; tick++)
            {
                InputCommand held = Held(tick, PlayerInputButtons.PrimaryAttack);

                state = PlayerCombatActions.Advance(
                    state,
                    default(InputCommand),
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                );
                state = PlayerCombatActions.AcceptInput(
                    state,
                    held,
                    DodgeContent()
                        .WithInputBufferTicks(PlayerCombatActions.INPUT_BUFFER_TICKS)
                        .WithKatana(katana)
                );
                state = PlayerCombatActions.TryStartBufferedAction(
                    state,
                    held,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            Assert.That(state.Action.ComboIndex, Is.EqualTo(1), "связка не продолжилась удержанием");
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

                state = PlayerCombatActions.AcceptInput(
                    state,
                    held,
                    DodgeContent()
                        .WithInputBufferTicks(PlayerCombatActions.INPUT_BUFFER_TICKS)
                        .WithKatana(katana)
                );
                state = PlayerCombatActions.TryStartBufferedAction(
                    state,
                    held,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None), "удержание начало удар само");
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

            state = PlayerCombatActions.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            state = PlayerCombatActions.TryStartBufferedAction(
                state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            for (uint tick = 1u; tick <= 34u; tick++)
            {
                InputCommand input = tick <= CLICK_TICKS
                    ? Held(tick, PlayerInputButtons.PrimaryAttack)
                    : Command(tick);

                state = PlayerCombatActions.Advance(
                    state,
                    default(InputCommand),
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                );
                state = PlayerCombatActions.AcceptInput(
                    state,
                    input,
                    DodgeContent()
                        .WithInputBufferTicks(PlayerCombatActions.INPUT_BUFFER_TICKS)
                        .WithKatana(katana)
                );
                state = PlayerCombatActions.TryStartBufferedAction(
                    state,
                    input,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            Assert.That(state.Action.ActionInstanceId, Is.EqualTo(1u), "одиночный клик дал больше одного удара");
        }

        /// <remarks>
        /// Прерывание ставит фазу <c>Stagger</c> и снимает действие, а гейт удара смотрел только
        /// на действие: отбитый парированием атакующий бил снова следующим же тиком.
        /// </remarks>
        [Test]
        public void StaggeredPlayer_StartsNoStrikeUntilTheStaggerEnds()
        {
            const uint STAGGER_ENDS_AT_TICK = 20u;

            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = Staggered(STAGGER_ENDS_AT_TICK);
            uint firstStrikeTick = FirstActionTick(state, katana, PlayerInputButtons.PrimaryAttack);

            Assert.That(firstStrikeTick, Is.EqualTo(STAGGER_ENDS_AT_TICK), "удар начался посреди прерывания");
        }

        [Test]
        public void StaggeredPlayer_DrawsNoBowUntilTheStaggerEnds()
        {
            const uint STAGGER_ENDS_AT_TICK = 20u;

            MeleeWeaponDefinition katana = CombatCatalogDefaults.CreateM5Baseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = Staggered(STAGGER_ENDS_AT_TICK);
            state.EquippedWeaponId = (ushort)CombatActionId.Bow;
            uint firstDrawTick = FirstActionTick(state, katana, PlayerInputButtons.PrimaryAttack);

            Assert.That(firstDrawTick, Is.EqualTo(STAGGER_ENDS_AT_TICK), "лук натянут посреди прерывания");
        }

        [Test]
        public void StaggeredPlayer_CannotSwitchWeaponAfterTheActionWasCleared()
        {
            const uint STAGGER_ENDS_AT_TICK = 20u;
            const uint SWITCH_TICK = 10u;

            PlayerSimulationState source = Staggered(STAGGER_ENDS_AT_TICK);
            source.EquippedWeaponId = (ushort)CombatActionId.Katana;

            PlayerSimulationState result = PlayerCombatActions.TrySwitchWeapon(
                source,
                Command(SWITCH_TICK, PlayerInputButtons.SwitchWeapon)
            );

            Assert.That(result.EquippedWeaponId, Is.EqualTo(source.EquippedWeaponId));
            Assert.That(result.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [Test]
        public void DeadPlayer_CannotSwitchWeaponFromNeutralAction()
        {
            const uint SWITCH_TICK = 10u;

            PlayerSimulationState source = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            source.IsDead = true;
            source.EquippedWeaponId = (ushort)CombatActionId.Katana;

            PlayerSimulationState result = PlayerCombatActions.TrySwitchWeapon(
                source,
                Command(SWITCH_TICK, PlayerInputButtons.SwitchWeapon)
            );

            Assert.That(result.EquippedWeaponId, Is.EqualTo(source.EquippedWeaponId));
        }

        [Test]
        public void NeutralPlayer_CanSwitchWeapon()
        {
            const uint SWITCH_TICK = 10u;

            PlayerSimulationState source = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            source.EquippedWeaponId = (ushort)CombatActionId.Katana;

            PlayerSimulationState result = PlayerCombatActions.TrySwitchWeapon(
                source,
                Command(SWITCH_TICK, PlayerInputButtons.SwitchWeapon)
            );

            Assert.That(result.EquippedWeaponId, Is.EqualTo((ushort)CombatActionId.Bow));
        }

        /// <summary>Жмёт кнопку каждый тик с десятого и возвращает тик, в котором действие началось.</summary>
        private static uint FirstActionTick(PlayerSimulationState state, MeleeWeaponDefinition katana, PlayerInputButtons button)
        {
            const uint FIRST_PRESS_TICK = 10u;
            const uint LAST_TICK = 40u;

            BowWeaponDefinition bow = CombatCatalogDefaults.CreateM5Baseline().BowWeaponById((ushort)CombatActionId.Bow);

            for (uint tick = FIRST_PRESS_TICK; tick <= LAST_TICK; tick++)
            {
                InputCommand press = Command(tick, button);

                state = PlayerCombatActions.AcceptInput(
                    state,
                    press,
                    DodgeContent()
                        .WithInputBufferTicks(BUFFER_TICKS)
                );
                state = PlayerCombatActions.TryStartBufferedAction(
                    state,
                    press,
                    DodgeContent()
                        .WithKatana(katana)
                        .WithBow(bow)
                );

                bool hasStarted = state.Action.ActionId != (ushort)CombatActionId.None;

                if (hasStarted)
                    return tick;

                state = PlayerCombatActions.Advance(
                    state,
                    press,
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                        .WithBow(bow)
                );
            }

            return uint.MaxValue;
        }

        private static PlayerCombatContent DodgeContent()
        {
            return new PlayerCombatContent(DodgeDefinition.Default);
        }

        private static PlayerSimulationState Staggered(uint endsAtTick)
        {
            PlayerSimulationState state = StateAt(MovementTestWorld.GroundPosition(0.5f, 0.5f));
            state.Action.PhaseIndex = (byte)CombatActionPhase.Stagger;
            state.Action.PhaseEndsAtTick = endsAtTick;

            return state;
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
