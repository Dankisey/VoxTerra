using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class HealthFeatureTests
    {
        private const int PARRY_OPENED_AT_TICK = 10;
        private const int PARRY_DURATION_TICKS = 18;
        private const int SPAWN_PROTECTION_TICKS = 60;
        private const int DODGE_IFRAME_TICKS = 7;
        private const int SMOKE_INVULNERABLE_TICKS = 60;
        private const int INVISIBLE_TICKS = 900;
        private const int SHORT_INVISIBLE_TICKS = 30;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;

        private const ushort SMOKE_INVULNERABILITY_STATUS_ID = 5;
        private const ushort INVISIBILITY_STATUS_ID = 6;
        private const ushort PARRY_STATUS_ID = 7;
        private const ushort UNPARRYABLE_ACTION_ID = 77;
        private const ushort DODGE_IFRAMES_STATUS_ID = 9;
        private const ushort SPAWN_PROTECTION_STATUS_ID = 10;
        private const ushort SHORT_INVISIBILITY_STATUS_ID = 11;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private StatusDefinition _smokeInvulnerability;
        private StatusDefinition _invisibility;
        private StatusDefinition _shortInvisibility;
        private StatusDefinition _parryWindow;
        private StatusDefinition _dodgeIframes;
        private CombatActionDefinition _unparryableBlow;
        private StatusDefinition _spawnProtection;

        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatInvisibility _combatInvisibility;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatModeRules _combatModeRules;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly StatusApplier _statusApplier;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public HealthFeatureTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatInvisibility = _testComposition.Get<CombatInvisibility>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatModeRules = _testComposition.Get<CombatModeRules>();
            _parryWindowRules = _testComposition.Get<ParryWindowRules>();
            _statusApplier = _testComposition.Get<StatusApplier>();
        }

        private CombatCatalogData Definitions => _catalog.Definitions;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CreateDefinitions());
            _systems = new Systems();
            _systems.Add(new ValidateDamageRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            _systems.Add(new FilterDamageByPvPSystem(_contexts, playerInteractionDependency: _testComposition.Get<PlayerInteraction>()));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog, combatInvulnerabilityDependency: _combatInvulnerability));
            _systems.Add(new ApplyDamageSystem(_contexts, _catalog,
                    combatDamageDependency: _testComposition.Get<CombatDamage>(),
                    combatInvisibilityDependency: _combatInvisibility,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    combatModeRules: _combatModeRules
                ));
            _systems.Add(new MarkDeadSystem(_contexts, _catalog, combatActionStateMachine: _combatActionStateMachine));
            _systems.Add(new RegenerateHealthSystem(_contexts, _catalog, combatModeRulesDependency: _combatModeRules));
            _systems.Add(new RespawnDeadSystem(_contexts, _catalog,
                    spawnProtectionGiverDependency: _testComposition.Get<SpawnProtectionGiver>(),
                    combatActionStateMachine: _combatActionStateMachine
                ));
            _systems.Add(new CleanupDamageRequestsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_unparryableBlow);
        }

        [TestCase(true, true, 1, 2, 80f)]
        [TestCase(true, true, 1, 1, 100f)]
        [TestCase(true, false, 1, 2, 100f)]
        [TestCase(false, true, 1, 2, 100f)]
        public void Execute_PlayerDamageRequiresMutualPvPAndDifferentTeams(
            bool sourcePvP,
            bool targetPvP,
            byte sourceTeam,
            byte targetTeam,
            float expectedHealth
        )
        {
            GameEntity source = CreateCombatant(1u, 100f, sourceTeam, sourcePvP);
            GameEntity target = CreateCombatant(2u, 100f, targetTeam, targetPvP);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(expectedHealth));
        }

        [Test]
        public void SpawnProtection_BlocksDamage()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Give(target, _spawnProtection, 1u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void DodgeIframes_BlockDamageUntilTheStatusEnds()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Give(target, _dodgeIframes, 6u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 6u);
            ExecuteAndClean(6u);

            Assert.That(target.health.Current, Is.EqualTo(100f));

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 13u);
            ExecuteAndClean(13u);

            Assert.That(target.health.Current, Is.EqualTo(80f));
        }

        [Test]
        public void Execute_OverkillMarksDeathOnlyOnceAndCancelsAction()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 10f, 2, true);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 100f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(0f));
            Assert.That(target.isDead, Is.True);
            Assert.That(target.deathTick.Value, Is.EqualTo(1u));
            Assert.That(target.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Dead));

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 5f, 2u);
            ExecuteAndClean(2u);

            Assert.That(target.deathTick.Value, Is.EqualTo(1u));
        }

        [Test]
        public void Execute_RegenerationWaitsForDamageDelayAndFreeMode()
        {
            GameEntity target = CreateCombatant(1u, 50f, 1, false);
            target.ReplaceLastDamagedTick(0u);

            ExecuteAndClean((uint)HealthDefinition.DEFAULT_REGEN_DELAY_TICKS - 1u);

            Assert.That(target.health.Current, Is.EqualTo(50f));

            float healthAfterOneRegen = 50f + HealthDefinition.DEFAULT_REGEN_PER_TICK;

            ExecuteAndClean((uint)HealthDefinition.DEFAULT_REGEN_DELAY_TICKS);

            Assert.That(target.health.Current, Is.EqualTo(healthAfterOneRegen).Within(0.00001f));

            target.ReplaceCombatModeUntilTick(200u);
            ExecuteAndClean(100u);

            Assert.That(target.health.Current, Is.EqualTo(healthAfterOneRegen).Within(0.00001f));
        }

        [Test]
        public void Execute_RespawnRestoresCoreStateAndStartsProtection()
        {
            GameEntity target = CreateCombatant(1u, 0f, 1, false);
            target.isDead = true;
            target.ReplaceRespawnAtTick(10u);
            target.ReplacePosition(new float3(9f, 9f, 9f));
            target.ReplaceSpawnPosition(new float3(2f, 3f, 4f));
            target.ReplaceStamina(1f);
            target.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Dodge,
                    PhaseIndex = (byte)CombatActionPhase.Dodge,
                    PhaseStartedAtTick = 1u,
                    PhaseEndsAtTick = 13u,
                    ActionStartedAtTick = 1u,
                    ActionInstanceId = 1u
                }
            );

            ExecuteAndClean(9u);

            Assert.That(target.isDead, Is.True);

            ExecuteAndClean(10u);

            Assert.That(target.isDead, Is.False);
            Assert.That(target.health.Current, Is.EqualTo(target.health.Max));
            Assert.That(target.position.Value, Is.EqualTo(new float3(2f, 3f, 4f)));
            Assert.That(target.stamina.Value, Is.EqualTo(new DodgeDefinition().StaminaMax));
            Assert.That(_combatInvulnerability.UntilTick(target, Definitions), Is.EqualTo(10u + (uint)SPAWN_PROTECTION_TICKS));
            Assert.That(target.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void Execute_AppliedDamage_RevealsBothTheVictimAndTheAttacker()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Give(source, _invisibility, 1u);
            Give(target, _invisibility, 1u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(80f));
            Assert.That(_combatInvisibility.IsHidden(target, Definitions, 1u), Is.False, "Damaged actor must become visible");
            Assert.That(_combatInvisibility.IsHidden(source, Definitions, 1u), Is.False, "Attacker must become visible");
            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(0), "Entire status is removed");
        }

        [Test]
        public void Execute_DamageBlockedBySpawnProtection_KeepsInvisibility()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Give(target, _spawnProtection, 1u);
            Give(source, _invisibility, 1u);
            Give(target, _invisibility, 1u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));
            Assert.That(_combatInvisibility.IsHidden(target, Definitions, 1u), Is.True);
            Assert.That(_combatInvisibility.IsHidden(source, Definitions, 1u), Is.True);
        }

        [Test]
        public void SmokedAttacker_LosesInvulnerabilityWhenItDealsDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            Give(attacker, _smokeInvulnerability, 1u);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(80f), "Counterattack must land");
        }

        [Test]
        public void SmokedAttacker_KeepsInvulnerabilityAfterIndirectDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            Give(attacker, _smokeInvulnerability, 1u);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u, isIndirect: true);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void IndirectDamage_DoesNotTurnCombatModeOn()
        {
            const uint NO_SOURCE = 0u;
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity drowning = CreateCombatant(2u, 100f, 2, true);
            GameEntity burning = CreateCombatant(3u, 100f, 3, true);
            GameEntity struck = CreateCombatant(4u, 100f, 4, true);

            CreateDamageRequest(drowning.networkId.Value, NO_SOURCE, 10f, 1u, isIndirect: true);
            CreateDamageRequest(burning.networkId.Value, attacker.networkId.Value, 10f, 1u, isIndirect: true);
            CreateDamageRequest(struck.networkId.Value, attacker.networkId.Value, 10f, 1u);
            ExecuteAndClean(1u);

            Assert.That(drowning.health.Current, Is.EqualTo(90f), "Damage was applied");
            Assert.That(_combatModeRules.IsActive(drowning.combatModeUntilTick.Value, 1u), Is.False, "Drowning does not enter combat");
            Assert.That(_combatModeRules.IsActive(burning.combatModeUntilTick.Value, 1u), Is.False, "Neither do burning and traps");
            Assert.That(_combatModeRules.IsActive(struck.combatModeUntilTick.Value, 1u), Is.True, "Hit enters combat");
        }

        [Test]
        public void SpawnProtectedAttacker_KeepsProtectionWhenItDealsDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            Give(attacker, _spawnProtection, 1u);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void Invisibility_FromTwoStatuses_LastsUntilTheLaterEnd()
        {
            GameEntity target = CreateCombatant(2u, 100f, 2, true);

            Give(target, _invisibility, 10u);
            Give(target, _shortInvisibility, 10u);

            Assert.That(_combatInvisibility.UntilTick(target, Definitions), Is.EqualTo(910u));
        }

        [Test]
        public void Cleanup_ProtectionStatusRequests_LiveExactlyOneTick()
        {
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Systems systems = new Systems();
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog,
                    statusApplierDependency: _statusApplier,
                    statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
                ));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Initialize();

            SetTick(10);
            RequestStatus(target, INVISIBILITY_STATUS_ID);
            RequestStatus(target, PARRY_STATUS_ID);
            systems.Execute();
            systems.Cleanup();

            Assert.That(_combatInvisibility.UntilTick(target, Definitions), Is.EqualTo(910u));
            Assert.That(_parryWindowRules.UntilTick(target, Definitions), Is.EqualTo(28u));

            SetTick(11);
            systems.Execute();
            systems.Cleanup();

            Assert.That(_combatInvisibility.UntilTick(target, Definitions), Is.EqualTo(910u), "Invisibility must end");
            Assert.That(_parryWindowRules.UntilTick(target, Definitions), Is.EqualTo(28u), "Parry window must close");
            systems.TearDown();
        }

        [Test]
        public void Parry_JudgesAStrikeAtItsOwnTick_NotAtArrival()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 20u, arrivalTick: 30u);

            Assert.That(defender.health.Current, Is.EqualTo(100f), "Hit inside the window must be caught");
            parry.TearDown();
        }

        [Test]
        public void Parry_DoesNotCatchAStrikeMadeBeforeTheWindowOpened()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 5u, arrivalTick: 12u);

            Assert.That(defender.health.Current, Is.EqualTo(80f), "Hit before window opens is not parried");
            parry.TearDown();
        }

        [Test]
        public void Parry_SpentWindow_DoesNotCatchAnEarlierStrike()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 15u, arrivalTick: 15u);

            Assert.That(defender.health.Current, Is.EqualTo(100f), "First hit was caught");
            Assert.That(_parryWindowRules.UntilTick(defender, Definitions), Is.EqualTo(0u), "Caught hit removes the window status");

            StrikeWithKatana(parry, attacker, defender, claimedTick: 12u, arrivalTick: 16u);

            Assert.That(defender.health.Current, Is.EqualTo(80f), "Second hit passed through the spent window");
            parry.TearDown();
        }

        [Test]
        public void Parry_RemembersTheTickOfTheStrikeItCaught()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);

            Assert.That(
                _parryWindowRules.CaughtAtTick(defender), Is.EqualTo(ParryWindowRules.NEVER_CAUGHT), "Window has not caught anything yet");

            StrikeWithKatana(parry, attacker, defender, claimedTick: 20u, arrivalTick: 30u);

            Assert.That(_parryWindowRules.CaughtAtTick(defender), Is.EqualTo(20u), "Window must remember the caught hit tick");
            parry.TearDown();
        }

        [Test]
        public void ParryRules_StrikeOnTheCaughtTickStaysParried_TheNextOneDoesNot()
        {
            uint closedWindowUntilTick = 0u;
            uint caughtAtTick = 20u;
            uint nextTick = caughtAtTick + 1u;

            bool isCaughtStrikeParried = _parryWindowRules.IsStrikeParriedAt(closedWindowUntilTick, caughtAtTick, caughtAtTick);
            bool isNextStrikeParried = _parryWindowRules.IsStrikeParriedAt(closedWindowUntilTick, caughtAtTick, nextTick);

            Assert.That(isCaughtStrikeParried, Is.True, "Caught hit stays parried after the window closes");
            Assert.That(isNextStrikeParried, Is.False, "Closed window does not parry the next hit");
        }

        [Test]
        public void ParryRules_OpenWindowParriesAStrike_NeverCaughtDoesNotParryTickZero()
        {
            uint openWindowUntilTick = 28u;
            uint strikeTick = 20u;
            uint noWindowUntilTick = 0u;
            uint firstTick = 0u;

            bool isStrikeInOpenWindowParried = _parryWindowRules.IsStrikeParriedAt(openWindowUntilTick, ParryWindowRules.NEVER_CAUGHT, strikeTick);
            bool isFirstTickParriedWithoutWindow = _parryWindowRules.IsStrikeParriedAt(noWindowUntilTick, ParryWindowRules.NEVER_CAUGHT, firstTick);

            Assert.That(isStrikeInOpenWindowParried, Is.True, "Hit inside the open window is parried");
            Assert.That(isFirstTickParriedWithoutWindow, Is.False, "No-catch value must differ from a hit at tick zero");
        }

        [Test]
        public void Parry_LetsAnUnparryableStrikeThrough_AndKeepsTheWindowOpen()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();
            CombatActionState heavyBlow = _combatActionStateMachine.Idle;
            heavyBlow.ActionId = (ushort)CombatActionId.CreatureAttack;
            heavyBlow.DefinitionId = UNPARRYABLE_ACTION_ID;
            heavyBlow.PhaseIndex = (byte)CombatActionPhase.Active;

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            attacker.ReplaceCombatActionState(heavyBlow);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 20u, arrivalTick: 20u);

            Assert.That(defender.health.Current, Is.EqualTo(80f), "Unparryable hit passes through the window");
            Assert.That(_parryWindowRules.UntilTick(defender, Definitions), Is.GreaterThan(0u), "Window is not spent");
            parry.TearDown();
        }

        private Systems CreateParryPipeline()
        {
            Systems systems = new Systems();
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog,
                    statusApplierDependency: _statusApplier,
                    statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
                ));
            systems.Add(new ValidateDamageRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            systems.Add(new FilterDamageByPvPSystem(_contexts, playerInteractionDependency: _testComposition.Get<PlayerInteraction>()));
            systems.Add(new FilterParriedDamageSystem(_contexts, new EmptyWorld(), _catalog,
                    claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(),
                    combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                    combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(),
                    lookDirectionDependency: _testComposition.Get<LookDirection>(),
                    parryWindowRulesDependency: _parryWindowRules,
                    playerInteractionDependency: _testComposition.Get<PlayerInteraction>(),
                    projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(),
                    projectilePredictionKeyDependency: _testComposition.Get<ProjectilePredictionKey>(),
                    statusRemoverDependency: _testComposition.Get<StatusRemover>(),
                    combatActionStateMachine: _combatActionStateMachine,
                    movementStep: _movementStep
                ));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog, combatInvulnerabilityDependency: _combatInvulnerability));
            systems.Add(new ApplyDamageSystem(_contexts, _catalog,
                    combatDamageDependency: _testComposition.Get<CombatDamage>(),
                    combatInvisibilityDependency: _combatInvisibility,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    combatModeRules: _combatModeRules
                ));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private void OpenParryWindow(Systems systems, GameEntity defender, int tick)
        {
            SetTick(tick);
            RequestStatus(defender, PARRY_STATUS_ID);
            systems.Execute();
            systems.Cleanup();
        }

        private void StrikeWithKatana(Systems systems, GameEntity attacker, GameEntity defender, uint claimedTick, uint arrivalTick)
        {
            InputCommand strikeCommand = new InputCommand(claimedTick, float2.zero, 0f, 0f, false);
            attacker.ReplaceInput(strikeCommand);

            SetTick((int)arrivalTick);
            CreateDamageRequest(defender.networkId.Value, attacker.networkId.Value, 20f, claimedTick);
            systems.Execute();
            systems.Cleanup();
        }

        private void Give(GameEntity carrier, StatusDefinition status, uint tick)
        {
            _statusApplier.Apply(carrier, status, carrier.networkId.Value, 1f, tick);
        }

        private void RequestStatus(GameEntity carrier, ushort statusId)
        {
            uint carrierNetworkId = carrier.networkId.Value;

            _contexts.game.CreateEntity().AddStatusApplyRequest(carrierNetworkId, carrierNetworkId, statusId, 1f, 0u);
        }

        private void SetTick(int tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick(tick);
            else
                _contexts.game.SetSimulationTick(tick);
        }

        private CombatCatalogData CreateDefinitions()
        {
            _smokeInvulnerability = Lasting(SMOKE_INVULNERABILITY_STATUS_ID, SMOKE_INVULNERABLE_TICKS, new InvulnerabilityLastingEffectData(true));
            _invisibility = Lasting(INVISIBILITY_STATUS_ID, INVISIBLE_TICKS, new InvisibilityLastingEffectData());
            _shortInvisibility = Lasting(SHORT_INVISIBILITY_STATUS_ID, SHORT_INVISIBLE_TICKS, new InvisibilityLastingEffectData());
            _parryWindow = Lasting(PARRY_STATUS_ID, PARRY_DURATION_TICKS, new ParryWindowLastingEffectData(null));
            _dodgeIframes = Lasting(DODGE_IFRAMES_STATUS_ID, DODGE_IFRAME_TICKS, new InvulnerabilityLastingEffectData(false));
            _spawnProtection = Lasting(SPAWN_PROTECTION_STATUS_ID, SPAWN_PROTECTION_TICKS, new InvulnerabilityLastingEffectData(false));
            _unparryableBlow = _combatActionDefinitionCreator.Create(UNPARRYABLE_ACTION_ID);
            _unparryableBlow.SetUnparryable(true);

            return new CombatCatalogData(
                new AbilityDefinition[0],
                new[] { _smokeInvulnerability, _invisibility, _shortInvisibility, _parryWindow, _dodgeIframes, _spawnProtection },
                new StatDefinition[0],
                new DamageTypeDefinition[0],
                new WeaponDefinition[0],
                new ProjectileDefinition[0],
                health: new HealthDefinition().WithSpawnProtectionStatus(_spawnProtection)
            )
                .WithActions(_unparryableBlow);
        }

        private StatusDefinition Lasting(ushort id, int durationTicks, LastingEffectData effect)
        {
            return _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(effect);
        }

        private GameEntity CreateCombatant(uint networkId, float health, byte teamId, bool isPvPEnabled)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            float3 position = new float3(networkId, 1f, 0f);

            entity.AddNetworkId(networkId);
            entity.isPlayer = true;
            entity.AddPosition(position);
            entity.AddSpawnPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddBodyYaw(0f);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddHealth(health, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(isPvPEnabled);
            entity.AddCombatModeUntilTick(0u);
            entity.AddCombatActionState(_combatActionStateMachine.Idle);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(new DodgeDefinition().StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private void CreateDamageRequest(uint targetNetworkId, uint sourceNetworkId, float amount, uint tick, bool isIndirect = false)
        {
            GameEntity request = _contexts.game.CreateEntity();

            request.AddDamageRequest(
                targetNetworkId,
                sourceNetworkId,
                amount,
                CombatSourceKind.Action,
                1,
                1,
                1,
                tick,
                0u,
                isIndirect
            );
        }

        private void ExecuteAndClean(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
            _systems.Cleanup();
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
