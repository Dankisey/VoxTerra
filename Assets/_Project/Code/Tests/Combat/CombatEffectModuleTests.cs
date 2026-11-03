using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatEffectModuleTests
    {
        private const ulong BASELINE_HASH = 14068719238058163201UL;
        private const uint SOURCE_ID = 1u;
        private const uint FIRST_TARGET_ID = 2u;
        private const uint SECOND_TARGET_ID = 3u;
        private const ushort DAMAGE_TYPE_ID = 12;
        private const ushort STATUS_ID = 13;
        private const ushort PROJECTILE_ID = 14;
        private const ushort ZONE_ID = 15;
        private const ushort DEFINITION_ID = 16;
        private const uint BATCH_ID = 17u;
        private const uint CONTEXT_TICK = 10u;
        private const int CURRENT_TICK = 30;
        private const int SHIELD_TICKS = 10;
        private const float DAMAGE = 7f;
        private const float CONTEXT_POTENCY = 2f;
        private const float STATUS_POTENCY = 3f;
        private const float SECOND_DAMAGE = 11f;
        private const byte FIRST_TEAM = 1;
        private const byte SECOND_TEAM = 2;

        private readonly CombatContentHash _contentHash;
        private readonly CombatCatalogValidator _catalogValidator;
        private readonly HashSet<CombatDefinition> _owned = new();
        private Contexts _contexts;
        private CombatCatalogData _definitions;
        private DamageTypeDefinition _damageType;
        private StatusDefinition _shield;
        private ProjectileDefinition _projectile;
        private ZoneDefinition _zone;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatEffectModules _combatEffectModules;
        private readonly DamageTypeDefinition.DamageTypeDefinitionCreator _damageTypeDefinitionCreator;
        private readonly EffectSetDefinition.EffectSetDefinitionCreator _effectSetDefinitionCreator;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly StatusApplier _statusApplier;
        private readonly StatusDefinition.StatusDefinitionCreator _statusDefinitionCreator;
        private readonly ZoneDefinition.ZoneDefinitionCreator _zoneDefinitionCreator;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly KnockbackDirectionFinder _knockbackDirectionFinder;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatEffectModuleTests()
        {
            _combatReferenceValidator = _testComposition.Get<CombatReferenceValidator>();
            _knockbackDirectionFinder = _testComposition.Get<KnockbackDirectionFinder>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _contentHash = new CombatContentHash(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()), actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(), actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(), combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(), combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>());
            _catalogValidator = new CombatCatalogValidator(new CombatDefinitionsValidator(new LastingEffectsValidator(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>())), combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(), combatEffectsValidatorDependency: _testComposition.Get<CombatEffectsValidator>(), combatTargetLimitValidatorDependency: _testComposition.Get<CombatTargetLimitValidator>()), combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(), combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>(), combatRuntimeCapacityValidatorDependency: _testComposition.Get<CombatRuntimeCapacityValidator>(), combatStatusCycleValidatorDependency: _testComposition.Get<CombatStatusCycleValidator>(), combatWeaponValidatorDependency: _testComposition.Get<CombatWeaponValidator>());
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
            _combatEffectModules = _testComposition.Get<CombatEffectModules>();
            _damageTypeDefinitionCreator = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>();
            _effectSetDefinitionCreator = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _statusDefinitionCreator = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>();
            _zoneDefinitionCreator = _testComposition.Get<ZoneDefinition.ZoneDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick(CURRENT_TICK);
            _damageType = Own(_damageTypeDefinitionCreator.Create(DAMAGE_TYPE_ID));
            _shield = Own(_statusDefinitionCreator.Create(STATUS_ID, SHIELD_TICKS, 1)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(false)));
            _projectile = Own(_projectileDefinitionCreator.Create(PROJECTILE_ID, 10f, 0f, 0.1f));
            _zone = Own(_zoneDefinitionCreator.Create(ZONE_ID, 2f, 1f, 30, 10));
            _definitions = new CombatCatalogData(
                Array.Empty<AbilityDefinition>(), new[] { _shield }, Array.Empty<StatDefinition>(),
                new[] { _damageType }, Array.Empty<WeaponDefinition>(), new[] { _projectile }, new[] { _zone }
            );
            CreateCombatant(SOURCE_ID, FIRST_TEAM);
            CreateCombatant(FIRST_TARGET_ID, SECOND_TEAM);
            CreateCombatant(SECOND_TARGET_ID, SECOND_TEAM);
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.Reset();

            foreach (CombatDefinition definition in _owned)
                Object.DestroyImmediate(definition);

            _owned.Clear();
        }

        [Test]
        public void EveryConcreteEffectInShared_HasOneModuleAndAUniqueNonzeroTag()
        {
            Type effectBase = typeof(CombatEffectData);
            HashSet<byte> tags = new();

            foreach (Type dataType in effectBase.Assembly.GetTypes())
            {
                bool isEffect = dataType.IsAbstract == false && effectBase.IsAssignableFrom(dataType);

                if (isEffect == false)
                    continue;

                Assert.That(_combatEffectModules.TryGet(dataType, out CombatEffectModule module), Is.True, dataType.FullName);
                Assert.That(module.DataType, Is.EqualTo(dataType));
                Assert.That(module.HashTag, Is.Not.Zero, dataType.FullName);
                Assert.That(tags.Add(module.HashTag), Is.True, dataType.FullName);
            }
        }

        [TestCase(typeof(DamageCombatEffectData), 1, CombatEffectRequestKind.Target, true)]
        [TestCase(typeof(HealCombatEffectData), 2, CombatEffectRequestKind.Target, false)]
        [TestCase(typeof(ApplyStatusCombatEffectData), 3, CombatEffectRequestKind.Target, false)]
        [TestCase(typeof(SpawnProjectileCombatEffectData), 5, CombatEffectRequestKind.Batch, false)]
        [TestCase(typeof(KnockbackCombatEffectData), 6, CombatEffectRequestKind.Target, false)]
        [TestCase(typeof(StaggerCombatEffectData), 7, CombatEffectRequestKind.Target, false)]
        [TestCase(typeof(SpawnZoneCombatEffectData), 11, CombatEffectRequestKind.Batch, false)]
        [TestCase(typeof(DispelStatusCombatEffectData), 14, CombatEffectRequestKind.Target, false)]
        [TestCase(typeof(CleanseCombatEffectData), 15, CombatEffectRequestKind.Target, false)]
        [TestCase(typeof(ChargedShotCombatEffectData), 16, CombatEffectRequestKind.ChargedShot, false)]
        [TestCase(typeof(PercentHealCombatEffectData), 17, CombatEffectRequestKind.Target, false)]
        public void RegisteredEffect_KeepsItsHashTagAndExecutionRoute(Type dataType, int tag, CombatEffectRequestKind requestKind, bool usesDamageFilters)
        {
            Assert.That(_combatEffectModules.TryGet(dataType, out CombatEffectModule module), Is.True);
            Assert.That(module.HashTag, Is.EqualTo(tag));
            Assert.That(module.RequestKind, Is.EqualTo(requestKind));
            Assert.That(module.UsesDamageFilters, Is.EqualTo(usesDamageFilters));
        }

        [Test]
        public void DuplicateTypeOrHashTag_IsRejectedWhenBuildingTheRegistry()
        {
            Assert.Throws<ArgumentException>(() => new CombatEffectModules(modules: new CombatEffectModule[] { new HealEffectModule(), new HealEffectModule() }));
            Assert.Throws<ArgumentException>(() => new CombatEffectModules(modules: new CombatEffectModule[] { new TestModule(typeof(UnknownEffect), 1), new TestModule(typeof(OtherUnknownEffect), 1) }));
            Assert.Throws<ArgumentException>(() => new CombatEffectModules(modules: new CombatEffectModule[] { new TestModule(typeof(UnknownEffect), 0) }));
        }

        [Test]
        public void BaselineContent_KeepsTheRecordedHash()
        {
            CombatCatalogData baseline = _combatCatalogDefaults.CreateBaseline();
            OwnDefinitions(baseline.Abilities);
            OwnDefinitions(baseline.Actions);
            OwnDefinitions(baseline.Statuses);
            OwnDefinitions(baseline.Stats);
            OwnDefinitions(baseline.DamageTypes);
            OwnDefinitions(baseline.Weapons);
            OwnDefinitions(baseline.Projectiles);
            OwnDefinitions(baseline.Zones);
            OwnDefinitions(baseline.EffectSets);

            Assert.That(_contentHash.Compute(baseline, _combatAimParamsCreator.Create()), Is.EqualTo(BASELINE_HASH));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Emitter_PreservesEffectThenTargetOrderAndEveryDamageField(bool isHistorical)
        {
            CombatEffectData[] effects =
            {
                new DamageCombatEffectData(DAMAGE, _damageType, true),
                new ApplyStatusCombatEffectData(_shield, STATUS_POTENCY),
                new DamageCombatEffectData(SECOND_DAMAGE, _damageType)
            };
            Emit(effects, Targets(FIRST_TARGET_ID, SECOND_TARGET_ID), Context(isHistorical));
            List<GameEntity> requests = OrderedRequests();

            Assert.That(requests.Count, Is.EqualTo(6));
            AssertDamage(requests[0], FIRST_TARGET_ID, 0, DAMAGE, true, isHistorical);
            AssertDamage(requests[1], SECOND_TARGET_ID, 0, DAMAGE, true, isHistorical);
            AssertStatus(requests[2], FIRST_TARGET_ID);
            AssertStatus(requests[3], SECOND_TARGET_ID);
            AssertDamage(requests[4], FIRST_TARGET_ID, 2, SECOND_DAMAGE, false, isHistorical);
            AssertDamage(requests[5], SECOND_TARGET_ID, 2, SECOND_DAMAGE, false, isHistorical);
        }

        [TestCase(0)]
        [TestCase(2)]
        public void BatchEffects_EmitOncePerEffectEvenWithoutTargets(int targetCount)
        {
            AbilityTargetBuffer targets = targetCount == 0 ? default : Targets(FIRST_TARGET_ID, SECOND_TARGET_ID);
            Emit(new CombatEffectData[] { new SpawnProjectileCombatEffectData(_projectile), new SpawnZoneCombatEffectData(_zone) }, targets, Context());
            GameEntity[] projectiles = _contexts.game.GetGroup(GameMatcher.ProjectileSpawnRequest).GetEntities();
            GameEntity[] zones = _contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).GetEntities();

            Assert.That(projectiles.Length, Is.EqualTo(1));
            Assert.That(zones.Length, Is.EqualTo(1));
            Assert.That(projectiles[0].projectileSpawnRequest.DefinitionId, Is.EqualTo(PROJECTILE_ID));
            Assert.That(projectiles[0].projectileSpawnRequest.SourceNetworkId, Is.EqualTo(SOURCE_ID));
            Assert.That(projectiles[0].projectileSpawnRequest.Origin, Is.EqualTo(Context().Origin));
            Assert.That(projectiles[0].projectileSpawnRequest.Direction, Is.EqualTo(Context().Direction));
            Assert.That(projectiles[0].projectileSpawnRequest.DamageMultiplier, Is.EqualTo(CONTEXT_POTENCY));
            Assert.That(projectiles[0].projectileSpawnRequest.Tick, Is.EqualTo(CONTEXT_TICK));
            Assert.That(zones[0].zoneSpawnRequest.DefinitionId, Is.EqualTo(ZONE_ID));
            Assert.That(zones[0].zoneSpawnRequest.OwnerNetworkId, Is.EqualTo(SOURCE_ID));
            Assert.That(zones[0].zoneSpawnRequest.Position, Is.EqualTo(Context().Origin));
            Assert.That(zones[0].zoneSpawnRequest.Potency, Is.EqualTo(CONTEXT_POTENCY));
            Assert.That(zones[0].zoneSpawnRequest.Tick, Is.EqualTo(CONTEXT_TICK));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NonDamageShieldGate_UsesTheCurrentTickWhileDamageRemainsForItsFilters(bool isShieldedNow)
        {
            GameEntity target = _contexts.game.GetEntityWithNetworkId(FIRST_TARGET_ID);
            uint appliedTick = isShieldedNow ? (uint)CURRENT_TICK : CONTEXT_TICK;
            _statusApplier.Apply(target, _shield, FIRST_TARGET_ID, 1f, appliedTick);
            Emit(new CombatEffectData[] { new StaggerCombatEffectData(12), new DamageCombatEffectData(DAMAGE, _damageType) }, Targets(FIRST_TARGET_ID), Context());

            Assert.That(_contexts.game.GetGroup(GameMatcher.StaggerRequest).count, Is.EqualTo(isShieldedNow ? 0 : 1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void PlayerWithoutMutualPvP_DamageIsStillQueuedButOtherEffectsAreFiltered()
        {
            _contexts.game.GetEntityWithNetworkId(SOURCE_ID).isPlayer = true;
            _contexts.game.GetEntityWithNetworkId(FIRST_TARGET_ID).isPlayer = true;
            Emit(new CombatEffectData[] { new StaggerCombatEffectData(12), new DamageCombatEffectData(DAMAGE, _damageType) }, Targets(FIRST_TARGET_ID), Context());

            Assert.That(_contexts.game.GetGroup(GameMatcher.StaggerRequest).count, Is.Zero);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void UnknownEffect_IsRejectedByCatalogAndLoggedByEmitter()
        {
            Assert.That(_combatEffectModules.TryGet(typeof(UnknownEffect), out _), Is.False);
            EffectSetDefinition effectSet = Own(_effectSetDefinitionCreator.Create(DEFINITION_ID, new UnknownEffect()));
            _definitions.WithEffectSets(effectSet);
            List<string> errors = new();

            Assert.That(_catalogValidator.TryValidate(_definitions, _combatAimParamsCreator.Create(), errors), Is.False);
            Assert.That(string.Join("\n", errors), Does.Contain("unknown type"));
            LogAssert.Expect(LogType.Error, new Regex("unknown type"));
            Emit(new CombatEffectData[] { new UnknownEffect() }, Targets(FIRST_TARGET_ID), Context());
            Assert.That(OrderedRequests(), Is.Empty);
        }

        private T Own<T>(T definition) where T : CombatDefinition
        {
            _owned.Add(definition);

            return definition;
        }

        private void OwnDefinitions(IEnumerable<CombatDefinition> definitions)
        {
            foreach (CombatDefinition definition in definitions)
                _owned.Add(definition);
        }

        private GameEntity CreateCombatant(uint networkId, byte team)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddTeamId(team);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private CombatEffectContext Context(bool isHistorical = false)
        {
            return new CombatEffectContext(
                SOURCE_ID, CombatSourceKind.Ability, DEFINITION_ID, BATCH_ID, CONTEXT_TICK,
                CONTEXT_POTENCY, new float3(4f, 5f, 6f), new float3(0f, 0f, 1f), isHistorical
            );
        }

        private AbilityTargetBuffer Targets(params uint[] ids)
        {
            AbilityTargetBuffer targets = default;

            foreach (uint id in ids)
                targets.TryAdd(id);

            return targets;
        }

        private void Emit(IReadOnlyList<CombatEffectData> effects, AbilityTargetBuffer targets, CombatEffectContext context)
        {
            _combatEffectEmitter.Emit(_contexts.game, _definitions, effects, context, targets);
        }

        private List<GameEntity> OrderedRequests()
        {
            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.AnyOf(
                GameMatcher.DamageRequest, GameMatcher.StatusApplyRequest, GameMatcher.StaggerRequest,
                GameMatcher.ProjectileSpawnRequest, GameMatcher.ZoneSpawnRequest
            )).GetEntities();
            List<GameEntity> ordered = new(requests);
            ordered.Sort((left, right) => left.creationIndex.CompareTo(right.creationIndex));

            return ordered;
        }

        private void AssertDamage(GameEntity request, uint targetId, ushort effectId, float amount, bool isIndirect, bool isHistorical)
        {
            Assert.That(request.hasDamageRequest, Is.True);
            Assert.That(request.damageRequest.TargetNetworkId, Is.EqualTo(targetId));
            Assert.That(request.damageRequest.SourceNetworkId, Is.EqualTo(SOURCE_ID));
            Assert.That(request.damageRequest.Amount, Is.EqualTo(amount * CONTEXT_POTENCY));
            Assert.That(request.damageRequest.SourceKind, Is.EqualTo(CombatSourceKind.Ability));
            Assert.That(request.damageRequest.DefinitionId, Is.EqualTo(DEFINITION_ID));
            Assert.That(request.damageRequest.EffectId, Is.EqualTo(effectId));
            Assert.That(request.damageRequest.DamageTypeId, Is.EqualTo(DAMAGE_TYPE_ID));
            Assert.That(request.damageRequest.OriginalTick, Is.EqualTo(CONTEXT_TICK));
            Assert.That(request.damageRequest.EffectBatchId, Is.EqualTo(BATCH_ID));
            Assert.That(request.damageRequest.IsIndirect, Is.EqualTo(isIndirect));
            Assert.That(request.isDamageHistoricalStateValidated, Is.EqualTo(isHistorical));
        }

        private void AssertStatus(GameEntity request, uint targetId)
        {
            Assert.That(request.hasStatusApplyRequest, Is.True);
            Assert.That(request.statusApplyRequest.TargetNetworkId, Is.EqualTo(targetId));
            Assert.That(request.statusApplyRequest.SourceNetworkId, Is.EqualTo(SOURCE_ID));
            Assert.That(request.statusApplyRequest.StatusId, Is.EqualTo(STATUS_ID));
            Assert.That(request.statusApplyRequest.Potency, Is.EqualTo(STATUS_POTENCY));
            Assert.That(request.statusApplyRequest.OriginalTick, Is.EqualTo(CONTEXT_TICK));
        }

        private sealed class UnknownEffect : CombatEffectData { }
        private sealed class OtherUnknownEffect : CombatEffectData { }

        private sealed class TestModule : CombatEffectModule
        {
            private readonly Type _dataType;
            private readonly byte _hashTag;

            public TestModule(Type dataType, byte hashTag)
            {
                _dataType = dataType;
                _hashTag = hashTag;
            }

            public override Type DataType => _dataType;
            public override byte HashTag => _hashTag;

            public override void Validate(CombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction) { }
            public override void WriteFields(CombatContentHashWriter writer, CombatEffectData effect) { }
            public override void EmitRequest(GameContext game, CombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId) { }
        }
    }
}