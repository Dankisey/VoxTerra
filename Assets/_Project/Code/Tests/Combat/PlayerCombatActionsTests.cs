using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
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
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly PlayerCombatActions _playerCombatActions;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerCombatActionsTests()
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _playerCombatActions = _testComposition.Get<PlayerCombatActions>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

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
            PlayerSimulationState finish = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            finish.Combat.Action.ActionId = (ushort)CombatActionId.Katana;
            finish.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Finish;
            finish.Stamina.Current = new DodgeDefinition().StaminaMax;

            finish = _playerCombatActions.AcceptInput(finish, Command(0u, PlayerInputButtons.Dodge), DodgeContent());
            _playerCombatActions.TryStartBufferedAction(ref finish, Command(0u), DodgeContent());

            Assert.That(finish.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void TryStartBufferedAction_DodgeCancelsKatanaRecoveryButNotActive()
        {
            PlayerSimulationState active = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            active.Combat.Action.ActionId = (ushort)CombatActionId.Katana;
            active.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Active;
            active.Combat.BufferedButtons = PlayerInputButtons.Dodge;
            active.Combat.BufferedInputUntilTick = 10u;

            PlayerSimulationState blocked = active;
            _playerCombatActions.TryStartBufferedAction(ref blocked, Command(5u), DodgeContent());

            Assert.That(blocked.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));

            active.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Recovery;

            PlayerSimulationState allowed = active;
            _playerCombatActions.TryStartBufferedAction(ref allowed, Command(5u), DodgeContent());

            Assert.That(allowed.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void AcceptInput_HigherPriorityRemainsWhenTwoButtonsAreBuffered()
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            state.Combat.Action.ActionId = (ushort)CombatActionId.Katana;
            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Active;

            state = _playerCombatActions.AcceptInput(state, Command(5u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            state = _playerCombatActions.AcceptInput(state, Command(6u, PlayerInputButtons.Dodge), DodgeContent());

            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));

            state.Combat.Action.ActionId = (ushort)CombatActionId.None;
            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Neutral;
            _playerCombatActions.TryStartBufferedAction(ref state, Command(6u), DodgeContent());

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
        }

        [Test]
        public void Advance_ExpiredOrZeroDurationActionReturnsToNeutral()
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            state.Combat.Action.ActionId = (ushort)CombatActionId.Dodge;
            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Dodge;
            state.Combat.Action.PhaseEndsAtTick = 5u;

            PlayerSimulationState result = _playerCombatActions.Advance(state, default(InputCommand), 5u, DodgeContent());

            Assert.That(result.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(result.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void Execute_ThreeDodgesSpendStaminaAndFourthIsRejected()
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            MovementBody body = Body();

            for (uint tick = 0u; tick < 36u; tick++)
            {
                PlayerInputButtons pressed = tick % 12u == 0u ? PlayerInputButtons.Dodge : PlayerInputButtons.None;
                state = Execute(state, Command(tick, pressed), body);
            }

            Assert.That(state.Stamina.Current, Is.EqualTo(10f));

            state = Execute(state, Command(36u, PlayerInputButtons.Dodge), body);

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Stamina.Current, Is.EqualTo(10f));
        }

        [Test]
        public void Execute_DodgeStopsAtVoxelWallAndReplaysIdentically()
        {
            _world.PlaceBlocksInBox(new int3(0, 11, 2), new int3(0, 12, 2), BlockType.Stone);
            PlayerSimulationState source = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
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
            Assert.That(first.Combat.Action.PhaseEndsAtTick, Is.EqualTo(replay.Combat.Action.PhaseEndsAtTick));
            Assert.That(first.Stamina.Current, Is.EqualTo(replay.Stamina.Current));
        }

        [Test]
        public void Execute_DodgeCapturesWorldDirectionWithoutStartingCombatMode()
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            MovementBody body = Body();
            InputCommand press = Command(0u, PlayerInputButtons.Dodge, new float2(1f, 0f));

            PlayerSimulationState started = Execute(state, press, body);
            PlayerSimulationState continued = Execute(started, Command(1u), body);

            Assert.That(started.Combat.Action.LockedYaw, Is.EqualTo(math.radians(90f)).Within(0.0001f));
            Assert.That(started.CombatModeUntilTick, Is.EqualTo(0u));
            Assert.That(continued.Movement.Position.x, Is.GreaterThan(started.Movement.Position.x));
            Assert.That(continued.Movement.Position.z, Is.EqualTo(started.Movement.Position.z).Within(0.0001f));
        }

        [Test]
        public void StrikeFromFreeMode_AimsWhereTheCameraLooksNotWhereTheBodyRuns()
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            InputCommand input = Command(0u, PlayerInputButtons.PrimaryAttack, new float2(1f, 0f));

            state = _playerCombatActions.AcceptInput(
                state,
                input,
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            PlayerSimulationState started = state;
            _playerCombatActions.TryStartBufferedAction(
                ref started,
                Command(0u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(started.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(started.Combat.Action.LockedYaw, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void TryStartBufferedAction_RegenDelayUsesAbsoluteTicks()
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            state.Combat.BufferedButtons = PlayerInputButtons.Dodge;
            state.Combat.BufferedInputUntilTick = 16u;
            state.Stamina.RegenBlockedUntilTick = 30u;
            _playerCombatActions.TryStartBufferedAction(ref state, Command(10u), DodgeContent());

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.Combat.Action.ActionStartedAtTick, Is.EqualTo(10u));
            Assert.That(state.Stamina.RegenBlockedUntilTick, Is.EqualTo(30u));
        }

        [Test]
        public void Katana_UsesCatalogPhasesAndWaitsForTheWindowInsteadOfCuttingTheStrike()
        {
            MeleeWeaponDefinition katana = _combatCatalogDefaults.CreateBaseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));

            state = _playerCombatActions.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0));
            Assert.That(state.Combat.Action.PhaseEndsAtTick, Is.EqualTo(6u));

            state = _playerCombatActions.Advance(
                state,
                default(InputCommand),
                5u,
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Active));

            state = _playerCombatActions.Advance(
                state,
                default(InputCommand),
                7u,
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Recovery));

            state = _playerCombatActions.Advance(
                state,
                default(InputCommand),
                11u,
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Finish));
            Assert.That(state.Combat.Action.PhaseEndsAtTick, Is.EqualTo(30u), "First hit hold ends at the wrong time");

            state = _playerCombatActions.AcceptInput(
                state,
                Command(14u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(14u),
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0), "Second hit started over the first hit hold");
            _playerCombatActions.TryStartBufferedAction(

                ref state,
                Command(17u),
                DodgeContent()
                    .WithKatana(katana)
            );
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(1));
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Windup));
            Assert.That(state.Combat.Action.ActionInstanceId, Is.EqualTo(2u));
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input, MovementBody body)
        {
            return _playerSimulationStep.Execute(state, input, body, _world, _world.MovementSettings, DodgeContent());
        }

        private MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = 6f,
                JumpSpeed = 9f
            };
        }

        [Test]
        public void TryStartBufferedAction_ContinuesComboInsideFinishWindow()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = _playerCombatActions.AcceptInput(
                state,
                Command(16u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(16u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(1));
        }

        [Test]
        public void TryStartBufferedAction_HoldsTheFinishPoseBeforeTheWindowOpens()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = _playerCombatActions.AcceptInput(
                state,
                Command(13u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(13u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0), "Second hit started before the window");
            Assert.That(state.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Finish));
            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.PrimaryAttack), "Input was lost");
        }

        [Test]
        public void TryStartBufferedAction_StartsComboAnewAfterActionEnded()
        {
            PlayerSimulationState state = AfterFirstStrike(22u);

            state = _playerCombatActions.AcceptInput(
                state,
                Command(24u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(24u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0));
        }

        [Test]
        public void TryStartBufferedAction_StartsNewComboAfterLastStrike()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);
            state.Combat.Action.ComboIndex = 2;

            state = _playerCombatActions.AcceptInput(
                state,
                Command(16u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(16u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Katana));
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0));
        }

        [Test]
        public void Dodge_CancelsTheFinishPoseAndForgetsTheCombo()
        {
            PlayerSimulationState state = InFirstStrikeFinish(22u);

            state = _playerCombatActions.AcceptInput(state, Command(13u, PlayerInputButtons.Dodge), DodgeContent());
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(13u),
                DodgeContent()
                    .WithKatana(Katana())
            );

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0));
        }

        [Test]
        public void ComboTimeline_AcceptsEarlyAndLatePressesButNeverStartsBeforeTheWindow()
        {
            for (uint pressTick = 1u; pressTick <= 21u; pressTick++)
            {
                bool hasSecondStrike = TryGetSecondStrikeTick(pressTick, out uint secondStrikeTick);
                Assert.That(hasSecondStrike, Is.True, "Input at tick " + pressTick + " did not start the second hit");

                Assert.That(
                    secondStrikeTick,
                    Is.InRange(15u, 21u),
                    "Input at tick " + pressTick + " did not start the second hit in the hold window"
                );
            }

            Assert.That(TryGetSecondStrikeTick(22u, out _), Is.False, "Action did not end on time");
        }

        private bool TryGetSecondStrikeTick(uint pressTick, out uint secondStrikeTick)
        {
            MeleeWeaponDefinition katana = Katana();
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            state.Combat.EquippedWeaponId = (ushort)CombatActionId.Katana;

            state = _testComposition.Get<PlayerCombatActions>().AcceptInput(
                state,
                Command(0u, PlayerInputButtons.PrimaryAttack),
                DodgeContent()
                    .WithInputBufferTicks(BUFFER_TICKS)
            );
            _testComposition.Get<PlayerCombatActions>().TryStartBufferedAction(
                ref state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0), "First hit did not start");

            for (uint tick = 1u; tick <= 60u; tick++)
            {
                PlayerInputButtons pressed = tick == pressTick
                    ? PlayerInputButtons.PrimaryAttack
                    : PlayerInputButtons.None;

                state = _testComposition.Get<PlayerCombatActions>().AcceptInput(
                    state,
                    Command(tick, pressed),
                    DodgeContent()
                        .WithInputBufferTicks(BUFFER_TICKS)
                );
                _testComposition.Get<PlayerCombatActions>().TryStartBufferedAction(
                    ref state,
                    Command(tick),
                    DodgeContent()
                        .WithKatana(katana)
                );

                if (state.Combat.Action.ComboIndex == 1 && state.Combat.Action.ActionStartedAtTick == tick)
                {
                    secondStrikeTick = tick;

                    return true;
                }

                state = _testComposition.Get<PlayerCombatActions>().Advance(
                    state,
                    default(InputCommand),
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            secondStrikeTick = default;

            return false;
        }

        private PlayerSimulationState InFirstStrikeFinish(uint endsAtTick)
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            state.Combat.Action.ActionId = (ushort)CombatActionId.Katana;
            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Finish;
            state.Combat.Action.PhaseEndsAtTick = endsAtTick;
            state.Combat.Action.ComboIndex = 0;
            state.Combat.EquippedWeaponId = (ushort)CombatActionId.Katana;

            return state;
        }

        private PlayerSimulationState AfterFirstStrike(uint endedAtTick)
        {
            PlayerSimulationState state = InFirstStrikeFinish(endedAtTick);

            return _testComposition.Get<PlayerCombatActions>().Advance(
                state,
                default(InputCommand),
                endedAtTick - 1u,
                DodgeContent()
                    .WithKatana(Katana())
            );
        }

        private MeleeWeaponDefinition Katana()
        {
            return _testComposition.Get<MeleeWeaponDefinition.MeleeWeaponDefinitionCreator>().Create(
                (ushort)CombatActionId.Katana,
                Strike(FIRST_STRIKE_ID, 4, 2, 6),
                Strike(SECOND_STRIKE_ID, 5, 2, 6),
                Strike(THIRD_STRIKE_ID, 7, 3, 7)
            );
        }

        private ComboStrike Strike(ushort id, int windup, int active, int recovery)
        {
            CombatActionDefinition action = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>().Create(id)
                .WithWindupTicks(windup)
                .WithActiveTicks(active)
                .WithRecoveryTicks(recovery)
                .WithFinishTicks(FINISH_TICKS);

            return new ComboStrike(action, CONTINUE_WINDOW_TICKS);
        }

        [Test]
        public void HeldAttack_ContinuesTheComboWithoutANewPress()
        {
            MeleeWeaponDefinition katana = _combatCatalogDefaults.CreateBaseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));

            state = _playerCombatActions.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(0));

            for (uint tick = 1u; tick <= 20u; tick++)
            {
                InputCommand held = Held(tick, PlayerInputButtons.PrimaryAttack);

                state = _playerCombatActions.Advance(
                    state,
                    default(InputCommand),
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                );
                state = _playerCombatActions.AcceptInput(
                    state,
                    held,
                    DodgeContent()
                        .WithInputBufferTicks(PlayerCombatActions.INPUT_BUFFER_TICKS)
                        .WithKatana(katana)
                );
                _playerCombatActions.TryStartBufferedAction(
                    ref state,
                    held,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            Assert.That(state.Combat.Action.ComboIndex, Is.EqualTo(1), "Holding did not continue the combo");
        }

        [Test]
        public void HeldAttack_StartsNothingOnItsOwn()
        {
            MeleeWeaponDefinition katana = _combatCatalogDefaults.CreateBaseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));

            for (uint tick = 0u; tick <= 10u; tick++)
            {
                InputCommand held = Held(tick, PlayerInputButtons.PrimaryAttack);

                state = _playerCombatActions.AcceptInput(
                    state,
                    held,
                    DodgeContent()
                        .WithInputBufferTicks(PlayerCombatActions.INPUT_BUFFER_TICKS)
                        .WithKatana(katana)
                );
                _playerCombatActions.TryStartBufferedAction(
                    ref state,
                    held,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None), "Holding started a hit on its own");
        }

        [Test]
        public void ShortClick_PlaysExactlyOneStrike()
        {
            const uint CLICK_TICKS = 3u;

            MeleeWeaponDefinition katana = _combatCatalogDefaults.CreateBaseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));

            state = _playerCombatActions.AcceptInput(state, Command(0u, PlayerInputButtons.PrimaryAttack), DodgeContent());
            _playerCombatActions.TryStartBufferedAction(
                ref state,
                Command(0u),
                DodgeContent()
                    .WithKatana(katana)
            );

            for (uint tick = 1u; tick <= 34u; tick++)
            {
                InputCommand input = tick <= CLICK_TICKS
                    ? Held(tick, PlayerInputButtons.PrimaryAttack)
                    : Command(tick);

                state = _playerCombatActions.Advance(
                    state,
                    default(InputCommand),
                    tick,
                    DodgeContent()
                        .WithKatana(katana)
                );
                state = _playerCombatActions.AcceptInput(
                    state,
                    input,
                    DodgeContent()
                        .WithInputBufferTicks(PlayerCombatActions.INPUT_BUFFER_TICKS)
                        .WithKatana(katana)
                );
                _playerCombatActions.TryStartBufferedAction(
                    ref state,
                    input,
                    DodgeContent()
                        .WithKatana(katana)
                );
            }

            Assert.That(state.Combat.Action.ActionInstanceId, Is.EqualTo(1u), "Single click caused more than one hit");
        }

        [Test]
        public void StaggeredPlayer_StartsNoStrikeUntilTheStaggerEnds()
        {
            const uint STAGGER_ENDS_AT_TICK = 20u;

            MeleeWeaponDefinition katana = _combatCatalogDefaults.CreateBaseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = Staggered(STAGGER_ENDS_AT_TICK);
            uint firstStrikeTick = FirstActionTickWhenPressedEveryTick(state, katana, PlayerInputButtons.PrimaryAttack);

            Assert.That(firstStrikeTick, Is.EqualTo(STAGGER_ENDS_AT_TICK), "Hit started during interruption");
        }

        [Test]
        public void StaggeredPlayer_DrawsNoBowUntilTheStaggerEnds()
        {
            const uint STAGGER_ENDS_AT_TICK = 20u;

            MeleeWeaponDefinition katana = _combatCatalogDefaults.CreateBaseline().MeleeWeaponById((ushort)CombatActionId.Katana);
            PlayerSimulationState state = Staggered(STAGGER_ENDS_AT_TICK);
            state.Combat.EquippedWeaponId = (ushort)CombatActionId.Bow;
            uint firstDrawTick = FirstActionTickWhenPressedEveryTick(state, katana, PlayerInputButtons.PrimaryAttack);

            Assert.That(firstDrawTick, Is.EqualTo(STAGGER_ENDS_AT_TICK), "Bow drawn during interruption");
        }

        [Test]
        public void StaggeredPlayer_CannotSwitchWeaponAfterTheActionWasCleared()
        {
            const uint STAGGER_ENDS_AT_TICK = 20u;
            const uint SWITCH_TICK = 10u;

            PlayerSimulationState source = Staggered(STAGGER_ENDS_AT_TICK);
            source.Combat.EquippedWeaponId = (ushort)CombatActionId.Katana;

            PlayerSimulationState result = _playerCombatActions.SwitchWeaponIfPressedAtRest(
                source,
                Command(SWITCH_TICK, PlayerInputButtons.SwitchWeapon)
            );

            Assert.That(result.Combat.EquippedWeaponId, Is.EqualTo(source.Combat.EquippedWeaponId));
            Assert.That(result.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [Test]
        public void DeadPlayer_CannotSwitchWeaponFromNeutralAction()
        {
            const uint SWITCH_TICK = 10u;

            PlayerSimulationState source = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            source.Health.IsDead = true;
            source.Combat.EquippedWeaponId = (ushort)CombatActionId.Katana;

            PlayerSimulationState result = _playerCombatActions.SwitchWeaponIfPressedAtRest(
                source,
                Command(SWITCH_TICK, PlayerInputButtons.SwitchWeapon)
            );

            Assert.That(result.Combat.EquippedWeaponId, Is.EqualTo(source.Combat.EquippedWeaponId));
        }

        [Test]
        public void NeutralPlayer_CanSwitchWeapon()
        {
            const uint SWITCH_TICK = 10u;

            PlayerSimulationState source = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            source.Combat.EquippedWeaponId = (ushort)CombatActionId.Katana;

            PlayerSimulationState result = _playerCombatActions.SwitchWeaponIfPressedAtRest(
                source,
                Command(SWITCH_TICK, PlayerInputButtons.SwitchWeapon)
            );

            Assert.That(result.Combat.EquippedWeaponId, Is.EqualTo((ushort)CombatActionId.Bow));
        }

        private uint FirstActionTickWhenPressedEveryTick(PlayerSimulationState state, MeleeWeaponDefinition katana, PlayerInputButtons button)
        {
            const uint FIRST_PRESS_TICK = 10u;
            const uint LAST_TICK = 40u;

            BowWeaponDefinition bow = _testComposition.Get<CombatCatalogDefaults>().CreateBaseline().BowWeaponById((ushort)CombatActionId.Bow);

            for (uint tick = FIRST_PRESS_TICK; tick <= LAST_TICK; tick++)
            {
                InputCommand press = Command(tick, button);

                state = _testComposition.Get<PlayerCombatActions>().AcceptInput(
                    state,
                    press,
                    DodgeContent()
                        .WithInputBufferTicks(BUFFER_TICKS)
                );
                _testComposition.Get<PlayerCombatActions>().TryStartBufferedAction(
                    ref state,
                    press,
                    DodgeContent()
                        .WithKatana(katana)
                        .WithBow(bow)
                );

                bool hasStarted = state.Combat.Action.ActionId != (ushort)CombatActionId.None;

                if (hasStarted)
                    return tick;

                state = _testComposition.Get<PlayerCombatActions>().Advance(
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

        private PlayerCombatContent DodgeContent()
        {
            return new PlayerCombatContent(new DodgeDefinition());
        }

        private PlayerSimulationState Staggered(uint endsAtTick)
        {
            PlayerSimulationState state = StateAt(new GroundPositionFinder().At(0.5f, 0.5f));
            state.Combat.Action.PhaseIndex = (byte)CombatActionPhase.Stagger;
            state.Combat.Action.PhaseEndsAtTick = endsAtTick;

            return state;
        }

        private InputCommand Held(uint tick, PlayerInputButtons held)
        {
            return new InputCommand(tick, default(float2), 0f, 0f, false, held, PlayerInputButtons.None, 0, 0);
        }

        private InputCommand Command(uint tick, PlayerInputButtons pressed = PlayerInputButtons.None, float2 moveAxis = default)
        {
            return new InputCommand(tick, moveAxis, 0f, 0f, false, PlayerInputButtons.None, pressed, 0, 0);
        }

        private PlayerSimulationState StateAt(float3 position)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = position,
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = { Current = new DodgeDefinition().StaminaMax },
            };
        }
    }
}
