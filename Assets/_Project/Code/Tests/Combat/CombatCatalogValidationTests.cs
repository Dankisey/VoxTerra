using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatCatalogValidationTests
    {
        private const ushort ALIAS_ACTION_ID = 501;
        private const ushort ALIAS_WEAPON_ID = 1;
        private const int ALIAS_ACTIVE_TICKS = 3;
        private const int AT_ACTIVE_START = 0;
        private const int NO_CONTINUE_WINDOW = 0;
        private const float ALIAS_HEAL = 1f;

        private readonly CombatContentHash _contentHash;
        private readonly CombatCatalogValidator _catalogValidator;
        private readonly List<string> _errors = new List<string>();
        private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
        private readonly BowWeaponDefinition.BowWeaponDefinitionCreator _bowWeaponDefinitionCreator;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly EffectSetDefinition.EffectSetDefinitionCreator _effectSetDefinitionCreator;
        private readonly MeleeWeaponDefinition.MeleeWeaponDefinitionCreator _meleeWeaponDefinitionCreator;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly StatDefinition.StatDefinitionCreator _statDefinitionCreator;
        private readonly StatusDefinition.StatusDefinitionCreator _statusDefinitionCreator;
        private readonly ZoneDefinition.ZoneDefinitionCreator _zoneDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatCatalogValidationTests()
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
            _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
            _bowWeaponDefinitionCreator = _testComposition.Get<BowWeaponDefinition.BowWeaponDefinitionCreator>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _effectSetDefinitionCreator = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>();
            _meleeWeaponDefinitionCreator = _testComposition.Get<MeleeWeaponDefinition.MeleeWeaponDefinitionCreator>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _statDefinitionCreator = _testComposition.Get<StatDefinition.StatDefinitionCreator>();
            _statusDefinitionCreator = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>();
            _zoneDefinitionCreator = _testComposition.Get<ZoneDefinition.ZoneDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _errors.Clear();
        }

        [Test]
        public void Validate_CompleteCatalog_Passes()
        {
            Assert.That(_catalogValidator.TryValidate(ValidCatalog(), _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_Baseline_Passes()
        {
            Assert.That(
                _catalogValidator.TryValidate(_combatCatalogDefaults.CreateBaseline(), _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Validate_WeaponActionWithTheRightIdButDifferentPhasesOutsideCatalog_Fails(bool isBow)
        {
            ActionInstructionData heal = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_ACTIVE_START),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(ALIAS_HEAL)
            );
            CombatActionDefinition listed = _combatActionDefinitionCreator.Create(ALIAS_ACTION_ID, heal);
            CombatActionDefinition alias = Object.Instantiate(listed).WithActiveTicks(ALIAS_ACTIVE_TICKS);
            WeaponDefinition correctWeapon = isBow
                ? (WeaponDefinition)_bowWeaponDefinitionCreator.Create(ALIAS_WEAPON_ID, listed)
                : _meleeWeaponDefinitionCreator.Create(ALIAS_WEAPON_ID, new ComboStrike(listed, NO_CONTINUE_WINDOW));
            WeaponDefinition aliasedWeapon = isBow
                ? (WeaponDefinition)_bowWeaponDefinitionCreator.Create(ALIAS_WEAPON_ID, alias)
                : _meleeWeaponDefinitionCreator.Create(ALIAS_WEAPON_ID, new ComboStrike(alias, NO_CONTINUE_WINDOW));

            try
            {
                CombatCatalogData correct = new CombatCatalogData(null, null, null, null, new[] { correctWeapon }, null)
                    .WithActions(listed);
                Assert.That(_catalogValidator.TryValidate(correct, _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());

                CombatCatalogData broken = new CombatCatalogData(null, null, null, null, new[] { aliasedWeapon }, null)
                    .WithActions(listed);

                Assert.That(alias.Id, Is.EqualTo(listed.Id));
                Assert.That(alias.ActiveTicks, Is.Not.EqualTo(listed.ActiveTicks));
                Assert.That(_catalogValidator.TryValidate(broken, _combatAimParamsCreator.Create(), _errors), Is.False);
                Assert.That(JoinErrors(), Does.Contain("a different instance outside the catalog"));
            }
            finally
            {
                Object.DestroyImmediate(correctWeapon);
                Object.DestroyImmediate(aliasedWeapon);
                Object.DestroyImmediate(alias);
                Object.DestroyImmediate(listed);
            }
        }

        [Test]
        public void Validate_DuplicateAbilityId_Fails()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData data = fixture.Build(
                new[]
                {
                    fixture.Ability(1, 10f),
                    fixture.Ability(1, 20f)
                },
                new StatusDefinition[0]
            );

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("ID is already used"));
        }

        [Test]
        public void Validate_LostManagedReference_Fails()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition broken = _abilityDefinitionCreator.Create(1, (CombatTargetingData)null, new CombatEffectData[] { null });
            CombatCatalogData data = fixture.Build(new[] { broken }, new StatusDefinition[0]);

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("targeting is missing"));
            Assert.That(JoinErrors(), Does.Contain("effect 0 is missing"));
        }

        [Test]
        public void Validate_ReferenceOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            StatDefinition orphan = _statDefinitionCreator.Create(999, CombatStatKind.None, 1f);
            StatusDefinition buff = _statusDefinitionCreator.Create(1, 30, 1)
                .WithLastingEffects(new ModifyStatLastingEffectData(orphan, 1f, 1f));
            AbilityDefinition ability = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(buff)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new[] { buff });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("reference to stat 999 is not listed in the catalog"));
        }

        [Test]
        public void Validate_SpawnedZoneOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            ZoneDefinition orphan = _zoneDefinitionCreator.Create(7, 2f, 1f, 30, 10);
            AbilityDefinition ability = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new SpawnZoneCombatEffectData(orphan)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("reference to zone 7 is not listed in the catalog"));
        }

        [Test]
        public void Validate_AbilityWithMoreProjectilesThanPredictionKeysHold_Fails()
        {
            Fixture fixture = new Fixture();
            ProjectileDefinition knife = fixture.Knife();
            AbilityDefinition volley = AbilityWithProjectiles(knife, ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION + 1);
            CombatCatalogData data = fixture.Build(new[] { volley }, new StatusDefinition[0], extraProjectiles: new[] { knife });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("projectile count exceeds prediction key capacity"));
        }

        [Test]
        public void Validate_AbilityWithAsManyProjectilesAsPredictionKeysHold_Passes()
        {
            Fixture fixture = new Fixture();
            ProjectileDefinition knife = fixture.Knife();
            AbilityDefinition volley = AbilityWithProjectiles(knife, ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION);
            CombatCatalogData data = fixture.Build(new[] { volley }, new StatusDefinition[0], extraProjectiles: new[] { knife });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_SpawnedZoneListedInCatalog_Passes()
        {
            Fixture fixture = new Fixture();
            ZoneDefinition zone = _zoneDefinitionCreator.Create(7, 2f, 1f, 30, 10);
            AbilityDefinition ability = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new SpawnZoneCombatEffectData(zone)
            );

            CombatCatalogData data = fixture.Build(
                new[] { ability },
                new StatusDefinition[0],
                zones: new[] { zone });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_TargetingVolumeOfZeroRadius_FailsWithoutDamageEffects()
        {
            Fixture fixture = new Fixture();
            CombatHitShapeDefinition flatVolume = new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                0f,
                1f,
                45f,
                0,
                1f
            );

            AbilityDefinition ability = _abilityDefinitionCreator.Create(
                1,
                new TargetsInVolumeCombatTargetingData(flatVolume),
                new KnockbackCombatEffectData(5f)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("invalid hit shape dimensions or multiplier"));
        }

        [Test]
        public void Validate_ProjectileWithoutLifetime_NamesLifetimeInError()
        {
            Fixture fixture = new Fixture();
            ProjectileDefinition endless = _projectileDefinitionCreator.Create(
                2,
                10f,
                -1f,
                0.1f,
                new DamageCombatEffectData(10f, fixture.Physical)
            )
                .WithLifetimeTicks(0)
                .WithMaxSubstep(0.5f);

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                extraProjectiles: new[] { endless });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("lifetime"));
        }

        [Test]
        public void Validate_MissingReference_Fails()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition ability = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new DamageCombatEffectData(10f, null)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("missing reference to damage type"));
        }

        [Test]
        public void Validate_InvalidActionPhases_Fails()
        {
            Fixture fixture = new Fixture();

            CombatActionDefinition strike = _combatActionDefinitionCreator.Create(101)
                .WithWindupTicks(4)
                .WithActiveTicks(0)
                .WithRecoveryTicks(6)
                .WithFinishTicks(7);
            MeleeWeaponDefinition weapon = _meleeWeaponDefinitionCreator.Create(1, new ComboStrike(strike, 7));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                new WeaponDefinition[] { weapon });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("invalid strike phases"));
        }

        [Test]
        public void Validate_ContinuationWindowOutsideFinish_Fails()
        {
            Fixture fixture = new Fixture();

            CombatActionDefinition strike = _combatActionDefinitionCreator.Create(101)
                .WithWindupTicks(4)
                .WithActiveTicks(1)
                .WithRecoveryTicks(6)
                .WithFinishTicks(7);
            MeleeWeaponDefinition weapon = _meleeWeaponDefinitionCreator.Create(1, new ComboStrike(strike, 9));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                new WeaponDefinition[] { weapon });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("continuation window is outside strike commitment"));
        }

        [Test]
        public void Validate_StatusCycle_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition first = _statusDefinitionCreator.Create(1, 30, 1);
            StatusDefinition second = _statusDefinitionCreator.Create(2, 30, 1, new ApplyStatusCombatEffectData(first));
            StatusDefinition looping = _statusDefinitionCreator.Create(1, 30, 1, new ApplyStatusCombatEffectData(second));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { looping, second });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("cyclic reference"));
        }

        [Test]
        public void Validate_ParryWindowInAStatus_Passes()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition reply = _effectSetDefinitionCreator.Create(1, new StaggerCombatEffectData(30));
            StatusDefinition guarding = ParryStatus(1, reply);

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { guarding })
                .WithEffectSets(reply);

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_ParryReplyOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition forgotten = _effectSetDefinitionCreator.Create(1, new StaggerCombatEffectData(30));
            StatusDefinition guarding = ParryStatus(1, forgotten);
            AbilityDefinition parry = _abilityDefinitionCreator.Create(1, new SelfCombatTargetingData(), new ApplyStatusCombatEffectData(guarding));
            CombatCatalogData data = fixture.Build(new[] { parry }, new[] { guarding });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("parry reply 1 is not listed in the catalog"));
        }

        [Test]
        public void Validate_EffectSetIsCheckedLikeAnyEffectList()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition broken = _effectSetDefinitionCreator.Create(1, new StaggerCombatEffectData(0));
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0])
                .WithEffectSets(broken);

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("Effect set 1: stagger duration 0 must be positive"));
        }

        [Test]
        public void Validate_ParryWithoutReply_Passes()
        {
            Fixture fixture = new Fixture();
            StatusDefinition guarding = ParryStatus(1, null);
            AbilityDefinition parry = _abilityDefinitionCreator.Create(1, new SelfCombatTargetingData(), new ApplyStatusCombatEffectData(guarding));
            CombatCatalogData data = fixture.Build(new[] { parry }, new[] { guarding });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_TwoParryWindowsInOneStatus_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition guarding = _statusDefinitionCreator.Create(1, 30, 1)
                .WithLastingEffects(new ParryWindowLastingEffectData(null), new ParryWindowLastingEffectData(null));
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { guarding });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("more than one parry window"));
        }

        [Test]
        public void Validate_StatusWithoutAnyEffects_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition empty = _statusDefinitionCreator.Create(1, 30, 1);
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { empty });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("no periodic or lasting effects"));
        }

        [Test]
        public void Validate_StatusWithOnlyLastingEffects_Passes()
        {
            Fixture fixture = new Fixture();
            StatusDefinition hiding = _statusDefinitionCreator.Create(1, 30, 1)
                .WithLastingEffects(new InvisibilityLastingEffectData());
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { hiding });

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_DodgeFramesStatusOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition frames = InvulnerabilityStatus(1, 7);
            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                dodge: new DodgeDefinition().WithIframeStatus(frames)
            );

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("invulnerability frame status 1 is not listed in the catalog"));
        }

        [Test]
        public void Validate_DodgeFramesOutlivingTheDodge_Fails()
        {
            Fixture fixture = new Fixture();
            int longerThanDodge = DodgeDefinition.DEFAULT_DURATION_TICKS;
            StatusDefinition frames = InvulnerabilityStatus(1, longerThanDodge);
            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { frames },
                dodge: new DodgeDefinition().WithIframeStatus(frames)
            );

            Assert.That(_catalogValidator.TryValidate(data, _combatAimParamsCreator.Create(), _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("invulnerability frames cannot outlast the dodge"));
        }

        [Test]
        public void Hash_LastingEffectContentChangesHash()
        {
            Fixture fixture = new Fixture();
            StatusDefinition shielding = _statusDefinitionCreator.Create(1, 30, 1)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(true));
            StatusDefinition hiding = _statusDefinitionCreator.Create(1, 30, 1)
                .WithLastingEffects(new InvisibilityLastingEffectData());
            CombatCatalogData withShield = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { shielding });
            CombatCatalogData withHiding = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { hiding });

            Assert.That(
                _contentHash.Compute(withShield, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(withHiding, _combatAimParamsCreator.Create()))
            );
        }

        [Test]
        public void Hash_EffectSetContentChangesHash()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition stagger = _effectSetDefinitionCreator.Create(1, new StaggerCombatEffectData(30));
            EffectSetDefinition push = _effectSetDefinitionCreator.Create(1, new KnockbackCombatEffectData(8f));
            CombatCatalogData withStagger = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0])
                .WithEffectSets(stagger);
            CombatCatalogData withPush = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0])
                .WithEffectSets(push);

            Assert.That(
                _contentHash.Compute(withStagger, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(withPush, _combatAimParamsCreator.Create()))
            );
        }

        [Test]
        public void Hash_ZoneEffectMovedFromStayToEnterChangesHash()
        {
            Fixture fixture = new Fixture();
            ZoneDefinition onStay = _zoneDefinitionCreator.Create(7, 2f, 1f, 30, 10)
                .WithStayEffects(new DamageCombatEffectData(5f, fixture.Physical));
            ZoneDefinition onEnter = _zoneDefinitionCreator.Create(7, 2f, 1f, 30, 10)
                .WithEnterEffects(new DamageCombatEffectData(5f, fixture.Physical));
            CombatCatalogData withStay = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0], zones: new[] { onStay });
            CombatCatalogData withEnter = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0], zones: new[] { onEnter });

            Assert.That(
                _contentHash.Compute(withStay, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(withEnter, _combatAimParamsCreator.Create()))
            );
        }

        [Test]
        public void Hash_ListOrderDoesNotChangeHash()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData first = fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );

            CombatCatalogData second = fixture.Build(
                new[] { fixture.Ability(2, 5f), fixture.Ability(1, 10f) },
                new StatusDefinition[0]
            );

            Assert.That(
                _contentHash.Compute(second, _combatAimParamsCreator.Create()),
                Is.EqualTo(_contentHash.Compute(first, _combatAimParamsCreator.Create()))
            );
        }

        [Test]
        public void Hash_SimulationValueChangesHash()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData first = fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );

            CombatCatalogData changed = fixture.Build(
                new[] { fixture.Ability(1, 11f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );

            Assert.That(
                _contentHash.Compute(changed, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(first, _combatAimParamsCreator.Create()))
            );
        }

        [Test]
        public void Hash_CleanseDiffersFromLostEffect()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition cleanse = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new CleanseCombatEffectData()
            );

            AbilityDefinition lost = _abilityDefinitionCreator.Create(
                1,
                new SelfCombatTargetingData(),
                new CombatEffectData[] { null });

            CombatCatalogData withCleanse = fixture.Build(new[] { cleanse }, new StatusDefinition[0]);
            CombatCatalogData withLostEffect = fixture.Build(new[] { lost }, new StatusDefinition[0]);

            Assert.That(
                _contentHash.Compute(withCleanse, _combatAimParamsCreator.Create()),
                Is.Not.EqualTo(_contentHash.Compute(withLostEffect, _combatAimParamsCreator.Create()))
            );
        }

        private CombatCatalogData ValidCatalog()
        {
            Fixture fixture = new Fixture();

            return fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );
        }

        private string JoinErrors()
        {
            return string.Join("\n", _errors);
        }

        private StatusDefinition ParryStatus(ushort id, EffectSetDefinition reply)
        {
            return _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(id, 30, 1)
                .WithLastingEffects(new ParryWindowLastingEffectData(reply));
        }

        private StatusDefinition InvulnerabilityStatus(ushort id, int durationTicks)
        {
            return _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(id, durationTicks, 1)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(false));
        }

        private AbilityDefinition AbilityWithProjectiles(ProjectileDefinition projectile, int count)
        {
            CombatEffectData[] effects = new CombatEffectData[count];

            for (int effect = 0; effect < count; effect++)
                effects[effect] = new SpawnProjectileCombatEffectData(projectile);

            return _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(1, new SelfCombatTargetingData(), effects);
        }

        private sealed class Fixture
        {
            private const int STRIKE_CONTINUE_WINDOW_TICKS = 4;

            public readonly DamageTypeDefinition Physical;
            public readonly StatDefinition FirstStat;
            public readonly StatDefinition SecondStat;
            private readonly AbilityDefinition.AbilityDefinitionCreator _abilityDefinitionCreator;
            private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
            private readonly DamageTypeDefinition.DamageTypeDefinitionCreator _damageTypeDefinitionCreator;
            private readonly MeleeWeaponDefinition.MeleeWeaponDefinitionCreator _meleeWeaponDefinitionCreator;
            private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
            private readonly StatDefinition.StatDefinitionCreator _statDefinitionCreator;
            private readonly AuthoringComposition _testComposition = new AuthoringComposition();
            public Fixture()
            {
                Physical = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>().Create(1);
                FirstStat = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(1, CombatStatKind.None, 100f);
                SecondStat = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(2, CombatStatKind.None, 10f);
                _abilityDefinitionCreator = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>();
                _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
                _damageTypeDefinitionCreator = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>();
                _meleeWeaponDefinitionCreator = _testComposition.Get<MeleeWeaponDefinition.MeleeWeaponDefinitionCreator>();
                _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
                _statDefinitionCreator = _testComposition.Get<StatDefinition.StatDefinitionCreator>();
            }

            public ProjectileDefinition Knife()
            {
                return _projectileDefinitionCreator.Create(2, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, Physical));
            }

            public AbilityDefinition Ability(ushort id, float damage)
            {
                return _abilityDefinitionCreator.Create(
                    id,
                    new SelfCombatTargetingData(),
                    new DamageCombatEffectData(damage, Physical)
                );
            }

            public CombatCatalogData Build(
                IReadOnlyList<AbilityDefinition> abilities,
                IReadOnlyList<StatusDefinition> statuses,
                IReadOnlyList<WeaponDefinition> weapons = null,
                IReadOnlyList<ProjectileDefinition> extraProjectiles = null,
                IReadOnlyList<ZoneDefinition> zones = null,
                DodgeDefinition dodge = null
            )
            {
                ProjectileDefinition arrow = _projectileDefinitionCreator.Create(
                    1,
                    10f,
                    -1f,
                    0.1f,
                    new DamageCombatEffectData(10f, Physical)
                );

                List<ProjectileDefinition> projectiles = new List<ProjectileDefinition> { arrow };

                if (extraProjectiles != null)
                    projectiles.AddRange(extraProjectiles);

                IReadOnlyList<WeaponDefinition> catalogWeapons = weapons ?? DefaultWeapons();

                return new CombatCatalogData(
                    abilities,
                    statuses,
                    new[] { FirstStat, SecondStat },
                    new[] { Physical },
                    catalogWeapons,
                    projectiles,
                    zones,
                    dodge
                )
                    .WithActions(StrikesOf(catalogWeapons));
            }

            private CombatActionDefinition[] StrikesOf(IReadOnlyList<WeaponDefinition> weapons)
            {
                List<CombatActionDefinition> strikes = new List<CombatActionDefinition>();

                foreach (WeaponDefinition weapon in weapons)
                {
                    MeleeWeaponDefinition melee = weapon as MeleeWeaponDefinition;

                    if (melee == null)
                        continue;

                    foreach (ComboStrike strike in melee.Strikes)
                        strikes.Add(strike.Action);
                }

                return strikes.ToArray();
            }

            private IReadOnlyList<WeaponDefinition> DefaultWeapons()
            {
                return new WeaponDefinition[]
                {
                    _meleeWeaponDefinitionCreator.Create(1, new ComboStrike(Strike(101, 4, 10f), STRIKE_CONTINUE_WINDOW_TICKS)),
                    _meleeWeaponDefinitionCreator.Create(2, new ComboStrike(Strike(102, 6, 5f), STRIKE_CONTINUE_WINDOW_TICKS))
                };
            }

            private CombatActionDefinition Strike(ushort id, int windupTicks, float damage)
            {
                CombatHitShapeDefinition blade = new CombatHitShapeDefinition(
                    CombatHitShapeType.YawSector,
                    Vector3.zero,
                    2f,
                    1.5f,
                    60f,
                    0,
                    1f
                );

                ActionInstructionData cut = new ActionInstructionData(
                    new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                    new StrikeVolumeCombatTargetingData(blade),
                    new DamageCombatEffectData(damage, Physical)
                );

                return _combatActionDefinitionCreator.Create(id, cut)
                    .WithWindupTicks(windupTicks)
                    .WithActiveTicks(2)
                    .WithRecoveryTicks(6)
                    .WithFinishTicks(4);
            }
        }
    }
}
