using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Session;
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
    public sealed class NetworkMessageTests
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
        public NetworkMessageTests()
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
        public void JoinRequestMessage_SurvivesSerialization()
        {
            const string BUILD_VERSION = "0.9+abc1234";
            const ulong SCHEMA_FINGERPRINT = 0xf123456789abcdefUL;
            const string PROFILE_ID = "0123456789abcdef0123456789abcdef";
            const string NICKNAME = "Ёжик_42";
            JoinRequestMessage message = new(BUILD_VERSION, SCHEMA_FINGERPRINT, HASH, PROFILE_ID, NICKNAME);
            Writer writer = new();
            writer.WriteJoinRequestMessage(message);
            Reader reader = new(writer.GetArraySegment(), null);

            JoinRequestMessage received = reader.ReadJoinRequestMessage();

            Assert.That(received.BuildVersion, Is.EqualTo(BUILD_VERSION));
            Assert.That(received.SchemaFingerprint, Is.EqualTo(SCHEMA_FINGERPRINT));
            Assert.That(received.CombatContentHash, Is.EqualTo(HASH));
            Assert.That(received.ProfileId, Is.EqualTo(PROFILE_ID));
            Assert.That(received.Nickname, Is.EqualTo(NICKNAME));
        }

        [Test]
        public void JoinRequestProcessKey_SurvivesSerialization()
        {
            const ulong PROCESS_KEY = 0x0123456789abcdefUL;
            JoinRequestMessage message = new JoinRequestMessage("0.9+abc1234", 1UL, HASH, "0123456789abcdef0123456789abcdef", "Tester")
                .WithProcessKey(PROCESS_KEY);
            Writer writer = new();
            writer.WriteJoinRequestMessage(message);
            Reader reader = new(writer.GetArraySegment(), null);

            Assert.That(reader.ReadJoinRequestMessage().ProcessKey, Is.EqualTo(PROCESS_KEY));
        }

        [Test]
        public void JoinRequestWithoutProcessKey_StillReadsTheBuildVersion()
        {
            const string OLD_BUILD_VERSION = "0.8+0000000";
            Writer writer = new();
            writer.WriteString(OLD_BUILD_VERSION);
            writer.WriteUInt64(1UL);
            writer.WriteUInt64(HASH);
            writer.WriteString("0123456789abcdef0123456789abcdef");
            writer.WriteString("Tester");
            Reader reader = new(writer.GetArraySegment(), null);

            JoinRequestMessage received = reader.ReadJoinRequestMessage();

            Assert.That(received.BuildVersion, Is.EqualTo(OLD_BUILD_VERSION));
            Assert.That(received.ProcessKey, Is.EqualTo(0UL));
        }

        [Test]
        public void ProcessKey_RecognizesOnlyItsOwnValue()
        {
            ProcessKey host = new();
            ProcessKey otherWindow = new();

            Assert.That(host.IsThisProcess(host.Value), Is.True);
            Assert.That(host.IsThisProcess(otherWindow.Value), Is.False);
            Assert.That(host.IsThisProcess(0UL), Is.False);
        }

        [Test]
        public void JoinRejectedMessage_SurvivesSerialization()
        {
            const string BUILD_VERSION = "1.0+def5678";
            JoinRejectedMessage message = new(JoinRejection.ServerFull, BUILD_VERSION);
            Writer writer = new();
            writer.WriteJoinRejectedMessage(message);
            Reader reader = new(writer.GetArraySegment(), null);

            JoinRejectedMessage received = reader.ReadJoinRejectedMessage();

            Assert.That(received.Reason, Is.EqualTo(JoinRejection.ServerFull));
            Assert.That(received.ServerBuildVersion, Is.EqualTo(BUILD_VERSION));
        }

        [Test]
        public void CombatContentHandshake_ValidCatalog_GivesItsContentHash()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(catalog);

            try
            {
                bool isComputed = _handshake.TryComputeHash(catalog, out ulong hash, out string error);

                Assert.That(isComputed, Is.True, error);
                Assert.That(hash, Is.EqualTo(_hash.Compute(catalog.Definitions, catalog.Aim)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CombatContentHandshake_MissingCatalog_IsRefused()
        {
            bool isComputed = _handshake.TryComputeHash(null, out ulong _, out string error);

            Assert.That(isComputed, Is.False);
            Assert.That(error, Does.Contain("missing"));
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
    }
}
