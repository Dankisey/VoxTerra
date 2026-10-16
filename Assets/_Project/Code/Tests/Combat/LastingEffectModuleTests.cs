using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class LastingEffectModuleTests
    {
        private const ulong BASELINE_HASH = 7001264534949003181UL;
        private const ulong UNKNOWN_PAYLOAD_HASH = 12638153115695167455UL;
        private const float ADD = 2.5f;
        private const float CHANGED_ADD = 3.5f;
        private const float MULTIPLIER = 0.75f;
        private const float CHANGED_MULTIPLIER = 1.25f;
        private const float LIFESTEAL = 0.25f;
        private const float CHANGED_LIFESTEAL = 0.5f;
        private const ushort ORPHAN_ID = 999;
        private const string OWNER = "Test status";

        private readonly HashSet<CombatDefinition> _owned = new HashSet<CombatDefinition>();
        private readonly List<string> _errors = new List<string>();
        private CombatCatalogData _catalog;
        private CombatCatalogKnownIds _known;
        private StatusDefinition _status;
        private StatDefinition _stat;
        private StatDefinition _otherStat;
        private EffectSetDefinition _reply;
        private EffectSetDefinition _otherReply;
        private MethodInfo _writeLastingEffect;

        [SetUp]
        public void SetUp()
        {
            _catalog = CombatCatalogDefaults.CreateBaseline();
            Own(_catalog.Abilities);
            Own(_catalog.Actions);
            Own(_catalog.Statuses);
            Own(_catalog.Stats);
            Own(_catalog.DamageTypes);
            Own(_catalog.Weapons);
            Own(_catalog.Projectiles);
            Own(_catalog.Zones);
            Own(_catalog.EffectSets);
            _status = _catalog.StatusById(CombatContentIds.Statuses.SLOW);
            _stat = _catalog.StatByKind(CombatStatKind.Health);
            _otherStat = _catalog.StatByKind(CombatStatKind.Stamina);
            _reply = _catalog.EffectSetById(CombatContentIds.EffectSets.PARRY_STAGGER);
            _otherReply = _catalog.EffectSetById(CombatContentIds.EffectSets.GLIDER_HIT_STAGGER);
            _known = new CombatCatalogKnownIds(
                ById(_catalog.Statuses),
                ById(_catalog.Stats),
                ById(_catalog.DamageTypes),
                ById(_catalog.Projectiles),
                ById(_catalog.Zones),
                ById(_catalog.EffectSets),
                ById(_catalog.Actions)
            );
            _writeLastingEffect = typeof(CombatContentHash).GetMethod("AddLastingEffect", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(_writeLastingEffect, Is.Not.Null);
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
        public void BaselineContent_KeepsTheRecordedHash()
        {
            Assert.That(CombatContentHash.Compute(_catalog, CombatAimParams.Default), Is.EqualTo(BASELINE_HASH));
        }

        [TestCase(typeof(ModifyStatLastingEffectData), 1, 16152355372552438587UL)]
        [TestCase(typeof(InvulnerabilityLastingEffectData), 2, 592597218053142079UL)]
        [TestCase(typeof(InvisibilityLastingEffectData), 3, 12638154215206795666UL)]
        [TestCase(typeof(ParryWindowLastingEffectData), 4, 13160573746901963234UL)]
        [TestCase(typeof(LifestealLastingEffectData), 5, 12034988216023017082UL)]
        public void LastingEffectPayload_KeepsTheRecordedTypeTagAndFieldBytes(Type dataType, int expectedTag, ulong expectedHash)
        {
            LastingEffectData effect = CreateEffect(dataType);

            Assert.That(PayloadHash(effect), Is.EqualTo(expectedHash));
            Assert.That(LastingEffectModules.Default.TryGet(dataType, out LastingEffectModule module), Is.True);
            Assert.That(module.DataType, Is.EqualTo(dataType));
            Assert.That(module.HashTag, Is.EqualTo(expectedTag));
            CombatContentHashWriter writer = new CombatContentHashWriter();
            writer.AddByte(module.HashTag);
            module.WriteFields(writer, effect);
            Assert.That(writer.Hash, Is.EqualTo(expectedHash));
            Validate(effect);
            Assert.That(_errors, Is.Empty, JoinErrors());
        }

        /// <remarks>Поиск типов нужен только тесту: новые данные требуют явной регистрации поддержки.</remarks>
        [Test]
        public void EveryConcreteLastingEffectInShared_HasOneModuleAndAUniqueNonzeroTag()
        {
            Type effectBase = typeof(LastingEffectData);
            HashSet<byte> tags = new HashSet<byte>();

            foreach (Type dataType in effectBase.Assembly.GetTypes())
            {
                bool isLastingEffect = dataType.IsAbstract == false && effectBase.IsAssignableFrom(dataType);

                if (isLastingEffect == false)
                    continue;

                Assert.That(LastingEffectModules.Default.TryGet(dataType, out LastingEffectModule module), Is.True, dataType.FullName);
                Assert.That(module.DataType, Is.EqualTo(dataType));
                Assert.That(module.HashTag, Is.Not.Zero, dataType.FullName);
                Assert.That(tags.Add(module.HashTag), Is.True, dataType.FullName);
            }
        }

        [Test]
        public void Registry_RejectsMissingModulesDuplicateTypesAndInvalidTags()
        {
            Assert.Throws<ArgumentNullException>(() => new LastingEffectModules((LastingEffectModule[])null));
            Assert.Throws<ArgumentException>(() => new LastingEffectModules(new LastingEffectModule[] { null }));
            Assert.Throws<ArgumentException>(() => new LastingEffectModules(new ModifyStatLastingEffectModule(), new ModifyStatLastingEffectModule()));
            Assert.Throws<ArgumentException>(() => new LastingEffectModules(
                new TestModule(typeof(UnknownLastingEffect), 1),
                new TestModule(typeof(OtherUnknownLastingEffect), 1)
            ));
            Assert.Throws<ArgumentException>(() => new LastingEffectModules(new TestModule(typeof(UnknownLastingEffect), 0)));
        }

        [Test]
        public void Registry_DoesNotProvideFallbackForUnknownOrAbstractEffectTypes()
        {
            Assert.That(LastingEffectModules.Default.TryGet(typeof(UnknownLastingEffect), out _), Is.False);
            Assert.That(LastingEffectModules.Default.TryGet(typeof(LastingEffectData), out _), Is.False);
        }

        [Test]
        public void ModifyStat_EveryAuthoredFieldChangesTheWholeCatalogHash()
        {
            ulong original = CatalogHash(new ModifyStatLastingEffectData(_stat, ADD, MULTIPLIER, LastingEffectStackPolicy.Multiply));
            LastingEffectData[] changes =
            {
                new ModifyStatLastingEffectData(_otherStat, ADD, MULTIPLIER, LastingEffectStackPolicy.Multiply),
                new ModifyStatLastingEffectData(_stat, CHANGED_ADD, MULTIPLIER, LastingEffectStackPolicy.Multiply),
                new ModifyStatLastingEffectData(_stat, ADD, CHANGED_MULTIPLIER, LastingEffectStackPolicy.Multiply),
                new ModifyStatLastingEffectData(_stat, ADD, MULTIPLIER, LastingEffectStackPolicy.None)
            };
            HashSet<ulong> hashes = new HashSet<ulong> { original };

            foreach (LastingEffectData effect in changes)
                Assert.That(hashes.Add(CatalogHash(effect)), Is.True);
        }

        [Test]
        public void Invulnerability_AttackingBreakFlagChangesTheWholeCatalogHash()
        {
            ulong persistent = CatalogHash(new InvulnerabilityLastingEffectData(false));

            Assert.That(CatalogHash(new InvulnerabilityLastingEffectData(true)), Is.Not.EqualTo(persistent));
        }

        [Test]
        public void ParryWindow_ReplyNumberAndMissingReplyHaveDistinctWholeCatalogHashes()
        {
            ulong firstReply = CatalogHash(new ParryWindowLastingEffectData(_reply));
            ulong otherReply = CatalogHash(new ParryWindowLastingEffectData(_otherReply));
            ulong missingReply = CatalogHash(new ParryWindowLastingEffectData());

            Assert.That(otherReply, Is.Not.EqualTo(firstReply));
            Assert.That(missingReply, Is.Not.EqualTo(firstReply));
            Assert.That(missingReply, Is.Not.EqualTo(otherReply));
        }

        [Test]
        public void Lifesteal_FractionChangesTheWholeCatalogHash()
        {
            ulong original = CatalogHash(new LifestealLastingEffectData(LIFESTEAL));

            Assert.That(CatalogHash(new LifestealLastingEffectData(CHANGED_LIFESTEAL)), Is.Not.EqualTo(original));
        }

        [Test]
        public void Invisibility_HasItsOwnHashDespiteHavingNoAuthoredFields()
        {
            ulong invisible = CatalogHash(new InvisibilityLastingEffectData());

            Assert.That(CatalogHash(null), Is.Not.EqualTo(invisible));
            Assert.That(CatalogHash(new UnknownLastingEffect()), Is.Not.EqualTo(invisible));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingOrUnknownLastingEffect_IsRejectedAndKeepsTheUnknownHashTag(bool isUnknown)
        {
            LastingEffectData effect = isUnknown ? new UnknownLastingEffect() : null;

            Validate(new InvisibilityLastingEffectData(), effect);

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(JoinErrors(), Does.Contain(OWNER + ": длящийся эффект 1"));
            Assert.That(PayloadHash(effect), Is.EqualTo(UNKNOWN_PAYLOAD_HASH));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ModifyStat_RejectsMissingOrUnlistedStatReferences(bool isMissing)
        {
            StatDefinition stat = isMissing ? null : Own(StatDefinition.Create(ORPHAN_ID, CombatStatKind.None, ADD));

            Validate(new ModifyStatLastingEffectData(stat, ADD, MULTIPLIER));

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(JoinErrors(), Does.Contain("стат"));
        }

        [Test]
        public void ModifyStat_RejectsAnotherInstanceWithTheSameIdEvenThoughItsHashMatches()
        {
            StatDefinition alias = Own(Object.Instantiate(_stat));
            ModifyStatLastingEffectData canonical = new ModifyStatLastingEffectData(_stat, ADD, MULTIPLIER);
            ModifyStatLastingEffectData wrongInstance = new ModifyStatLastingEffectData(alias, ADD, MULTIPLIER);

            Validate(wrongInstance);

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(JoinErrors(), Does.Contain("другой экземпляр вне каталога"));
            Assert.That(PayloadHash(wrongInstance), Is.EqualTo(PayloadHash(canonical)));
        }

        [Test]
        public void ParryWindow_AllowsNoReplyAndAcceptsTheExactListedReply()
        {
            Validate(new ParryWindowLastingEffectData());
            Assert.That(_errors, Is.Empty, JoinErrors());

            Validate(new ParryWindowLastingEffectData(_reply));
            Assert.That(_errors, Is.Empty, JoinErrors());
        }

        [Test]
        public void ParryWindow_RejectsAnUnlistedReply()
        {
            EffectSetDefinition orphan = Own(EffectSetDefinition.Create(ORPHAN_ID));

            Validate(new ParryWindowLastingEffectData(orphan));

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(JoinErrors(), Does.Contain("ответ парирования"));
            Assert.That(JoinErrors(), Does.Contain("не перечислена в каталоге"));
        }

        [Test]
        public void ParryWindow_RejectsAnotherReplyInstanceWithTheSameIdEvenThoughItsHashMatches()
        {
            EffectSetDefinition alias = Own(Object.Instantiate(_reply));
            ParryWindowLastingEffectData canonical = new ParryWindowLastingEffectData(_reply);
            ParryWindowLastingEffectData wrongInstance = new ParryWindowLastingEffectData(alias);

            Validate(wrongInstance);

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(JoinErrors(), Does.Contain("другой экземпляр вне каталога"));
            Assert.That(PayloadHash(wrongInstance), Is.EqualTo(PayloadHash(canonical)));
        }

        [Test]
        public void DuplicateParryWindowsAreRejectedWhileRepeatedOtherEffectsRemainValid()
        {
            Validate(new ParryWindowLastingEffectData(), new ParryWindowLastingEffectData(_reply));

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(JoinErrors(), Does.Contain("больше одного окна парирования"));
            _errors.Clear();

            Validate(new InvisibilityLastingEffectData(), new InvisibilityLastingEffectData());

            Assert.That(_errors, Is.Empty, JoinErrors());
        }

        [TestCase(0f, true)]
        [TestCase(1f, true)]
        [TestCase(-0.01f, false)]
        [TestCase(1.01f, false)]
        [TestCase(float.NaN, true)]
        [TestCase(float.PositiveInfinity, false)]
        [TestCase(float.NegativeInfinity, false)]
        public void Lifesteal_KeepsTheCurrentRangeAndNonfiniteValidationContract(float fraction, bool isValid)
        {
            Validate(new LifestealLastingEffectData(fraction));

            Assert.That(_errors.Count == 0, Is.EqualTo(isValid), JoinErrors());

            if (isValid == false)
                Assert.That(JoinErrors(), Does.Contain("должна быть от нуля до единицы"));
        }

        [Test]
        public void ModifyStat_ValidationChecksItsReferenceWithoutAddingNumericOrStackPolicyRules()
        {
            const LastingEffectStackPolicy UNLISTED_POLICY = (LastingEffectStackPolicy)42;

            Validate(new ModifyStatLastingEffectData(_stat, float.NaN, float.PositiveInfinity, UNLISTED_POLICY));

            Assert.That(_errors, Is.Empty, JoinErrors());
        }

        private LastingEffectData CreateEffect(Type dataType)
        {
            if (dataType == typeof(ModifyStatLastingEffectData))
                return new ModifyStatLastingEffectData(_stat, ADD, MULTIPLIER, LastingEffectStackPolicy.Multiply);

            if (dataType == typeof(InvulnerabilityLastingEffectData))
                return new InvulnerabilityLastingEffectData(false);

            if (dataType == typeof(InvisibilityLastingEffectData))
                return new InvisibilityLastingEffectData();

            if (dataType == typeof(ParryWindowLastingEffectData))
                return new ParryWindowLastingEffectData(_reply);

            return new LifestealLastingEffectData(LIFESTEAL);
        }

        private void Validate(params LastingEffectData[] effects)
        {
            LastingEffectsValidator.Validate(effects, OWNER, _known, _errors);
        }

        private ulong CatalogHash(LastingEffectData effect)
        {
            _status.WithLastingEffects(effect);

            return CombatContentHash.Compute(_catalog, CombatAimParams.Default);
        }

        private ulong PayloadHash(LastingEffectData effect)
        {
            CombatContentHashWriter writer = new CombatContentHashWriter();
            _writeLastingEffect.Invoke(null, new object[] { writer, effect });

            return writer.Hash;
        }

        private Dictionary<ushort, CombatDefinition> ById(IEnumerable<CombatDefinition> definitions)
        {
            Dictionary<ushort, CombatDefinition> result = new Dictionary<ushort, CombatDefinition>();

            foreach (CombatDefinition definition in definitions)
                result.Add(definition.Id, definition);

            return result;
        }

        private T Own<T>(T definition) where T : CombatDefinition
        {
            _owned.Add(definition);

            return definition;
        }

        private void Own(IEnumerable<CombatDefinition> definitions)
        {
            foreach (CombatDefinition definition in definitions)
                _owned.Add(definition);
        }

        private string JoinErrors()
        {
            return string.Join("\n", _errors);
        }

        [Serializable]
        private sealed class UnknownLastingEffect : LastingEffectData
        {
        }

        [Serializable]
        private sealed class OtherUnknownLastingEffect : LastingEffectData
        {
        }

        private sealed class TestModule : LastingEffectModule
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

            public override void Validate(LastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
            {
            }

            public override void WriteFields(CombatContentHashWriter writer, LastingEffectData effect)
            {
            }
        }
    }
}
