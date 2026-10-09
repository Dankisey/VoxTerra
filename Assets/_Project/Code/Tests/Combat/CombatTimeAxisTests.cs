using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Одна ось времени: и симуляция, и заявленные тики владельца живут в синхронной оси сети.
    /// </summary>
    /// <remarks>
    /// Тесты стерегут границу, на которой проект уже терял попадания. Раньше осей было три:
    /// собственный счётчик шагов раннера, локальный <c>LocalTick</c> клиента и локальный тик
    /// сервера. История поз писалась в первой, а заявленный тик приезжал во второй — и удары
    /// неведущего игрока разрешались не по той позе, а его выстрел сервер отвергал целиком.
    /// Разбор и решение — в <c>.claude/decisions.md</c>.
    ///
    /// Числа здесь нарочно разведены далеко: локальный тик маленький, заявленный — большой.
    /// Так тест падает при любой попытке снова взять «сейчас» из <c>InputCommand.Tick</c>.
    /// </remarks>
    [TestFixture]
    public sealed class CombatTimeAxisTests
    {
        private const uint LOCAL_TICK = 7u;
        private const uint NETWORK_TICK = 1207u;

        /// <summary>Часы, которые отдают заранее известный номер тика.</summary>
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

        /// <remarks>
        /// Пропуск тика в сети не должен накапливаться: система не ведёт своего счётчика,
        /// поэтому следующий шаг просто становится тем, что говорят часы.
        /// </remarks>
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

        /// <remarks>
        /// Часов нет только в edit-mode тестах, и там ось обязана остаться непрерывной.
        /// </remarks>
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

            state = PlayerCombatActions.TryStartBufferedAction(state, Command(), new PlayerCombatContent(DodgeDefinition.Default));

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
