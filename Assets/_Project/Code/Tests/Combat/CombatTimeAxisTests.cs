using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatTimeAxisTests
    {
        private const uint LOCAL_TICK = 7u;
        private const uint NETWORK_TICK = 1207u;
        private readonly PlayerCombatActions _playerCombatActions;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatTimeAxisTests()
        {
            _playerCombatActions = _testComposition.Get<PlayerCombatActions>();
        }

        private sealed class StubClock : ISimulationClock
        {
            public uint Tick { get; set; }

            public float Alpha => 0f;
        }

        [Test]
        public void SimulationTick_TakesNetworkTick_NotItsOwnCounter()
        {
            Contexts contexts = new Contexts();
            StubClock clock = new StubClock { Tick = NETWORK_TICK };
            AdvanceSimulationTickSystem system = new AdvanceSimulationTickSystem(contexts, clock);

            system.Initialize();
            system.Execute();

            Assert.That(contexts.game.simulationTick.Value, Is.EqualTo((int)NETWORK_TICK));
        }

        [Test]
        public void SimulationTick_FollowsNetworkTickAcrossAJump()
        {
            Contexts contexts = new Contexts();
            StubClock clock = new StubClock { Tick = NETWORK_TICK };
            AdvanceSimulationTickSystem system = new AdvanceSimulationTickSystem(contexts, clock);

            system.Initialize();
            system.Execute();
            clock.Tick = NETWORK_TICK + 5u;
            system.Execute();

            Assert.That(contexts.game.simulationTick.Value, Is.EqualTo((int)(NETWORK_TICK + 5u)));
        }

        [Test]
        public void SimulationTick_WithoutClock_KeepsCounting()
        {
            Contexts contexts = new Contexts();
            AdvanceSimulationTickSystem system = new AdvanceSimulationTickSystem(contexts);

            system.Initialize();
            system.Execute();
            system.Execute();

            Assert.That(contexts.game.simulationTick.Value, Is.EqualTo(2));
        }

        [Test]
        public void StartedAction_StampsPhaseWithClaimedTick_NotLocalTick()
        {
            PlayerSimulationState state = new PlayerSimulationState();
            state = _playerCombatActions.AcceptInput(state, CommandWithFarClaimedTick(PlayerInputButtons.Dodge), new PlayerCombatContent(new DodgeDefinition()));
            state.Stamina.Current = new DodgeDefinition().StaminaMax;
            _playerCombatActions.TryStartBufferedAction(ref state, CommandWithFarClaimedTick(), new PlayerCombatContent(new DodgeDefinition()));

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.Combat.Action.PhaseStartedAtTick, Is.EqualTo(NETWORK_TICK));
            Assert.That(state.Combat.Action.ActionStartedAtTick, Is.EqualTo(NETWORK_TICK));
            Assert.That(
                state.Combat.Action.PhaseEndsAtTick,
                Is.EqualTo(NETWORK_TICK + (uint)new DodgeDefinition().DurationTicks)
            );
        }

        [Test]
        public void BufferedInput_ExpiresInTheClaimedAxis()
        {
            PlayerSimulationState state = new PlayerSimulationState();

            state = _playerCombatActions.AcceptInput(state, CommandWithFarClaimedTick(PlayerInputButtons.PrimaryAttack), new PlayerCombatContent(new DodgeDefinition()));

            Assert.That(
                state.Combat.BufferedInputUntilTick,
                Is.EqualTo(NETWORK_TICK + PlayerCombatActions.INPUT_BUFFER_TICKS)
            );
        }

        [Test]
        public void RemoteClaimFromTheFarFuture_IsClampedToTheServerTick()
        {
            const uint FUTURE_TICKS = 900u;
            RemoteInputSanitizer sanitizer = new RemoteInputSanitizer(new LookAngleLimiter());

            InputCommand sanitized = sanitizer.Sanitize(CommandClaiming(NETWORK_TICK + FUTURE_TICKS), CommandClaiming(NETWORK_TICK), NETWORK_TICK);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(NETWORK_TICK));
        }

        [TestCase(0u)]
        [TestCase(3u)]
        public void RemoteClaimRepeatingOrGoingBack_BecomesOneMoreThanThePrevious(uint ticksBack)
        {
            const uint HONEST_DELAY_TICKS = 5u;
            uint previousClaim = NETWORK_TICK - HONEST_DELAY_TICKS;
            RemoteInputSanitizer sanitizer = new RemoteInputSanitizer(new LookAngleLimiter());
            sanitizer.Sanitize(CommandClaiming(previousClaim), CommandClaiming(previousClaim), NETWORK_TICK);

            InputCommand sanitized = sanitizer.Sanitize(CommandClaiming(previousClaim - ticksBack), CommandClaiming(previousClaim), NETWORK_TICK + 1u);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(previousClaim + 1u));
        }

        [Test]
        public void RemoteClaimOlderThanTheRewindWindow_IsRaisedToTheWindowStart()
        {
            const uint TOO_OLD_TICKS = 100u;
            RemoteInputSanitizer sanitizer = new RemoteInputSanitizer(new LookAngleLimiter());

            InputCommand sanitized = sanitizer.Sanitize(CommandClaiming(NETWORK_TICK - TOO_OLD_TICKS), CommandClaiming(NETWORK_TICK), NETWORK_TICK);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(NETWORK_TICK - CombatHistory.MAX_REWIND_TICKS));
        }

        [Test]
        public void RemoteClaimAtTheServerTick_NeverGrowsPastIt()
        {
            RemoteInputSanitizer sanitizer = new RemoteInputSanitizer(new LookAngleLimiter());
            sanitizer.Sanitize(CommandClaiming(NETWORK_TICK), CommandClaiming(NETWORK_TICK), NETWORK_TICK);

            InputCommand sanitized = sanitizer.Sanitize(CommandClaiming(NETWORK_TICK), CommandClaiming(NETWORK_TICK), NETWORK_TICK);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(NETWORK_TICK));
        }

        [Test]
        public void RemoteClaimJumpingLikeAnOwnerSnap_IsFollowed()
        {
            const uint HONEST_DELAY_TICKS = 10u;
            uint previousClaim = NETWORK_TICK - HONEST_DELAY_TICKS;
            uint snappedClaim = previousClaim + 1u + (uint)ClaimedTickKeeper.SNAP_DISTANCE_TICKS + 1u;
            RemoteInputSanitizer sanitizer = new RemoteInputSanitizer(new LookAngleLimiter());
            sanitizer.Sanitize(CommandClaiming(previousClaim), CommandClaiming(previousClaim), NETWORK_TICK);

            InputCommand sanitized = sanitizer.Sanitize(CommandClaiming(snappedClaim), CommandClaiming(previousClaim), NETWORK_TICK + 1u);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(snappedClaim));
        }

        [Test]
        public void RemoteClaimSkippingOneTick_StillGrowsByOne()
        {
            const uint HONEST_DELAY_TICKS = 10u;
            uint previousClaim = NETWORK_TICK - HONEST_DELAY_TICKS;
            RemoteInputSanitizer sanitizer = new RemoteInputSanitizer(new LookAngleLimiter());
            sanitizer.Sanitize(CommandClaiming(previousClaim), CommandClaiming(previousClaim), NETWORK_TICK);

            InputCommand sanitized = sanitizer.Sanitize(CommandClaiming(previousClaim + 2u), CommandClaiming(previousClaim), NETWORK_TICK + 1u);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(previousClaim + 1u));
        }

        private InputCommand CommandClaiming(uint claimedTick)
        {
            InputCommand command = CommandWithFarClaimedTick();
            command.ClaimedTick = claimedTick;

            return command;
        }

        private InputCommand CommandWithFarClaimedTick(PlayerInputButtons pressed = PlayerInputButtons.None)
        {
            return new InputCommand(
                LOCAL_TICK,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                pressed,
                byte.MinValue,
                1,
                NETWORK_TICK
            );
        }
    }
}
