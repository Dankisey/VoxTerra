using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatTargetingModuleTests
    {
        private const ulong BASELINE_HASH = 14068719238058163201UL;
        private const float AIM_REACH = 12f;
        private const float CHANGED_REACH = 13f;
        private const float RADIUS = 3f;
        private const float CHANGED_RADIUS = 4f;
        private const float HEIGHT = 2f;
        private const float HALF_ANGLE = 45f;
        private const float DAMAGE_MULTIPLIER = 1f;
        private const float HEAL = 1f;
        private const int TARGET_LIMIT = 2;
        private const int CHANGED_TARGET_LIMIT = 3;
        private const int AT_ACTIVE_START = 0;
        private const int LEAD_TICKS = 12;
        private const float LEAD_SHARE = 0.5f;
        private const float HEAD_CHANCE = 0.25f;
        private const float AIM_OFFSET = 0.3f;
        private const byte ZONE_INDEX = 1;

        private readonly CombatContentHash _contentHash;
        private readonly CombatCatalogValidator _catalogValidator;
        private readonly HashSet<CombatDefinition> _owned = new HashSet<CombatDefinition>();
        private readonly List<string> _errors = new List<string>();
        private CombatCatalogData _catalog;
        private CombatActionDefinition _action;
        private ProjectileDefinition _projectile;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatTargetingModuleTests()
        {
            _combatTargetLimitValidator = _testComposition.Get<CombatTargetLimitValidator>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
            _contentHash = new CombatContentHash(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()), actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(), actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(), combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(), combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>());
            _catalogValidator = new CombatCatalogValidator(new CombatDefinitionsValidator(new LastingEffectsValidator(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>())), combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(), combatEffectsValidatorDependency: _testComposition.Get<CombatEffectsValidator>(), combatTargetLimitValidatorDependency: _testComposition.Get<CombatTargetLimitValidator>()), combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(), combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>(), combatRuntimeCapacityValidatorDependency: _testComposition.Get<CombatRuntimeCapacityValidator>(), combatStatusCycleValidatorDependency: _testComposition.Get<CombatStatusCycleValidator>(), combatWeaponValidatorDependency: _testComposition.Get<CombatWeaponValidator>());
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatTargetingModules = _testComposition.Get<CombatTargetingModules>();
        }

        [SetUp]
        public void SetUp()
        {
            _catalog = _combatCatalogDefaults.CreateBaseline();
            Own(_catalog.Abilities);
            Own(_catalog.Actions);
            Own(_catalog.Statuses);
            Own(_catalog.Stats);
            Own(_catalog.DamageTypes);
            Own(_catalog.Weapons);
            Own(_catalog.Projectiles);
            Own(_catalog.Zones);
            Own(_catalog.EffectSets);
            _action = _catalog.AbilityById(CombatContentIds.Actions.Abilities.SECOND_WIND);
            _projectile = _catalog.ProjectileById(CombatContentIds.Projectiles.ARROW);
            _errors.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CombatDefinition definition in _owned)
                Object.DestroyImmediate(definition);

            _owned.Clear();
        }

        [Test]
        public void EveryConcreteTargetingInShared_HasOneModuleAndAUniqueNonzeroTag()
        {
            Type targetingBase = typeof(CombatTargetingData);
            HashSet<byte> tags = new HashSet<byte>();

            foreach (Type dataType in targetingBase.Assembly.GetTypes())
            {
                bool isTargeting = dataType.IsAbstract == false && targetingBase.IsAssignableFrom(dataType);

                if (isTargeting == false)
                    continue;

                Assert.That(_combatTargetingModules.TryGet(dataType, out CombatTargetingModule module), Is.True, dataType.FullName);
                Assert.That(module.DataType, Is.EqualTo(dataType));
                Assert.That(module.HashTag, Is.Not.Zero, dataType.FullName);
                Assert.That(tags.Add(module.HashTag), Is.True, dataType.FullName);
            }
        }

        [TestCase(typeof(SelfCombatTargetingData), 1, false, false, true)]
        [TestCase(typeof(AimPointCombatTargetingData), 2, false, true, true)]
        [TestCase(typeof(DirectionCombatTargetingData), 3, false, true, true)]
        [TestCase(typeof(PointFromAimCombatTargetingData), 4, false, true, true)]
        [TestCase(typeof(RadialAroundSelfCombatTargetingData), 5, false, false, true)]
        [TestCase(typeof(TargetsInVolumeCombatTargetingData), 6, false, false, true)]
        [TestCase(typeof(AimedTargetCombatTargetingData), 7, false, false, false)]
        [TestCase(typeof(StrikeVolumeCombatTargetingData), 8, true, false, true)]
        [TestCase(typeof(TrackedProjectileCombatTargetingData), 9, false, false, true)]
        [TestCase(typeof(PackMembersCombatTargetingData), 10, false, false, true)]
        public void RegisteredTargeting_KeepsItsTagStrikeRouteAndOwnerAimContract(
            Type dataType, int hashTag, bool isStrike, bool hasAimReach, bool canPredictAim
        )
        {
            CombatHitShapeDefinition shape = Shape();
            CombatTargetingData targeting = CreateTargeting(dataType, shape);
            Assert.That(_combatTargetingModules.TryGet(dataType, out CombatTargetingModule module), Is.True);
            Assert.That(module.HashTag, Is.EqualTo(hashTag));
            Assert.That(module.CanPredictAim, Is.EqualTo(canPredictAim));
            Assert.That(module.TryGetStrikeVolume(targeting, out CombatHitShapeDefinition strikeVolume), Is.EqualTo(isStrike));

            if (isStrike)
                Assert.That(strikeVolume, Is.SameAs(shape));

            Assert.That(module.TryGetAimReach(targeting, out float reach), Is.EqualTo(hasAimReach));

            if (hasAimReach)
                Assert.That(reach, Is.EqualTo(AIM_REACH));
        }

        [Test]
        public void BaselineContent_KeepsTheRecordedHash()
        {
            Assert.That(_contentHash.Compute(_catalog, _combatAimParamsCreator.Create()), Is.EqualTo(BASELINE_HASH));
        }

        [Test]
        public void MissingModulesDuplicateTypesAndInvalidTags_AreRejectedWhenBuildingTheRegistry()
        {
            Assert.Throws<ArgumentException>(() => new CombatTargetingModules(modules: new CombatTargetingModule[] { null }));
            Assert.Throws<ArgumentException>(() => new CombatTargetingModules(modules: new CombatTargetingModule[] { new SelfTargetingModule(), new SelfTargetingModule() }));
            Assert.Throws<ArgumentException>(() => new CombatTargetingModules(modules: new CombatTargetingModule[] { new TestModule(typeof(UnknownTargeting), 1), new TestModule(typeof(OtherUnknownTargeting), 1) }));
            Assert.Throws<ArgumentException>(() => new CombatTargetingModules(modules: new CombatTargetingModule[] { new TestModule(typeof(UnknownTargeting), 0) }));
        }

        [Test]
        public void SelfTargeting_IsDistinctFromMissingAndOtherTargetingInTheContentHash()
        {
            ulong selfHash = HashWith(new SelfCombatTargetingData());

            Assert.That(HashWith(null), Is.Not.EqualTo(selfHash));
            Assert.That(HashWith(new DirectionCombatTargetingData(AIM_REACH)), Is.Not.EqualTo(selfHash));
        }

        [TestCase(typeof(AimPointCombatTargetingData))]
        [TestCase(typeof(DirectionCombatTargetingData))]
        [TestCase(typeof(PointFromAimCombatTargetingData))]
        [TestCase(typeof(RadialAroundSelfCombatTargetingData))]
        [TestCase(typeof(TargetsInVolumeCombatTargetingData))]
        [TestCase(typeof(AimedTargetCombatTargetingData))]
        [TestCase(typeof(StrikeVolumeCombatTargetingData))]
        [TestCase(typeof(TrackedProjectileCombatTargetingData))]
        public void ChangingEachAuthoredTargetingField_ChangesTheWholeCatalogHash(Type dataType)
        {
            CombatTargetingData original = CreateTargeting(dataType, Shape());
            ulong originalHash = HashWith(original);
            IReadOnlyList<CombatTargetingData> mutations = MutationsOf(dataType);
            HashSet<ulong> mutationHashes = new HashSet<ulong>();

            for (int index = 0; index < mutations.Count; index++)
            {
                ulong changedHash = HashWith(mutations[index]);
                string failure = dataType.Name + ", mutation " + index;
                Assert.That(changedHash, Is.Not.EqualTo(originalHash), failure);
                Assert.That(mutationHashes.Add(changedHash), Is.True, failure);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingOrUnregisteredTargeting_IsRejectedBeforeASession(bool isUnknownType)
        {
            CombatTargetingData targeting = isUnknownType ? new UnknownTargeting() : null;
            _action.WithInstructions(Instruction(targeting));

            Assert.That(_combatTargetingModules.TryGet(typeof(UnknownTargeting), out _), Is.False);
            Assert.That(_catalogValidator.TryValidate(_catalog, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(string.Join("\n", _errors), Does.Contain("targeting"));
        }

        [Test]
        public void InvalidRangeAndTargetLimit_AreRejectedByTheirModules()
        {
            CombatTargetingData[] invalid =
            {
                new AimPointCombatTargetingData(0f),
                new DirectionCombatTargetingData(0f),
                new PointFromAimCombatTargetingData(0f),
                new AimedTargetCombatTargetingData(0f),
                new RadialAroundSelfCombatTargetingData(0f),
                new RadialAroundSelfCombatTargetingData(RADIUS, 0),
                new TargetsInVolumeCombatTargetingData(Shape(), CombatRuntimeLimits.TARGET_CAPACITY + 1),
                new StrikeVolumeCombatTargetingData(null),
                new TrackedProjectileCombatTargetingData(_projectile).WithLead(LEAD_SHARE, -1)
            };

            foreach (CombatTargetingData targeting in invalid)
            {
                _errors.Clear();
                Assert.That(_combatTargetingModules.TryGet(targeting.GetType(), out CombatTargetingModule module), Is.True);

                module.Validate(targeting, "Test", _errors);

                Assert.That(_errors, Is.Not.Empty, targeting.GetType().Name);
            }
        }

        private void Own(IEnumerable<CombatDefinition> definitions)
        {
            foreach (CombatDefinition definition in definitions)
                _owned.Add(definition);
        }

        private ulong HashWith(CombatTargetingData targeting)
        {
            _action.WithInstructions(Instruction(targeting));

            return _contentHash.Compute(_catalog, _combatAimParamsCreator.Create());
        }

        private ActionInstructionData Instruction(CombatTargetingData targeting)
        {
            return new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_ACTIVE_START),
                targeting,
                new HealCombatEffectData(HEAL)
            );
        }

        private CombatTargetingData CreateTargeting(Type dataType, CombatHitShapeDefinition shape)
        {
            if (dataType == typeof(SelfCombatTargetingData))
                return new SelfCombatTargetingData();

            if (dataType == typeof(PackMembersCombatTargetingData))
                return new PackMembersCombatTargetingData();

            if (dataType == typeof(AimPointCombatTargetingData))
                return new AimPointCombatTargetingData(AIM_REACH);

            if (dataType == typeof(DirectionCombatTargetingData))
                return new DirectionCombatTargetingData(AIM_REACH);

            if (dataType == typeof(PointFromAimCombatTargetingData))
                return new PointFromAimCombatTargetingData(AIM_REACH);

            if (dataType == typeof(RadialAroundSelfCombatTargetingData))
                return new RadialAroundSelfCombatTargetingData(RADIUS, TARGET_LIMIT);

            if (dataType == typeof(TargetsInVolumeCombatTargetingData))
                return new TargetsInVolumeCombatTargetingData(shape, TARGET_LIMIT);

            if (dataType == typeof(AimedTargetCombatTargetingData))
                return new AimedTargetCombatTargetingData(AIM_REACH);

            if (dataType == typeof(StrikeVolumeCombatTargetingData))
                return new StrikeVolumeCombatTargetingData(shape);

            if (dataType == typeof(TrackedProjectileCombatTargetingData))
                return Tracked(_projectile);

            throw new ArgumentException("Unknown test targeting type.", nameof(dataType));
        }

        private IReadOnlyList<CombatTargetingData> MutationsOf(Type dataType)
        {
            if (dataType == typeof(AimPointCombatTargetingData))
                return new CombatTargetingData[] { new AimPointCombatTargetingData(CHANGED_REACH) };

            if (dataType == typeof(DirectionCombatTargetingData))
                return new CombatTargetingData[] { new DirectionCombatTargetingData(CHANGED_REACH) };

            if (dataType == typeof(PointFromAimCombatTargetingData))
                return new CombatTargetingData[] { new PointFromAimCombatTargetingData(CHANGED_REACH) };

            if (dataType == typeof(AimedTargetCombatTargetingData))
                return new CombatTargetingData[]
                {
                    new AimedTargetCombatTargetingData(CHANGED_REACH),
                    new AimedTargetCombatTargetingData(AIM_REACH, CombatTargetSide.Allies)
                };

            if (dataType == typeof(RadialAroundSelfCombatTargetingData))
                return new CombatTargetingData[]
                {
                    new RadialAroundSelfCombatTargetingData(CHANGED_RADIUS, TARGET_LIMIT),
                    new RadialAroundSelfCombatTargetingData(RADIUS, CHANGED_TARGET_LIMIT),
                    new RadialAroundSelfCombatTargetingData(RADIUS, TARGET_LIMIT, CombatTargetSide.Allies),
                    new RadialAroundSelfCombatTargetingData(RADIUS, TARGET_LIMIT, CombatTargetSide.Enemies, true)
                };

            if (dataType == typeof(TrackedProjectileCombatTargetingData))
                return new CombatTargetingData[]
                {
                    Tracked(_catalog.ProjectileById(CombatContentIds.Projectiles.KNIFE)),
                    Tracked(_projectile).WithLead(LEAD_SHARE + 0.1f, LEAD_TICKS),
                    Tracked(_projectile).WithLead(LEAD_SHARE, LEAD_TICKS + 1),
                    Tracked(_projectile).WithBodyAim(HEAD_CHANCE + 0.1f, AIM_OFFSET),
                    Tracked(_projectile).WithBodyAim(HEAD_CHANCE, AIM_OFFSET + 0.1f)
                };

            List<CombatTargetingData> mutations = new List<CombatTargetingData>();
            bool isStrike = dataType == typeof(StrikeVolumeCombatTargetingData);

            foreach (CombatHitShapeDefinition shape in ChangedShapes())
            {
                CombatTargetingData targeting = isStrike
                    ? new StrikeVolumeCombatTargetingData(shape)
                    : new TargetsInVolumeCombatTargetingData(shape, TARGET_LIMIT);
                mutations.Add(targeting);
            }

            if (isStrike == false)
            {
                mutations.Add(new TargetsInVolumeCombatTargetingData(Shape(), CHANGED_TARGET_LIMIT));
                mutations.Add(new TargetsInVolumeCombatTargetingData(Shape(), TARGET_LIMIT, CombatTargetSide.Allies));
                mutations.Add(new TargetsInVolumeCombatTargetingData(Shape(), TARGET_LIMIT, CombatTargetSide.Enemies, true));
            }

            return mutations;
        }

        private TrackedProjectileCombatTargetingData Tracked(ProjectileDefinition projectile)
        {
            return new TrackedProjectileCombatTargetingData(projectile)
                .WithLead(LEAD_SHARE, LEAD_TICKS)
                .WithBodyAim(HEAD_CHANCE, AIM_OFFSET);
        }

        private CombatHitShapeDefinition Shape(
            CombatHitShapeType type = CombatHitShapeType.YawSector,
            float x = 1f, float y = 2f, float z = 3f,
            float radius = RADIUS, float height = HEIGHT, float halfAngle = HALF_ANGLE,
            byte zone = ZONE_INDEX, float multiplier = DAMAGE_MULTIPLIER
        )
        {
            return new CombatHitShapeDefinition(type, new Vector3(x, y, z), radius, height, halfAngle, zone, multiplier);
        }

        private IReadOnlyList<CombatHitShapeDefinition> ChangedShapes()
        {
            return new[]
            {
                Shape(type: CombatHitShapeType.Sphere),
                Shape(x: 2f),
                Shape(y: 3f),
                Shape(z: 4f),
                Shape(radius: CHANGED_RADIUS),
                Shape(height: HEIGHT + 1f),
                Shape(halfAngle: HALF_ANGLE + 1f),
                Shape(zone: ZONE_INDEX + 1),
                Shape(multiplier: DAMAGE_MULTIPLIER + 1f),
                null
            };
        }

        private sealed class UnknownTargeting : CombatTargetingData { }
        private sealed class OtherUnknownTargeting : CombatTargetingData { }

        private sealed class TestModule : CombatTargetingModule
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

            public override void Validate(CombatTargetingData targeting, string owner, List<string> errors) { }
            public override void ValidateInstruction(CombatTargetingData targeting, ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors) { }
            public override void WriteFields(CombatContentHashWriter writer, CombatTargetingData targeting) { }
            public override void Resolve(CombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets) { }

            public override bool TryGetStrikeVolume(CombatTargetingData targeting, out CombatHitShapeDefinition volume)
            {
                volume = null;

                return false;
            }

            public override bool TryGetTargetVolume(CombatTargetingData targeting, out CombatHitShapeDefinition volume)
            {
                volume = null;

                return false;
            }

            public override bool TryGetAimReach(CombatTargetingData targeting, out float reach)
            {
                reach = 0f;

                return false;
            }
        }
    }
}