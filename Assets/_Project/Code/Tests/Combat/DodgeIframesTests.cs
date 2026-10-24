using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Tests.Combat
{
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
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatStatusWriter _combatStatusWriter;
        private readonly StatusApplier _statusApplier;
        private readonly WindupTracking _windupTracking;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public DodgeIframesTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatStatusWriter = _testComposition.Get<CombatStatusWriter>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _windupTracking = _testComposition.Get<WindupTracking>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            _systems.Add(new ApplyDodgeIframesSystem(_contexts, _catalog, statusApplierDependency: _statusApplier));
            _systems.Add(new ExpireStatusesSystem(_contexts, combatStatusWriterDependency: _combatStatusWriter));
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

                bool isProtected = _combatInvulnerability.IsInvulnerable(dodger, _catalog.Definitions, tick);
                bool shouldBeProtected = tick >= FIRST_PROTECTED_TICK && tick < FIRST_UNPROTECTED_TICK;

                Assert.That(isProtected, Is.EqualTo(shouldBeProtected), "tick " + tick);
            }
        }

        [Test]
        public void DodgeIframes_RepeatedCommandOfTheStartTick_DoesNotExtendThem()
        {
            GameEntity dodger = CreateDodger(DODGE_STARTED_AT_TICK);

            RunTick(dodger, FIRST_PROTECTED_TICK);
            SetTick(FIRST_PROTECTED_TICK + 1u);
            _systems.Execute();

            Assert.That(_combatInvulnerability.UntilTick(dodger, _catalog.Definitions), Is.EqualTo(FIRST_UNPROTECTED_TICK));
        }

        [Test]
        public void NoDodge_GivesNoIframes()
        {
            GameEntity idle = CreateDodger(DODGE_STARTED_AT_TICK);
            idle.ReplaceCombatActionState(default(CombatActionState));

            RunTick(idle, FIRST_PROTECTED_TICK);

            Assert.That(_combatInvulnerability.UntilTick(idle, _catalog.Definitions), Is.EqualTo(0u));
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

        private InputCommand Command(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
        }
    }
}
