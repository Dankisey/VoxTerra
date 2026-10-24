using System;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Tests.Combat.Defaults;
using FishNet.Serializing;
using NUnit.Framework;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class CombatContentMessageTests
    {
        private const ulong HASH = 9876543210123456789UL;
        private CombatContentHash _hash;
        private CombatContentHandshake _handshake;
        private readonly ActionInputRuleModules _actionInputRuleModules;
        private readonly ActionTriggerModules _actionTriggerModules;
        private readonly CombatActionValidator _combatActionValidator;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatEffectModules _combatEffectModules;
        private readonly CombatEffectsValidator _combatEffectsValidator;
        private readonly CombatReferenceValidator _combatReferenceValidator;
        private readonly CombatRuntimeCapacityValidator _combatRuntimeCapacityValidator;
        private readonly CombatStatusCycleValidator _combatStatusCycleValidator;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;
        private readonly CombatWeaponValidator _combatWeaponValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatContentMessageTests()
        {
            _actionInputRuleModules = _testComposition.Get<ActionInputRuleModules>();
            _actionTriggerModules = _testComposition.Get<ActionTriggerModules>();
            _combatActionValidator = _testComposition.Get<CombatActionValidator>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatEffectModules = _testComposition.Get<CombatEffectModules>();
            _combatEffectsValidator = _testComposition.Get<CombatEffectsValidator>();
            _combatReferenceValidator = _testComposition.Get<CombatReferenceValidator>();
            _combatRuntimeCapacityValidator = _testComposition.Get<CombatRuntimeCapacityValidator>();
            _combatStatusCycleValidator = _testComposition.Get<CombatStatusCycleValidator>();
            _combatTargetingModules = _testComposition.Get<CombatTargetingModules>();
            _combatTargetLimitValidator = _testComposition.Get<CombatTargetLimitValidator>();
            _combatWeaponValidator = _testComposition.Get<CombatWeaponValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            LastingEffectModules modules = new LastingEffectModules(combatReferenceValidatorDependency: _combatReferenceValidator);
            LastingEffectsValidator lastingEffects = new LastingEffectsValidator(modules);
            CombatCatalogValidator validator = new CombatCatalogValidator(
                new CombatDefinitionsValidator(
                    lastingEffects,
                    combatActionValidatorDependency: _combatActionValidator,
                    combatEffectsValidatorDependency: _combatEffectsValidator,
                    combatTargetLimitValidatorDependency: _combatTargetLimitValidator
                ),
                combatActionValidatorDependency: _combatActionValidator,
                combatReferenceValidatorDependency: _combatReferenceValidator,
                combatRuntimeCapacityValidatorDependency: _combatRuntimeCapacityValidator,
                combatStatusCycleValidatorDependency: _combatStatusCycleValidator,
                combatWeaponValidatorDependency: _combatWeaponValidator
            );
            _hash = new CombatContentHash(
                modules,
                actionInputRuleModulesDependency: _actionInputRuleModules,
                actionTriggerModulesDependency: _actionTriggerModules,
                combatEffectModulesDependency: _combatEffectModules,
                combatTargetingModulesDependency: _combatTargetingModules
            );
            _handshake = new CombatContentHandshake(validator, _hash);
        }

        [Test]
        public void CombatContentMessage_SurvivesSerialization()
        {
            CombatAimParams aim = new CombatAimParams
            {
                MinZoom = 1.5f,
                MaxZoom = 7.5f,
                ShoulderOffset = new Vector3(0.4f, 0.8f, -0.2f),
                PivotOffset = new Vector3(-0.1f, 1.2f, 0.3f),
                CollisionMargin = 0.125f,
                CollisionProbeRadius = 0.375f
            };

            CombatContentMessage received = RoundTrip(new CombatContentMessage(HASH, aim));

            Assert.That(received.Hash, Is.EqualTo(HASH));
            Assert.That(received.Aim.MinZoom, Is.EqualTo(aim.MinZoom));
            Assert.That(received.Aim.MaxZoom, Is.EqualTo(aim.MaxZoom));
            Assert.That(received.Aim.ShoulderOffset, Is.EqualTo(aim.ShoulderOffset));
            Assert.That(received.Aim.PivotOffset, Is.EqualTo(aim.PivotOffset));
            Assert.That(received.Aim.CollisionMargin, Is.EqualTo(aim.CollisionMargin));
            Assert.That(received.Aim.CollisionProbeRadius, Is.EqualTo(aim.CollisionProbeRadius));
        }

        [Test]
        public void CombatContentHandshake_MismatchedHashBlocksClient()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(catalog);

            ulong localHash = _hash.Compute(catalog.Definitions, catalog.Aim);
            CombatContentMessage message = new CombatContentMessage(localHash + 1UL, catalog.Aim);

            try
            {
                Assert.That(_handshake.TryValidateClient(catalog, message, out string error), Is.False);
                Assert.That(error, Does.Contain("mismatch"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ProjectileVisualMessage_SurvivesSerialization(bool startsAtContact)
        {
            ProjectileVisualMessage message = new ProjectileVisualMessage(
                14u,
                91u,
                3,
                new Vector3(1.25f, 2.5f, -3.75f),
                new Vector3(-4.5f, 6.25f, 7.5f),
                -9.81f,
                2.75f,
                startsAtContact
            );

            Writer writer = new Writer();
            writer.WriteProjectileVisualMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            ProjectileVisualMessage received = reader.ReadProjectileVisualMessage();

            Assert.That(received.SourceNetworkId, Is.EqualTo(message.SourceNetworkId));
            Assert.That(received.PredictionKey, Is.EqualTo(message.PredictionKey));
            Assert.That(received.DefinitionId, Is.EqualTo(message.DefinitionId));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.Velocity, Is.EqualTo(message.Velocity));
            Assert.That(received.Gravity, Is.EqualTo(message.Gravity));
            Assert.That(received.LifetimeSeconds, Is.EqualTo(message.LifetimeSeconds));
            Assert.That(received.StartsAtContact, Is.EqualTo(startsAtContact));
        }

        [Test]
        public void ProjectileCancelMessage_SurvivesSerializationWithItsFullKey()
        {
            const uint SOURCE_NETWORK_ID = 0xf1234567u;
            const uint PREDICTION_KEY = 0x87654321u;
            ProjectileCancelMessage message = new(SOURCE_NETWORK_ID, PREDICTION_KEY);
            Writer writer = new();
            writer.WriteProjectileCancelMessage(message);
            Reader reader = new(writer.GetArraySegment(), null);

            ProjectileCancelMessage received = reader.ReadProjectileCancelMessage();

            Assert.That(received.SourceNetworkId, Is.EqualTo(SOURCE_NETWORK_ID));
            Assert.That(received.PredictionKey, Is.EqualTo(PREDICTION_KEY));
        }

        [Test]
        public void ProjectileRestMessage_SurvivesSerializationWithItsBodyAnchor()
        {
            ProjectileRestMessage message = new(
                0xf1234567u,
                0x87654321u,
                0xf123,
                new Vector3(1.25f, -2.5f, 3.75f),
                new Vector3(-0.5f, 0.25f, 0.75f),
                0xf8765432u,
                0xe1234567u,
                new Vector3(-0.125f, 1.625f, 0.875f),
                new Vector3(0.25f, -0.5f, 0.75f)
            );
            Writer writer = new();
            writer.WriteProjectileRestMessage(message);
            Reader reader = new(writer.GetArraySegment(), null);

            ProjectileRestMessage received = reader.ReadProjectileRestMessage();

            Assert.That(received.SourceNetworkId, Is.EqualTo(message.SourceNetworkId));
            Assert.That(received.PredictionKey, Is.EqualTo(message.PredictionKey));
            Assert.That(received.DefinitionId, Is.EqualTo(message.DefinitionId));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.Direction, Is.EqualTo(message.Direction));
            Assert.That(received.UntilTick, Is.EqualTo(message.UntilTick));
            Assert.That(received.SurfaceNetworkId, Is.EqualTo(message.SurfaceNetworkId));
            Assert.That(received.LocalPosition, Is.EqualTo(message.LocalPosition));
            Assert.That(received.LocalDirection, Is.EqualTo(message.LocalDirection));
        }

        [Test]
        public void ZoneRemovedMessage_SurvivesSerialization()
        {
            const uint ZONE_KEY = 0xf8765432u;
            ZoneRemovedMessage message = new(ZONE_KEY);
            Writer writer = new();
            writer.WriteZoneRemovedMessage(message);
            Reader reader = new(writer.GetArraySegment(), null);

            ZoneRemovedMessage received = reader.ReadZoneRemovedMessage();

            Assert.That(received.Key, Is.EqualTo(ZONE_KEY));
        }

        [Test]
        public void ZoneVisualMessage_SurvivesSerialization()
        {
            ZoneVisualMessage message = new ZoneVisualMessage(
                77u,
                2,
                new Vector3(-8.5f, 12.25f, 4.75f),
                2.5f,
                2f,
                9.5f
            );

            Writer writer = new Writer();
            writer.WriteZoneVisualMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            ZoneVisualMessage received = reader.ReadZoneVisualMessage();

            Assert.That(received.Key, Is.EqualTo(message.Key));
            Assert.That(received.DefinitionId, Is.EqualTo(message.DefinitionId));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.Radius, Is.EqualTo(message.Radius));
            Assert.That(received.Height, Is.EqualTo(message.Height));
            Assert.That(received.LifetimeSeconds, Is.EqualTo(message.LifetimeSeconds));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CombatParryMessage_SurvivesSerialization(bool reactsOnSource)
        {
            CombatParryMessage message = new CombatParryMessage(7u, 12u, new Vector3(1.5f, 2.25f, -3f), 812u, reactsOnSource);
            Writer writer = new Writer();
            writer.WriteCombatParryMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            CombatParryMessage received = reader.ReadCombatParryMessage();

            Assert.That(received.ParrierNetworkId, Is.EqualTo(message.ParrierNetworkId));
            Assert.That(received.SourceNetworkId, Is.EqualTo(message.SourceNetworkId));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.OriginalTick, Is.EqualTo(message.OriginalTick));
            Assert.That(received.ReactsOnSource, Is.EqualTo(reactsOnSource));
        }

        [Test]
        public void CombatFeedbackMessage_SurvivesSerialization()
        {
            CombatFeedbackMessage message = new CombatFeedbackMessage(
                14u,
                27u,
                CombatSourceKind.Projectile,
                3,
                2,
                91u,
                18.5f,
                new Vector3(1.25f, 2.5f, -3.75f),
                new Vector3(-0.5f, 0f, 0.75f),
                true
            );
            Writer writer = new Writer();
            writer.WriteCombatFeedbackMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            CombatFeedbackMessage received = reader.ReadCombatFeedbackMessage();

            Assert.That(received.SourceNetworkId, Is.EqualTo(message.SourceNetworkId));
            Assert.That(received.TargetNetworkId, Is.EqualTo(message.TargetNetworkId));
            Assert.That(received.SourceKind, Is.EqualTo(CombatSourceKind.Projectile));
            Assert.That(received.DefinitionId, Is.EqualTo(message.DefinitionId));
            Assert.That(received.EffectId, Is.EqualTo(message.EffectId));
            Assert.That(received.FeedbackId, Is.EqualTo(message.FeedbackId));
            Assert.That(received.Amount, Is.EqualTo(message.Amount));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.Direction, Is.EqualTo(message.Direction));
            Assert.That(received.CanMatchPrediction, Is.True);
        }

        private CombatContentMessage RoundTrip(CombatContentMessage message)
        {
            Writer writer = new Writer();
            writer.WriteCombatContentMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);

            return reader.ReadCombatContentMessage();
        }
    }
}
