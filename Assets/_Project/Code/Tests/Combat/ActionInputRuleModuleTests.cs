using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionInputRuleModuleTests
    {
        private const ulong BASELINE_HASH = 7001264534949003181UL;
        private const ulong UNKNOWN_LIST_HASH = 15568218984286027500UL;
        private const ushort ACTION_ID = 901;
        private const int MIN_CHARGE = 4;
        private const int MAX_CHARGE = 10;
        private const int FINISH_TICKS = 2;
        private const float MOVEMENT_SHARE = 0.25f;
        private const float OTHER_MOVEMENT_SHARE = 0.5f;
        private const string OWNER = "Test action";

        private readonly HashSet<CombatDefinition> _owned = new HashSet<CombatDefinition>();
        private readonly List<string> _errors = new List<string>();
        private CombatActionDefinition _action;

        [SetUp]
        public void SetUp()
        {
            _action = Own(CombatActionDefinition.Create(ACTION_ID)).WithFinishTicks(FINISH_TICKS);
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
            CombatCatalogData baseline = CombatCatalogDefaults.CreateBaseline();
            Own(baseline.Abilities);
            Own(baseline.Actions);
            Own(baseline.Statuses);
            Own(baseline.Stats);
            Own(baseline.DamageTypes);
            Own(baseline.Weapons);
            Own(baseline.Projectiles);
            Own(baseline.Zones);
            Own(baseline.EffectSets);

            Assert.That(CombatContentHash.Compute(baseline, CombatAimParams.Default), Is.EqualTo(BASELINE_HASH));
        }

        [TestCase(typeof(StartActionPressRuleData), 1, 15568220083797655711UL)]
        [TestCase(typeof(ChargeHoldRuleData), 2, 12412356751277898526UL)]
        [TestCase(typeof(ContinueComboHoldRuleData), 3, 15568222282820912133UL)]
        [TestCase(typeof(GoToPhaseReleaseRuleData), 4, 18104756131239830393UL)]
        [TestCase(typeof(CancelBelowChargeReleaseRuleData), 5, 12427739789881370311UL)]
        public void InputRule_KeepsItsRecordedTagPayloadAndRuntimeRole(Type dataType, int expectedTag, ulong expectedHash)
        {
            object rule = CreateRule(dataType);
            Assert.That(FindModule(dataType, out ActionInputRuleModule module), Is.True);
            Assert.That(module.DataType, Is.EqualTo(dataType));
            Assert.That(module.HashTag, Is.EqualTo(expectedTag));
            CombatContentHashWriter writer = new CombatContentHashWriter();
            writer.AddInt(1);
            writer.AddByte(module.HashTag);

            if (rule is ActionPressRuleData press)
            {
                ActionPressRuleModule pressModule = (ActionPressRuleModule)module;
                pressModule.WriteFields(writer, press);
                Assert.That(pressModule.StartsOnPress, Is.True);
                Assert.That(RuleListHash(InputFamily.Press, rule), Is.EqualTo(expectedHash));
            }
            else if (rule is ActionHoldRuleData hold)
            {
                ActionHoldRuleModule holdModule = (ActionHoldRuleModule)module;
                holdModule.WriteFields(writer, hold);
                Assert.That(holdModule.ContinuesComboOnHold, Is.EqualTo(dataType == typeof(ContinueComboHoldRuleData)));
                Assert.That(holdModule.ChargeOf(hold), Is.SameAs(rule as ChargeHoldRuleData));
                Assert.That(RuleListHash(InputFamily.Hold, rule), Is.EqualTo(expectedHash));
            }
            else
            {
                ActionReleaseRuleData release = (ActionReleaseRuleData)rule;
                ActionReleaseRuleModule releaseModule = (ActionReleaseRuleModule)module;
                releaseModule.WriteFields(writer, release);
                bool hasPhase = dataType == typeof(GoToPhaseReleaseRuleData);
                Assert.That(releaseModule.TryGetReleasePhase(release, out ActionTriggerPhase phase), Is.EqualTo(hasPhase));
                Assert.That(phase, Is.EqualTo(hasPhase ? ActionTriggerPhase.Recovery : ActionTriggerPhase.Active));
                Assert.That(releaseModule.IsCancelledOnRelease(release, MIN_CHARGE - 1u), Is.EqualTo(hasPhase == false));
                Assert.That(releaseModule.IsCancelledOnRelease(release, MIN_CHARGE), Is.False);
                Assert.That(RuleListHash(InputFamily.Release, rule), Is.EqualTo(expectedHash));
            }

            Assert.That(writer.Hash, Is.EqualTo(expectedHash));
        }

        /// <remarks>Поиск типов нужен только тесту: новый вид данных не должен остаться без явной поддержки.</remarks>
        [Test]
        public void EveryConcreteInputRuleInShared_HasTheRightFamilyAndAUniqueNonzeroTag()
        {
            Type[] families = { typeof(ActionPressRuleData), typeof(ActionHoldRuleData), typeof(ActionReleaseRuleData) };
            HashSet<byte> tags = new HashSet<byte>();

            foreach (Type family in families)
            {
                foreach (Type dataType in family.Assembly.GetTypes())
                {
                    bool isRule = dataType.IsAbstract == false && family.IsAssignableFrom(dataType);

                    if (isRule == false)
                        continue;

                    Assert.That(FindModule(dataType, out ActionInputRuleModule module), Is.True, dataType.FullName);
                    Assert.That(module.DataType, Is.EqualTo(dataType));
                    Assert.That(module.HashTag, Is.Not.Zero, dataType.FullName);
                    Assert.That(tags.Add(module.HashTag), Is.True, dataType.FullName);
                    Assert.That(ActionInputRuleModules.Default.TryGetPress(dataType, out _), Is.EqualTo(family == typeof(ActionPressRuleData)));
                    Assert.That(ActionInputRuleModules.Default.TryGetHold(dataType, out _), Is.EqualTo(family == typeof(ActionHoldRuleData)));
                    Assert.That(ActionInputRuleModules.Default.TryGetRelease(dataType, out _), Is.EqualTo(family == typeof(ActionReleaseRuleData)));
                }
            }

            Assert.That(FindModule(typeof(UnknownPressRule), out _), Is.False);
            Assert.That(FindModule(typeof(UnknownHoldRule), out _), Is.False);
            Assert.That(FindModule(typeof(UnknownReleaseRule), out _), Is.False);
        }

        [Test]
        public void Registry_RejectsMissingFamilyArraysAndMissingEntries()
        {
            Assert.Throws<ArgumentNullException>(() => new ActionInputRuleModules(null, Array.Empty<ActionHoldRuleModule>(), Array.Empty<ActionReleaseRuleModule>()));
            Assert.Throws<ArgumentNullException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), null, Array.Empty<ActionReleaseRuleModule>()));
            Assert.Throws<ArgumentNullException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), Array.Empty<ActionHoldRuleModule>(), null));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(new ActionPressRuleModule[] { null }, Array.Empty<ActionHoldRuleModule>(), Array.Empty<ActionReleaseRuleModule>()));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), new ActionHoldRuleModule[] { null }, Array.Empty<ActionReleaseRuleModule>()));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), Array.Empty<ActionHoldRuleModule>(), new ActionReleaseRuleModule[] { null }));
        }

        [Test]
        public void Registry_RejectsRepeatedTypesInEachFamily()
        {
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                new ActionPressRuleModule[] { new StartActionPressRuleModule(), new StartActionPressRuleModule() },
                Array.Empty<ActionHoldRuleModule>(),
                Array.Empty<ActionReleaseRuleModule>()
            ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                Array.Empty<ActionPressRuleModule>(),
                new ActionHoldRuleModule[] { new ChargeHoldRuleModule(), new ChargeHoldRuleModule() },
                Array.Empty<ActionReleaseRuleModule>()
            ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                Array.Empty<ActionPressRuleModule>(),
                Array.Empty<ActionHoldRuleModule>(),
                new ActionReleaseRuleModule[] { new GoToPhaseReleaseRuleModule(), new GoToPhaseReleaseRuleModule() }
            ));
        }

        [Test]
        public void Registry_RejectsZeroTagsAndSharedTagsAcrossFamilies()
        {
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                new ActionPressRuleModule[] { new TestPressModule(0) },
                Array.Empty<ActionHoldRuleModule>(),
                Array.Empty<ActionReleaseRuleModule>()
            ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                new ActionPressRuleModule[] { new TestPressModule(1) },
                new ActionHoldRuleModule[] { new TestHoldModule(1) },
                Array.Empty<ActionReleaseRuleModule>()
            ));
        }

        [Test]
        public void MissingAndUnknownRulesAreIgnoredAtRuntimeAndReportErrorsInFamilyOrder()
        {
            _action.WithPressRules(new ActionPressRuleData[] { null, new UnknownPressRule() })
                .WithHoldRules(new ActionHoldRuleData[] { null, new UnknownHoldRule() })
                .WithReleaseRules(new ActionReleaseRuleData[] { null, new UnknownReleaseRule() });

            Assert.That(ActionInputRules.StartsOnPress(_action), Is.False);
            Assert.That(ActionInputRules.ChargeOf(_action), Is.Null);
            Assert.That(ActionInputRules.IsCharged(_action), Is.False);
            Assert.That(ActionInputRules.ContinuesComboOnHold(_action), Is.False);
            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, 0u), Is.False);
            Assert.That(ActionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase phase), Is.False);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Active));

            Validate();

            Assert.That(_errors, Is.EqualTo(new[]
            {
                OWNER + ": правило нажатия 0 потеряно или не задано",
                OWNER + ": правило нажатия 1 неизвестного вида",
                OWNER + ": правило удержания 0 потеряно или не задано",
                OWNER + ": правило удержания 1 неизвестного вида",
                OWNER + ": правила отпускания у действия, которое заряд не копит, не сработают никогда",
                OWNER + ": правило отпускания 0 потеряно или не задано",
                OWNER + ": правило отпускания 1 неизвестного вида"
            }));
        }

        [Test]
        public void NullDefinitionKeepsTheSafeConsumerFallbacks()
        {
            Assert.That(ActionInputRules.StartsOnPress(null), Is.False);
            Assert.That(ActionInputRules.ChargeOf(null), Is.Null);
            Assert.That(ActionInputRules.IsCharged(null), Is.False);
            Assert.That(ActionInputRules.ContinuesComboOnHold(null), Is.False);
            Assert.That(ActionInputRules.IsCancelledOnRelease(null, MAX_CHARGE), Is.True);
            Assert.That(ActionInputRules.TryGetReleasePhase(null, out ActionTriggerPhase phase), Is.False);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Active));
        }

        [Test]
        public void RuntimeKeepsTheFirstChargeAndTheFirstReleasePhaseWhileValidationFindsDuplicateCharge()
        {
            ChargeHoldRuleData first = Charge();
            ChargeHoldRuleData second = new ChargeHoldRuleData(MIN_CHARGE + 1, MAX_CHARGE, OTHER_MOVEMENT_SHARE);
            _action.WithHoldRules(first, second)
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Recovery), new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));

            Assert.That(ActionInputRules.ChargeOf(_action), Is.SameAs(first));
            Assert.That(ActionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase phase), Is.True);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Recovery));

            Validate();

            Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": заряд задан больше одного раза" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnyCancelRuleTakesPriorityRegardlessOfWhereTheReleasePhaseAppears(bool cancelFirst)
        {
            CancelBelowChargeReleaseRuleData cancel = new CancelBelowChargeReleaseRuleData(MIN_CHARGE);
            GoToPhaseReleaseRuleData phase = new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active);
            ActionReleaseRuleData[] rules = cancelFirst
                ? new ActionReleaseRuleData[] { cancel, phase }
                : new ActionReleaseRuleData[] { phase, cancel };
            _action.WithHoldRules(Charge()).WithReleaseRules(rules);

            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, MIN_CHARGE - 1u), Is.True);
            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, MIN_CHARGE), Is.False);
            Assert.That(ActionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase actual), Is.True);
            Assert.That(actual, Is.EqualTo(ActionTriggerPhase.Active));

            _action.WithReleaseRules(cancel, phase, new CancelBelowChargeReleaseRuleData(MAX_CHARGE));

            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, MIN_CHARGE), Is.True);
            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, MAX_CHARGE), Is.False);
        }

        [Test]
        public void InvalidNegativeCancelThresholdKeepsItsUnsignedRuntimeComparisonAndValidationError()
        {
            _action.WithHoldRules(Charge())
                .WithReleaseRules(new CancelBelowChargeReleaseRuleData(-1), new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));

            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, 0u), Is.True);
            Assert.That(ActionInputRules.IsCancelledOnRelease(_action, uint.MaxValue), Is.False);

            Validate();

            Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": порог отмены по заряду не может быть отрицательным" }));
        }

        [TestCase(0f, true)]
        [TestCase(1f, true)]
        [TestCase(float.NaN, true)]
        [TestCase(float.PositiveInfinity, false)]
        [TestCase(float.NegativeInfinity, false)]
        [TestCase(-0.01f, false)]
        [TestCase(1.01f, false)]
        public void ChargeMovementValidationKeepsItsBoundariesAndExistingNaNContract(float movement, bool isValid)
        {
            _action.WithHoldRules(new ChargeHoldRuleData(MIN_CHARGE, MAX_CHARGE, movement))
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));

            Validate();

            if (isValid)
                Assert.That(_errors, Is.Empty);
            else
                Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": доля скорости при заряде вне 0..1 в правиле удержания 0" }));
        }

        [Test]
        public void ValidationKeepsIndividualErrorsBeforeTheHoldAndReleaseAggregateErrors()
        {
            _action.WithPressRules(new ActionPressRuleData[] { null })
                .WithHoldRules(new ChargeHoldRuleData(-1, -2, 1.01f), Charge(), new ContinueComboHoldRuleData())
                .WithReleaseRules(new ActionReleaseRuleData[] { null, new UnknownReleaseRule() });

            Validate();

            Assert.That(_errors, Is.EqualTo(new[]
            {
                OWNER + ": правило нажатия 0 потеряно или не задано",
                OWNER + ": неверные тики заряда в правиле удержания 0",
                OWNER + ": доля скорости при заряде вне 0..1 в правиле удержания 0",
                OWNER + ": заряд задан больше одного раза",
                OWNER + ": удержание не может и копить заряд, и продолжать связку",
                OWNER + ": правило отпускания 0 потеряно или не задано",
                OWNER + ": правило отпускания 1 неизвестного вида",
                OWNER + ": действие с зарядом никуда не переходит по отпусканию и кончится ничем"
            }));
        }

        [TestCase(ActionTriggerPhase.Windup, "отпускание не может вернуть действие в замах: его заменяет заряд")]
        [TestCase(ActionTriggerPhase.Finish, "отпускание переводит в фазу Finish, которой у действия нет")]
        public void ReleasePhaseValidationKeepsTheExactUnavailablePhaseError(ActionTriggerPhase phase, string expected)
        {
            _action.WithFinishTicks(0)
                .WithHoldRules(Charge())
                .WithReleaseRules(new GoToPhaseReleaseRuleData(phase));

            Validate();

            Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": " + expected }));
        }

        [Test]
        public void UndefinedReleasePhaseKeepsTheTimelineFinishFallback()
        {
            const ActionTriggerPhase UNDEFINED_PHASE = (ActionTriggerPhase)250;
            _action.WithHoldRules(Charge()).WithReleaseRules(new GoToPhaseReleaseRuleData(UNDEFINED_PHASE));

            Validate();

            Assert.That(_errors, Is.Empty);
            Assert.That(ActionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase phase), Is.True);
            Assert.That(phase, Is.EqualTo(UNDEFINED_PHASE));
        }

        [TestCase(typeof(ChargeHoldRuleData))]
        [TestCase(typeof(GoToPhaseReleaseRuleData))]
        [TestCase(typeof(CancelBelowChargeReleaseRuleData))]
        public void EveryAuthoredRuleFieldChangesTheWholeCatalogHash(Type dataType)
        {
            ulong original = CatalogHash(CreateRule(dataType));
            object[] changes = dataType == typeof(ChargeHoldRuleData)
                ? new object[]
                {
                    new ChargeHoldRuleData(MIN_CHARGE + 1, MAX_CHARGE, MOVEMENT_SHARE),
                    new ChargeHoldRuleData(MIN_CHARGE, MAX_CHARGE + 1, MOVEMENT_SHARE),
                    new ChargeHoldRuleData(MIN_CHARGE, MAX_CHARGE, OTHER_MOVEMENT_SHARE)
                }
                : dataType == typeof(GoToPhaseReleaseRuleData)
                    ? new object[] { new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active) }
                    : new object[] { new CancelBelowChargeReleaseRuleData(MIN_CHARGE + 1) };
            HashSet<ulong> hashes = new HashSet<ulong> { original };

            foreach (object change in changes)
                Assert.That(hashes.Add(CatalogHash(change)), Is.True, dataType.Name);
        }

        [Test]
        public void RuleListHashKeepsOrderAndDistinguishesAListEntryFromNoEntry()
        {
            _action.WithHoldRules(Charge(), new ContinueComboHoldRuleData())
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active), new CancelBelowChargeReleaseRuleData(MIN_CHARGE));
            ulong original = CurrentCatalogHash();
            _action.WithHoldRules(new ContinueComboHoldRuleData(), Charge());
            Assert.That(CurrentCatalogHash(), Is.Not.EqualTo(original));
            _action.WithHoldRules(Charge(), new ContinueComboHoldRuleData())
                .WithReleaseRules(new CancelBelowChargeReleaseRuleData(MIN_CHARGE), new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));
            Assert.That(CurrentCatalogHash(), Is.Not.EqualTo(original));

            CombatContentHashWriter empty = new CombatContentHashWriter();
            empty.AddInt(0);
            Assert.That(RuleListHash(InputFamily.Release, null), Is.EqualTo(UNKNOWN_LIST_HASH));
            Assert.That(UNKNOWN_LIST_HASH, Is.Not.EqualTo(empty.Hash));
        }

        [TestCase(InputFamily.Press)]
        [TestCase(InputFamily.Hold)]
        [TestCase(InputFamily.Release)]
        public void MissingAndUnknownRulesKeepTheUnknownListPayload(InputFamily family)
        {
            object unknown = family == InputFamily.Press
                ? (object)new UnknownPressRule()
                : family == InputFamily.Hold ? (object)new UnknownHoldRule() : new UnknownReleaseRule();

            Assert.That(RuleListHash(family, null), Is.EqualTo(UNKNOWN_LIST_HASH));
            Assert.That(RuleListHash(family, unknown), Is.EqualTo(UNKNOWN_LIST_HASH));
        }

        private bool FindModule(Type dataType, out ActionInputRuleModule module)
        {
            if (ActionInputRuleModules.Default.TryGetPress(dataType, out ActionPressRuleModule press))
            {
                module = press;

                return true;
            }

            if (ActionInputRuleModules.Default.TryGetHold(dataType, out ActionHoldRuleModule hold))
            {
                module = hold;

                return true;
            }

            bool found = ActionInputRuleModules.Default.TryGetRelease(dataType, out ActionReleaseRuleModule release);
            module = release;

            return found;
        }

        private object CreateRule(Type dataType)
        {
            if (dataType == typeof(StartActionPressRuleData))
                return new StartActionPressRuleData();

            if (dataType == typeof(ChargeHoldRuleData))
                return Charge();

            if (dataType == typeof(ContinueComboHoldRuleData))
                return new ContinueComboHoldRuleData();

            if (dataType == typeof(GoToPhaseReleaseRuleData))
                return new GoToPhaseReleaseRuleData(ActionTriggerPhase.Recovery);

            return new CancelBelowChargeReleaseRuleData(MIN_CHARGE);
        }

        private ulong RuleListHash(InputFamily family, object rule)
        {
            string methodName;
            object rules;

            switch (family)
            {
                case InputFamily.Press:
                    methodName = "AddPressRules";
                    rules = new ActionPressRuleData[] { rule as ActionPressRuleData };
                    break;
                case InputFamily.Hold:
                    methodName = "AddHoldRules";
                    rules = new ActionHoldRuleData[] { rule as ActionHoldRuleData };
                    break;
                default:
                    methodName = "AddReleaseRules";
                    rules = new ActionReleaseRuleData[] { rule as ActionReleaseRuleData };
                    break;
            }

            MethodInfo method = typeof(CombatContentHash).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(method, Is.Not.Null);
            CombatContentHashWriter writer = new CombatContentHashWriter();
            method.Invoke(null, new[] { writer, rules });

            return writer.Hash;
        }

        private ulong CatalogHash(object rule)
        {
            _action.WithPressRules().WithHoldRules().WithReleaseRules();

            switch (rule)
            {
                case ActionPressRuleData press:
                    _action.WithPressRules(press);
                    break;
                case ActionHoldRuleData hold:
                    _action.WithHoldRules(hold);
                    break;
                case ActionReleaseRuleData release:
                    _action.WithReleaseRules(release);
                    break;
            }

            return CurrentCatalogHash();
        }

        private ulong CurrentCatalogHash()
        {
            return CombatContentHash.Compute(new CombatCatalogData().WithActions(_action), CombatAimParams.Default);
        }

        private ChargeHoldRuleData Charge()
        {
            return new ChargeHoldRuleData(MIN_CHARGE, MAX_CHARGE, MOVEMENT_SHARE);
        }

        private void Validate()
        {
            ActionInputRulesValidator.Validate(_action, OWNER, _errors);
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

        public enum InputFamily
        {
            Press,
            Hold,
            Release
        }

        [Serializable]
        private sealed class UnknownPressRule : ActionPressRuleData
        {
        }

        [Serializable]
        private sealed class UnknownHoldRule : ActionHoldRuleData
        {
        }

        [Serializable]
        private sealed class UnknownReleaseRule : ActionReleaseRuleData
        {
        }

        private sealed class TestPressModule : ActionPressRuleModule<UnknownPressRule>
        {
            private readonly byte _hashTag;

            public TestPressModule(byte hashTag)
            {
                _hashTag = hashTag;
            }

            public override byte HashTag => _hashTag;

            protected override void Validate(UnknownPressRule rule, CombatActionDefinition action, int index, string owner, List<string> errors)
            {
            }

            protected override void WriteFields(CombatContentHashWriter writer, UnknownPressRule rule)
            {
            }
        }

        private sealed class TestHoldModule : ActionHoldRuleModule<UnknownHoldRule>
        {
            private readonly byte _hashTag;

            public TestHoldModule(byte hashTag)
            {
                _hashTag = hashTag;
            }

            public override byte HashTag => _hashTag;

            protected override void Validate(UnknownHoldRule rule, CombatActionDefinition action, int index, string owner, List<string> errors)
            {
            }

            protected override void WriteFields(CombatContentHashWriter writer, UnknownHoldRule rule)
            {
            }
        }
    }
}
