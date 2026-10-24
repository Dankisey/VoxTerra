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
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class TrackedProjectileTargetingContractTests
    {
        private const ushort PROJECTILE_ID = 1;
        private const ushort ACTION_ID = 302;
        private const float PROJECTILE_SPEED = 30f;
        private const float PROJECTILE_GRAVITY = -16f;
        private const float PROJECTILE_RADIUS = 0.03f;
        private const float HEAD_CHANCE = 0.5f;
        private const float OFFSET_SHARE = 0.7f;
        private const float SHARE_CHANGE = 0.05f;
        private const string OWNER = "Tracked projectile contract";

        private readonly CombatContentHash _contentHash;
        private ProjectileDefinition _projectile;
        private CombatActionDefinition _action;
        private TrackedProjectileCombatTargetingData _targeting;
        private CombatCatalogData _catalog;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatTargetingValidator _combatTargetingValidator;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public TrackedProjectileTargetingContractTests()
        {
            _contentHash = new CombatContentHash(
                new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()),
                actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(),
                actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(),
                combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(),
                combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>()
            );
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatTargetingValidator = _testComposition.Get<CombatTargetingValidator>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _projectile = _projectileDefinitionCreator.Create(PROJECTILE_ID, PROJECTILE_SPEED, PROJECTILE_GRAVITY, PROJECTILE_RADIUS);
            _targeting = new TrackedProjectileCombatTargetingData(_projectile);
            ActionInstructionData shot = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0),
                _targeting,
                new SpawnProjectileCombatEffectData(_projectile)
            );
            _action = _combatActionDefinitionCreator.Create(ACTION_ID, shot);
            _catalog = new CombatCatalogData(null, null, null, null, null, new[] { _projectile }).WithActions(_action);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_action);
            Object.DestroyImmediate(_projectile);
        }

        [Test]
        public void DefaultBodyAim_IsTheMiddleOfTheTorsoAndValid()
        {
            Assert.That(_targeting.HeadAimChance, Is.Zero);
            Assert.That(_targeting.AimOffsetShare, Is.Zero);
            Assert.That(ValidationErrors(), Is.Empty);
        }

        [TestCase(HEAD_CHANCE, OFFSET_SHARE)]
        [TestCase(0f, OFFSET_SHARE)]
        [TestCase(1f, 1f)]
        public void BodyAimShares_FromZeroToOne_AreValid(float headChance, float offsetShare)
        {
            _targeting.WithBodyAim(headChance, offsetShare);

            Assert.That(ValidationErrors(), Is.Empty);
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidHeadAimChance_IsRejected(float headChance)
        {
            _targeting.WithBodyAim(headChance, OFFSET_SHARE);

            Assert.That(ValidationErrors(), Is.Not.Empty);
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidAimOffsetShare_IsRejected(float offsetShare)
        {
            _targeting.WithBodyAim(HEAD_CHANCE, offsetShare);

            Assert.That(ValidationErrors(), Is.Not.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CombatHash_ChangesWhenEitherBodyAimShareChanges(bool changesHeadChance)
        {
            _targeting.WithBodyAim(HEAD_CHANCE, OFFSET_SHARE);
            ulong before = _contentHash.Compute(_catalog, _combatAimParamsCreator.Create());

            float headChance = changesHeadChance ? HEAD_CHANCE + SHARE_CHANGE : HEAD_CHANCE;
            float offsetShare = changesHeadChance ? OFFSET_SHARE : OFFSET_SHARE + SHARE_CHANGE;
            _targeting.WithBodyAim(headChance, offsetShare);
            ulong after = _contentHash.Compute(_catalog, _combatAimParamsCreator.Create());

            Assert.That(after, Is.Not.EqualTo(before));
        }

        private List<string> ValidationErrors()
        {
            List<string> errors = new List<string>();
            _combatTargetingValidator.Validate(_targeting, OWNER, errors);

            return errors;
        }
    }
}
