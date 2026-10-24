using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class PercentHealingTests
    {
        private const uint TARGET_ID = 1u;
        private const ushort EFFECT_SET_ID = 1;
        private const uint TICK = 100u;
        private const uint BATCH_ID = 1u;
        private const float MAX_HEALTH = 200f;
        private const float INITIAL_HEALTH = 50f;
        private const float HEAL_SHARE = 0.1f;
        private const float FULL_POTENCY = 1f;
        private const float DOUBLE_POTENCY = 2f;
        private const float ABSOLUTE_HEAL = 35f;
        private const float CHANGED_MAX_HEALTH = 400f;
        private const float HEALTH_TOLERANCE = 0.0001f;
        private const int ONE_REQUEST = 1;

        private readonly CombatContentHash _contentHash;
        private readonly CombatCatalogValidator _catalogValidator;
        private readonly List<EffectSetDefinition> _effectSets = new List<EffectSetDefinition>();
        private readonly List<GameEntity> _requests = new List<GameEntity>();
        private readonly List<string> _errors = new List<string>();

        private Contexts _contexts;
        private ApplyHealSystem _apply;
        private CleanupHealRequestsSystem _cleanup;
        private IGroup<GameEntity> _healRequests;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly EffectSetDefinition.EffectSetDefinitionCreator _effectSetDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PercentHealingTests()
        {
            _contentHash = new CombatContentHash(
                new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()),
                actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(),
                actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(),
                combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(),
                combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>()
            );
            _catalogValidator = new CombatCatalogValidator(
                new CombatDefinitionsValidator(
                    new LastingEffectsValidator(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>())),
                    combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(),
                    combatEffectsValidatorDependency: _testComposition.Get<CombatEffectsValidator>(),
                    combatTargetLimitValidatorDependency: _testComposition.Get<CombatTargetLimitValidator>()
                ),
                combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(),
                combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>(),
                combatRuntimeCapacityValidatorDependency: _testComposition.Get<CombatRuntimeCapacityValidator>(),
                combatStatusCycleValidatorDependency: _testComposition.Get<CombatStatusCycleValidator>(),
                combatWeaponValidatorDependency: _testComposition.Get<CombatWeaponValidator>()
            );
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
            _effectSetDefinitionCreator = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)TICK);
            _apply = new ApplyHealSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>());
            _cleanup = new CleanupHealRequestsSystem(_contexts);
            _healRequests = _contexts.game.GetGroup(GameMatcher.HealRequest);
            _errors.Clear();
            _requests.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.DestroyAllEntities();

            foreach (EffectSetDefinition effectSet in _effectSets)
                Object.DestroyImmediate(effectSet);

            _effectSets.Clear();
        }

        [TestCase(FULL_POTENCY, 70f)]
        [TestCase(DOUBLE_POTENCY, 90f)]
        public void EmittedPercentHeal_UsesMaximumHealthAndPotency(float potency, float expectedHealth)
        {
            GameEntity target = CreateTarget();
            Emit(potency, new PercentHealCombatEffectData(HEAL_SHARE));
            _healRequests.GetEntities(_requests);

            Assert.That(_requests.Count, Is.EqualTo(ONE_REQUEST));
            HealRequestComponent request = _requests[0].healRequest;
            Assert.That(request.TargetNetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(request.SourceNetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(request.Kind, Is.EqualTo(HealAmountKind.MaxHealthShare));
            Assert.That(request.Amount, Is.EqualTo(HEAL_SHARE * potency).Within(HEALTH_TOLERANCE));

            ApplyAndCleanup();

            AssertHealth(target, expectedHealth, MAX_HEALTH);
        }

        [Test]
        public void PercentHealAboveMissingHealth_StopsAtMaximum()
        {
            const float ALMOST_FULL_SHARE = 0.9f;
            GameEntity target = CreateTarget();
            Emit(DOUBLE_POTENCY, new PercentHealCombatEffectData(ALMOST_FULL_SHARE));

            ApplyAndCleanup();

            AssertHealth(target, MAX_HEALTH, MAX_HEALTH);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AbsoluteAndPercentHealsInOneBatch_BothApply(bool isPercentFirst)
        {
            const float EXPECTED_HEALTH = 105f;
            GameEntity target = CreateTarget();
            CombatEffectData absolute = new HealCombatEffectData(ABSOLUTE_HEAL);
            CombatEffectData percent = new PercentHealCombatEffectData(HEAL_SHARE);
            CombatEffectData[] effects = isPercentFirst
                ? new[] { percent, absolute }
                : new[] { absolute, percent };
            Emit(FULL_POTENCY, effects);

            ApplyAndCleanup();

            AssertHealth(target, EXPECTED_HEALTH, MAX_HEALTH);
        }

        [Test]
        public void MaximumChangedAfterEmission_IsReadWhenTheHealApplies()
        {
            const float EXPECTED_HEALTH = 90f;
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(HEAL_SHARE));
            Assert.That(_healRequests.count, Is.EqualTo(ONE_REQUEST));
            target.ReplaceHealth(INITIAL_HEALTH, CHANGED_MAX_HEALTH);

            ApplyAndCleanup();

            AssertHealth(target, EXPECTED_HEALTH, CHANGED_MAX_HEALTH);
        }

        [Test]
        public void TargetDiedAfterEmission_IsNotRevived()
        {
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(HEAL_SHARE));
            Assert.That(_healRequests.count, Is.EqualTo(ONE_REQUEST));
            target.isDead = true;

            ApplyAndCleanup();

            Assert.That(target.isDead, Is.True);
            AssertHealth(target, INITIAL_HEALTH, MAX_HEALTH);
        }

        [Test]
        public void TargetLostItsHealthAfterEmission_DoesNotGainAHealthComponent()
        {
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(HEAL_SHARE));
            Assert.That(_healRequests.count, Is.EqualTo(ONE_REQUEST));
            target.RemoveHealth();

            Assert.DoesNotThrow(ApplyAndCleanup);

            Assert.That(target.hasHealth, Is.False);
        }

        [Test]
        public void TargetDisappearedAfterEmission_TheRequestIsStillCleanedUp()
        {
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(HEAL_SHARE));
            Assert.That(_healRequests.count, Is.EqualTo(ONE_REQUEST));
            target.Destroy();

            Assert.DoesNotThrow(ApplyAndCleanup);

            Assert.That(_contexts.game.GetEntityWithNetworkId(TARGET_ID), Is.Null);
        }

        [Test]
        public void TargetHasZeroHealthWithoutDeadFlag_IsNotRevived()
        {
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(HEAL_SHARE));
            target.ReplaceHealth(0f, MAX_HEALTH);

            ApplyAndCleanup();

            AssertHealth(target, 0f, MAX_HEALTH);
        }

        [TestCase(-HEAL_SHARE)]
        [TestCase(0f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidEmittedShare_DoesNotChangeHealthAndIsCleanedUp(float share)
        {
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(share));

            ApplyAndCleanup();

            AssertHealth(target, INITIAL_HEALTH, MAX_HEALTH);
        }

        [Test]
        public void PotencyOverflow_DoesNotTurnAnInvalidHealIntoFullHealth()
        {
            GameEntity target = CreateTarget();
            Emit(float.MaxValue, new PercentHealCombatEffectData(DOUBLE_POTENCY));

            ApplyAndCleanup();

            AssertHealth(target, INITIAL_HEALTH, MAX_HEALTH);
        }

        [Test]
        public void AmountOverflowAtApplication_DoesNotTurnAnInvalidHealIntoFullHealth()
        {
            GameEntity target = CreateTarget();
            Emit(FULL_POTENCY, new PercentHealCombatEffectData(float.MaxValue));

            ApplyAndCleanup();

            AssertHealth(target, INITIAL_HEALTH, MAX_HEALTH);
        }

        [Test]
        public void CatalogWithFinitePositiveShare_PassesValidation()
        {
            CombatCatalogData catalog = Catalog(new PercentHealCombatEffectData(HEAL_SHARE));

            bool isValid = _catalogValidator.TryValidate(catalog, _combatAimParamsCreator.Create(), _errors);

            Assert.That(isValid, Is.True, string.Join("\n", _errors));
        }

        [TestCase(-HEAL_SHARE)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void CatalogWithInvalidShare_FailsValidation(float share)
        {
            CombatCatalogData catalog = Catalog(new PercentHealCombatEffectData(share));

            bool isValid = _catalogValidator.TryValidate(catalog, _combatAimParamsCreator.Create(), _errors);

            Assert.That(isValid, Is.False);
            Assert.That(_errors, Is.Not.Empty);
        }

        [Test]
        public void ContentHash_DistinguishesAbsoluteHealFromPercentHealWithTheSameNumber()
        {
            CombatCatalogData absolute = Catalog(new HealCombatEffectData(HEAL_SHARE));
            CombatCatalogData percent = Catalog(new PercentHealCombatEffectData(HEAL_SHARE));

            Assert.That(
                _contentHash.Compute(percent, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(absolute, _combatAimParamsCreator.Create()))
            );
        }

        [Test]
        public void ContentHash_ChangesWhenTheMaximumHealthShareChanges()
        {
            const float OTHER_SHARE = 0.2f;
            CombatCatalogData first = Catalog(new PercentHealCombatEffectData(HEAL_SHARE));
            CombatCatalogData changed = Catalog(new PercentHealCombatEffectData(OTHER_SHARE));

            Assert.That(
                _contentHash.Compute(changed, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(first, _combatAimParamsCreator.Create()))
            );
        }

        private GameEntity CreateTarget()
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddHealth(INITIAL_HEALTH, MAX_HEALTH);

            return target;
        }

        private void Emit(float potency, params CombatEffectData[] effects)
        {
            CombatEffectContext context = new CombatEffectContext(
                TARGET_ID,
                CombatSourceKind.EffectSet,
                EFFECT_SET_ID,
                BATCH_ID,
                TICK,
                potency,
                float3.zero,
                float3.zero
            );
            _combatEffectEmitter.Emit(_contexts.game, new CombatCatalogData(), effects, context, TARGET_ID);
        }

        private void ApplyAndCleanup()
        {
            _apply.Execute();
            _cleanup.Cleanup();

            Assert.That(_healRequests.count, Is.Zero);
        }

        private CombatCatalogData Catalog(params CombatEffectData[] effects)
        {
            EffectSetDefinition effectSet = _effectSetDefinitionCreator.Create(EFFECT_SET_ID, effects);
            _effectSets.Add(effectSet);

            return new CombatCatalogData().WithEffectSets(effectSet);
        }

        private void AssertHealth(GameEntity target, float current, float maximum)
        {
            Assert.That(target.health.Current, Is.EqualTo(current).Within(HEALTH_TOLERANCE));
            Assert.That(target.health.Max, Is.EqualTo(maximum));
        }
    }
}
