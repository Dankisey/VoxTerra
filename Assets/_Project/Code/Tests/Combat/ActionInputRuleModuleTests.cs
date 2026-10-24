using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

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

        private readonly CombatContentHash _contentHash;
        private readonly HashSet<CombatDefinition> _owned = new HashSet<CombatDefinition>();
        private readonly List<string> _errors = new List<string>();
        private CombatActionDefinition _action;
        private readonly ActionInputRuleModules _actionInputRuleModules;
        private readonly ActionInputRules _actionInputRules;
        private readonly ActionInputRulesValidator _actionInputRulesValidator;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly AllocationCounter _allocationCounter;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ActionInputRuleModuleTests()
        {
            _contentHash = new CombatContentHash(
                new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()),
                actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(),
                actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(),
                combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(),
                combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>()
            );
            _actionInputRuleModules = _testComposition.Get<ActionInputRuleModules>();
            _actionInputRules = _testComposition.Get<ActionInputRules>();
            _actionInputRulesValidator = _testComposition.Get<ActionInputRulesValidator>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _allocationCounter = _testComposition.Get<AllocationCounter>();
        }

        [SetUp]
        public void SetUp()
        {
            _action = Own(_combatActionDefinitionCreator.Create(ACTION_ID)).WithFinishTicks(FINISH_TICKS);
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
            CombatCatalogData baseline = _combatCatalogDefaults.CreateBaseline();
            Own(baseline.Abilities);
            Own(baseline.Actions);
            Own(baseline.Statuses);
            Own(baseline.Stats);
            Own(baseline.DamageTypes);
            Own(baseline.Weapons);
            Own(baseline.Projectiles);
            Own(baseline.Zones);
            Own(baseline.EffectSets);

            Assert.That(_contentHash.Compute(baseline, _combatAimParamsCreator.Create()), Is.EqualTo(BASELINE_HASH));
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
                    Assert.That(_actionInputRuleModules.TryGetPress(dataType, out _), Is.EqualTo(family == typeof(ActionPressRuleData)));
                    Assert.That(_actionInputRuleModules.TryGetHold(dataType, out _), Is.EqualTo(family == typeof(ActionHoldRuleData)));
                    Assert.That(_actionInputRuleModules.TryGetRelease(dataType, out _), Is.EqualTo(family == typeof(ActionReleaseRuleData)));
                }
            }

            Assert.That(FindModule(typeof(UnknownPressRule), out _), Is.False);
            Assert.That(FindModule(typeof(UnknownHoldRule), out _), Is.False);
            Assert.That(FindModule(typeof(UnknownReleaseRule), out _), Is.False);
        }

        [Test]
        public void Registry_RejectsMissingFamilyArraysAndMissingEntries()
        {
            Assert.Throws<ArgumentNullException>(() => new ActionInputRuleModules(null, Array.Empty<ActionHoldRuleModule>(), Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
            Assert.Throws<ArgumentNullException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), null, Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()));
            Assert.Throws<ArgumentNullException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), Array.Empty<ActionHoldRuleModule>(), null,
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(new ActionPressRuleModule[] { null }, Array.Empty<ActionHoldRuleModule>(), Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), new ActionHoldRuleModule[] { null }, Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(Array.Empty<ActionPressRuleModule>(), Array.Empty<ActionHoldRuleModule>(), new ActionReleaseRuleModule[] { null },
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
        }

        [Test]
        public void Registry_RejectsRepeatedTypesInEachFamily()
        {
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                new ActionPressRuleModule[] { new StartActionPressRuleModule(), new StartActionPressRuleModule() },
                Array.Empty<ActionHoldRuleModule>(),
                Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                Array.Empty<ActionPressRuleModule>(),
                new ActionHoldRuleModule[] { new ChargeHoldRuleModule(), new ChargeHoldRuleModule() },
                Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                Array.Empty<ActionPressRuleModule>(),
                Array.Empty<ActionHoldRuleModule>(),
                new ActionReleaseRuleModule[] { new GoToPhaseReleaseRuleModule(combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()), new GoToPhaseReleaseRuleModule(combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()) },
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
        }

        [Test]
        public void Registry_RejectsZeroTagsAndSharedTagsAcrossFamilies()
        {
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                new ActionPressRuleModule[] { new TestPressModule(0) },
                Array.Empty<ActionHoldRuleModule>(),
                Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
                ));
            Assert.Throws<ArgumentException>(() => new ActionInputRuleModules(
                new ActionPressRuleModule[] { new TestPressModule(1) },
                new ActionHoldRuleModule[] { new TestHoldModule(1) },
                Array.Empty<ActionReleaseRuleModule>(),
                    combatActionPhaseReaderDependency: _testComposition.Get<CombatActionPhaseReader>()
            ));
        }

        [Test]
        public void MissingAndUnknownRulesAreIgnoredAtRuntimeAndReportErrorsInFamilyOrder()
        {
            _action.WithPressRules(new ActionPressRuleData[] { null, new UnknownPressRule() })
                .WithHoldRules(new ActionHoldRuleData[] { null, new UnknownHoldRule() })
                .WithReleaseRules(new ActionReleaseRuleData[] { null, new UnknownReleaseRule() });

            Assert.That(_actionInputRules.StartsOnPress(_action), Is.False);
            Assert.That(_actionInputRules.ChargeOf(_action), Is.Null);
            Assert.That(_actionInputRules.IsCharged(_action), Is.False);
            Assert.That(_actionInputRules.ContinuesComboOnHold(_action), Is.False);
            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, 0u), Is.False);
            Assert.That(_actionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase phase), Is.False);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Active));

            Validate();

            Assert.That(_errors, Is.EqualTo(new[]
            {
                OWNER + ": press rule 0 is missing",
                OWNER + ": press rule 1 has an unknown kind",
                OWNER + ": hold rule 0 is missing",
                OWNER + ": hold rule 1 has an unknown kind",
                OWNER + ": release rules never run on an action without charge",
                OWNER + ": release rule 0 is missing",
                OWNER + ": release rule 1 has an unknown kind"
            }));
        }

        [Test]
        public void NullDefinitionKeepsTheSafeConsumerFallbacks()
        {
            Assert.That(_actionInputRules.StartsOnPress(null), Is.False);
            Assert.That(_actionInputRules.ChargeOf(null), Is.Null);
            Assert.That(_actionInputRules.IsCharged(null), Is.False);
            Assert.That(_actionInputRules.ContinuesComboOnHold(null), Is.False);
            Assert.That(_actionInputRules.IsCancelledOnRelease(null, MAX_CHARGE), Is.True);
            Assert.That(_actionInputRules.TryGetReleasePhase(null, out ActionTriggerPhase phase), Is.False);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Active));
        }

        [Test]
        public void RuntimeKeepsTheFirstChargeAndTheFirstReleasePhaseWhileValidationFindsDuplicateCharge()
        {
            ChargeHoldRuleData first = Charge();
            ChargeHoldRuleData second = new ChargeHoldRuleData(MIN_CHARGE + 1, MAX_CHARGE, OTHER_MOVEMENT_SHARE);
            _action.WithHoldRules(first, second)
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Recovery), new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));

            Assert.That(_actionInputRules.ChargeOf(_action), Is.SameAs(first));
            Assert.That(_actionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase phase), Is.True);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Recovery));

            Validate();

            Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": charge is defined more than once" }));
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

            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, MIN_CHARGE - 1u), Is.True);
            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, MIN_CHARGE), Is.False);
            Assert.That(_actionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase actual), Is.True);
            Assert.That(actual, Is.EqualTo(ActionTriggerPhase.Active));

            _action.WithReleaseRules(cancel, phase, new CancelBelowChargeReleaseRuleData(MAX_CHARGE));

            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, MIN_CHARGE), Is.True);
            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, MAX_CHARGE), Is.False);
        }

        [Test]
        public void InvalidNegativeCancelThresholdKeepsItsUnsignedRuntimeComparisonAndValidationError()
        {
            _action.WithHoldRules(Charge())
                .WithReleaseRules(new CancelBelowChargeReleaseRuleData(-1), new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));

            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, 0u), Is.True);
            Assert.That(_actionInputRules.IsCancelledOnRelease(_action, uint.MaxValue), Is.False);

            Validate();

            Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": charge cancel threshold cannot be negative" }));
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
                Assert.That(_errors, Is.EqualTo(new[] { OWNER + ": charge speed share is outside 0..1 in hold rule 0" }));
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
                OWNER + ": press rule 0 is missing",
                OWNER + ": invalid charge ticks in hold rule 0",
                OWNER + ": charge speed share is outside 0..1 in hold rule 0",
                OWNER + ": charge is defined more than once",
                OWNER + ": hold cannot both build charge and continue a combo",
                OWNER + ": release rule 0 is missing",
                OWNER + ": release rule 1 has an unknown kind",
                OWNER + ": charged action has no release transition and will do nothing"
            }));
        }

        [TestCase(ActionTriggerPhase.Windup, "release cannot return to windup; charge replaces it")]
        [TestCase(ActionTriggerPhase.Finish, "release switches to phase Finish, which the action does not have")]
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
            Assert.That(_actionInputRules.TryGetReleasePhase(_action, out ActionTriggerPhase phase), Is.True);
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

        [Test]
        public void InputRuleAnswers_AllocateNoManagedMemoryOnTheirWarmedHotPath()
        {
            const int WARMUP_CALLS = 64;
            const int MEASURED_CALLS = 256;
            const int EXPECTED_PER_CALL = 5;
            _action.WithPressRules(new StartActionPressRuleData())
                .WithHoldRules(new ContinueComboHoldRuleData(), Charge())
                .WithReleaseRules(new CancelBelowChargeReleaseRuleData(MIN_CHARGE), new GoToPhaseReleaseRuleData(ActionTriggerPhase.Recovery));

            for (int call = 0; call < WARMUP_CALLS; call++)
                ReadEveryInputRuleAnswer();

            int total = 0;
            int allocations = _allocationCounter.Count(() => total += ReadEveryInputRuleAnswer(), MEASURED_CALLS);

            Assert.That(total, Is.EqualTo(MEASURED_CALLS * EXPECTED_PER_CALL));
            Assert.That(allocations, Is.Zero, "Allocations made by " + MEASURED_CALLS + " calls");
        }

        private int ReadEveryInputRuleAnswer()
        {
            uint fullCharge = MAX_CHARGE;
            int total = _actionInputRules.StartsOnPress(_action) ? 1 : 0;
            total += _actionInputRules.ChargeOf(_action) != null ? 1 : 0;
            total += _actionInputRules.ContinuesComboOnHold(_action) ? 1 : 0;
            total += _actionInputRules.IsCancelledOnRelease(_action, fullCharge) ? 0 : 1;
            total += _actionInputRules.TryGetReleasePhase(_action, out _) ? 1 : 0;

            return total;
        }

        private bool FindModule(Type dataType, out ActionInputRuleModule module)
        {
            if (_actionInputRuleModules.TryGetPress(dataType, out ActionPressRuleModule press))
            {
                module = press;

                return true;
            }

            if (_actionInputRuleModules.TryGetHold(dataType, out ActionHoldRuleModule hold))
            {
                module = hold;

                return true;
            }

            bool found = _actionInputRuleModules.TryGetRelease(dataType, out ActionReleaseRuleModule release);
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

            MethodInfo method = typeof(CombatContentHash).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(method, Is.Not.Null);
            CombatContentHashWriter writer = new CombatContentHashWriter();
            method.Invoke(_contentHash, new[] { writer, rules });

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
            return _contentHash.Compute(new CombatCatalogData().WithActions(_action), _combatAimParamsCreator.Create());
        }

        private ChargeHoldRuleData Charge()
        {
            return new ChargeHoldRuleData(MIN_CHARGE, MAX_CHARGE, MOVEMENT_SHARE);
        }

        private void Validate()
        {
            _actionInputRulesValidator.Validate(_action, OWNER, _errors);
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
