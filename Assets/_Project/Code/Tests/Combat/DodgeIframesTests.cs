using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Кадры рывка — статус, который вешает система рывка в тик их начала.</summary>
    /// <remarks>
    /// Срок обязан совпасть с прежним окном: рывок на тике 10 защищает с 11 по 17 включительно
    /// (<c>IframeStartTick</c> 1, конец 8). Раньше это число жило в состоянии игрока и в снимке
    /// reconcile; теперь его выводят из статуса, и владелец его не предсказывает.
    /// </remarks>
    [TestFixture]
    public sealed class DodgeIframesTests
    {
        private const uint DODGE_STARTED_AT_TICK = 10u;
        private const uint FIRST_PROTECTED_TICK = 11u;
        private const uint FIRST_UNPROTECTED_TICK = 18u;
        private const uint DODGER_ID = 1u;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new ApplyDodgeIframesSystem(_contexts, _catalog));
            _systems.Add(new ExpireStatusesSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void DodgeIframes_CoverTheSameTicksAsBefore()
        {
            GameEntity dodger = CreateDodger(DODGE_STARTED_AT_TICK);

            for (uint tick = DODGE_STARTED_AT_TICK; tick <= FIRST_UNPROTECTED_TICK; tick++)
            {
                RunTick(dodger, tick);

                bool isProtected = CombatInvulnerability.IsInvulnerable(dodger, _catalog.Definitions, tick);
                bool shouldBeProtected = tick >= FIRST_PROTECTED_TICK && tick < FIRST_UNPROTECTED_TICK;

                Assert.That(isProtected, Is.EqualTo(shouldBeProtected), "тик " + tick);
            }
        }

        /// <remarks>Статус ложится один раз: команда того же тика, пришедшая повторно, его не продлевает.</remarks>
        [Test]
        public void DodgeIframes_RepeatedCommandOfTheStartTick_DoesNotExtendThem()
        {
            GameEntity dodger = CreateDodger(DODGE_STARTED_AT_TICK);

            RunTick(dodger, FIRST_PROTECTED_TICK);
            SetTick(FIRST_PROTECTED_TICK + 1u);
            _systems.Execute();

            Assert.That(CombatInvulnerability.UntilTick(dodger, _catalog.Definitions), Is.EqualTo(FIRST_UNPROTECTED_TICK));
        }

        [Test]
        public void NoDodge_GivesNoIframes()
        {
            GameEntity idle = CreateDodger(DODGE_STARTED_AT_TICK);
            idle.ReplaceCombatActionState(default(CombatActionState));

            RunTick(idle, FIRST_PROTECTED_TICK);

            Assert.That(CombatInvulnerability.UntilTick(idle, _catalog.Definitions), Is.EqualTo(0u));
        }

        private GameEntity CreateDodger(uint startedAtTick)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(DODGER_ID);
            entity.AddInput(Command(startedAtTick));
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Dodge,
                    PhaseIndex = (byte)CombatActionPhase.Dodge,
                    PhaseStartedAtTick = startedAtTick,
                    PhaseEndsAtTick = startedAtTick + (uint)_catalog.Definitions.Dodge.DurationTicks,
                    ActionStartedAtTick = startedAtTick,
                    ActionInstanceId = 1u,
                    ClaimedTick = startedAtTick
                }
            );

            return entity;
        }

        private void RunTick(GameEntity dodger, uint tick)
        {
            dodger.ReplaceInput(Command(tick));
            SetTick(tick);
            _systems.Execute();
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
        }

        private static InputCommand Command(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
        }
    }
}
