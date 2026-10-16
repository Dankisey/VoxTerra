using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <remarks>
    /// Числа нарочно разведены далеко: локальный тик маленький, заявленный — большой. Так тест падает
    /// при любой попытке взять «сейчас» из <c>InputCommand.Tick</c>.
    /// </remarks>
    [TestFixture]
    public sealed class CombatTimeAxisTests
    {
        private const uint LOCAL_TICK = 7u;
        private const uint NETWORK_TICK = 1207u;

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

        /// <remarks>Часов нет только в edit-mode тестах.</remarks>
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
            state = PlayerCombatActions.AcceptInput(state, Command(PlayerInputButtons.Dodge), new PlayerCombatContent(DodgeDefinition.Default));
            state.Stamina = DodgeDefinition.Default.StaminaMax;

            PlayerCombatActions.TryStartBufferedAction(ref state, Command(), new PlayerCombatContent(DodgeDefinition.Default));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Dodge));
            Assert.That(state.Action.PhaseStartedAtTick, Is.EqualTo(NETWORK_TICK));
            Assert.That(state.Action.ActionStartedAtTick, Is.EqualTo(NETWORK_TICK));
            Assert.That(
                state.Action.PhaseEndsAtTick,
                Is.EqualTo(NETWORK_TICK + (uint)DodgeDefinition.Default.DurationTicks)
            );
        }

        [Test]
        public void BufferedInput_ExpiresInTheClaimedAxis()
        {
            PlayerSimulationState state = new PlayerSimulationState();

            state = PlayerCombatActions.AcceptInput(state, Command(PlayerInputButtons.PrimaryAttack), new PlayerCombatContent(DodgeDefinition.Default));

            Assert.That(
                state.BufferedInputUntilTick,
                Is.EqualTo(NETWORK_TICK + PlayerCombatActions.INPUT_BUFFER_TICKS)
            );
        }

        /// <summary>Намерение с маленьким локальным номером и большим заявленным тиком.</summary>
        private static InputCommand Command(PlayerInputButtons pressed = PlayerInputButtons.None)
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
