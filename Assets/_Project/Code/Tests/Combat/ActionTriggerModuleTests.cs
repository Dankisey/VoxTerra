using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionTriggerModuleTests
    {
        private const ulong BASELINE_HASH = 7001264534949003181UL;
        private const ulong UNKNOWN_HASH = 12638153115695167455UL;
        private const ushort ACTION_ID = 501;
        private const ushort PROJECTILE_ID = 502;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 4;
        private const int RECOVERY_TICKS = 5;
        private const int FINISH_TICKS = 2;
        private const int DELAY_TICKS = 1;
        private const int GOLDEN_DELAY = 2;
        private const float HEAL = 1f;
        private const uint ACTION_START = 10u;
        private const uint PHASE_START = ACTION_START + WINDUP_TICKS;
        private const uint RELEASE_TICK = 30u;
        private const byte UNKNOWN_VALUE = 250;
        private const string OWNER = "Test action";
        private const string INSTRUCTION_OWNER = OWNER + ", инструкция 0: ";

        private readonly HashSet<CombatDefinition> _owned = new HashSet<CombatDefinition>();
        private readonly List<string> _errors = new List<string>();
        private CombatActionDefinition _action;
        private CombatCatalogKnownIds _known;
        private MethodInfo _writeTrigger;

        [SetUp]
        public void SetUp()
        {
            _action = Own(CombatActionDefinition.Create(ACTION_ID, Instruction(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS))))
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS)
                .WithFinishTicks(FINISH_TICKS);
            _known = new CombatCatalogKnownIds(
                new Dictionary<ushort, CombatDefinition>(),
                new Dictionary<ushort, CombatDefinition>(),
                new Dictionary<ushort, CombatDefinition>(),
                new Dictionary<ushort, CombatDefinition>(),
                new Dictionary<ushort, CombatDefinition>(),
                new Dictionary<ushort, CombatDefinition>(),
                new Dictionary<ushort, CombatDefinition> { { ACTION_ID, _action } }
            );
            _writeTrigger = typeof(CombatContentHash).GetMethod("AddTrigger", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(_writeTrigger, Is.Not.Null);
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

        [TestCase(typeof(PhaseDelayActionTriggerData), 1, 7012274319879660367UL)]
        [TestCase(typeof(WholePhaseActionTriggerData), 2, 592599417076398501UL)]
        [TestCase(typeof(EventActionTriggerData), 3, 591641742448415945UL)]
        public void TriggerPayload_KeepsTheRecordedTagFieldsAndRoutingMetadata(Type dataType, int expectedTag, ulong expected)
        {
            ActionTriggerData trigger = CreateTrigger(dataType);

            Assert.That(PayloadHash(trigger), Is.EqualTo(expected));
            Assert.That(ActionTriggerModules.Default.TryGet(dataType, out ActionTriggerModule module), Is.True);
            Assert.That(module.DataType, Is.EqualTo(dataType));
            Assert.That(module.HashTag, Is.EqualTo(expectedTag));
            CombatContentHashWriter writer = new CombatContentHashWriter();
            writer.AddByte(module.HashTag);
            module.WriteFields(writer, trigger);
            Assert.That(writer.Hash, Is.EqualTo(expected));

            bool isRepeating = dataType == typeof(WholePhaseActionTriggerData);
            bool isEvent = dataType == typeof(EventActionTriggerData);
            Assert.That(module.IsRepeating, Is.EqualTo(isRepeating));
            Assert.That(ActionTriggerClock.IsRepeating(trigger), Is.EqualTo(isRepeating));
            Assert.That(module.TryGetEventOf(trigger, out ActionEvent moduleEvent), Is.EqualTo(isEvent));
            Assert.That(ActionTriggerClock.TryGetEventOf(trigger, out ActionEvent clockEvent), Is.EqualTo(isEvent));
            Assert.That(moduleEvent, Is.EqualTo(isEvent ? ActionEvent.HitTarget : ActionEvent.Landed));
            Assert.That(clockEvent, Is.EqualTo(moduleEvent));
        }

        /// <remarks>Поиск типов нужен только тесту: новые данные требуют явной регистрации поддержки.</remarks>
        [Test]
        public void EveryConcreteTriggerInShared_HasOneModuleAndAUniqueNonzeroTag()
        {
            Type triggerBase = typeof(ActionTriggerData);
            HashSet<byte> tags = new HashSet<byte>();

            foreach (Type dataType in triggerBase.Assembly.GetTypes())
            {
                bool isTrigger = dataType.IsAbstract == false && triggerBase.IsAssignableFrom(dataType);

                if (isTrigger == false)
                    continue;

                Assert.That(ActionTriggerModules.Default.TryGet(dataType, out ActionTriggerModule module), Is.True, dataType.FullName);
                Assert.That(module.DataType, Is.EqualTo(dataType));
                Assert.That(module.HashTag, Is.Not.Zero, dataType.FullName);
                Assert.That(tags.Add(module.HashTag), Is.True, dataType.FullName);
            }
        }

        [Test]
        public void Registry_RejectsMissingModulesDuplicateTypesAndInvalidTags()
        {
            Assert.Throws<ArgumentNullException>(() => new ActionTriggerModules((ActionTriggerModule[])null));
            Assert.Throws<ArgumentException>(() => new ActionTriggerModules(new ActionTriggerModule[] { null }));
            Assert.Throws<ArgumentException>(() => new ActionTriggerModules(new PhaseDelayTriggerModule(), new PhaseDelayTriggerModule()));
            Assert.Throws<ArgumentException>(() => new ActionTriggerModules(
                new TestModule<UnknownTrigger>(1),
                new TestModule<OtherUnknownTrigger>(1)
            ));
            Assert.Throws<ArgumentException>(() => new ActionTriggerModules(new TestModule<UnknownTrigger>(0)));
        }

        [Test]
        public void Registry_DoesNotProvideFallbackForUnknownOrAbstractTriggerTypes()
        {
            Assert.That(ActionTriggerModules.Default.TryGet(typeof(UnknownTrigger), out _), Is.False);
            Assert.That(ActionTriggerModules.Default.TryGet(typeof(ActionTriggerData), out _), Is.False);
        }

        [Test]
        public void ChangingEachTriggerFieldChangesTheWholeCatalogHash()
        {
            ulong delayed = CatalogHash(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS));
            Assert.That(CatalogHash(new PhaseDelayActionTriggerData(ActionTriggerPhase.Recovery, DELAY_TICKS)), Is.Not.EqualTo(delayed));
            Assert.That(CatalogHash(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, GOLDEN_DELAY)), Is.Not.EqualTo(delayed));
            ulong whole = CatalogHash(new WholePhaseActionTriggerData(ActionTriggerPhase.Active));
            Assert.That(CatalogHash(new WholePhaseActionTriggerData(ActionTriggerPhase.Recovery)), Is.Not.EqualTo(whole));
            ulong landed = CatalogHash(new EventActionTriggerData(ActionEvent.Landed));
            Assert.That(CatalogHash(new EventActionTriggerData(ActionEvent.HitTarget)), Is.Not.EqualTo(landed));
        }

        [TestCase(ActionTriggerPhase.Windup, WINDUP_TICKS, 0u)]
        [TestCase(ActionTriggerPhase.Active, ACTIVE_TICKS, 3u)]
        [TestCase(ActionTriggerPhase.Recovery, RECOVERY_TICKS, 7u)]
        [TestCase(ActionTriggerPhase.Finish, FINISH_TICKS, 12u)]
        public void PhaseTriggers_ReportTheirPhaseCountAndFirstOffset(ActionTriggerPhase phase, int length, uint firstOffset)
        {
            ActionTriggerData delay = new PhaseDelayActionTriggerData(phase, DELAY_TICKS);
            ActionTriggerData whole = new WholePhaseActionTriggerData(phase);

            Assert.That(ActionTriggerClock.TryGetPhaseOf(delay, out ActionTriggerPhase delayPhase), Is.True);
            Assert.That(ActionTriggerClock.TryGetPhaseOf(whole, out ActionTriggerPhase wholePhase), Is.True);
            Assert.That(delayPhase, Is.EqualTo(phase));
            Assert.That(wholePhase, Is.EqualTo(phase));
            Assert.That(ActionTriggerClock.FiringCountOf(delay, _action), Is.EqualTo(1));
            Assert.That(ActionTriggerClock.FiringCountOf(whole, _action), Is.EqualTo(length));
            Assert.That(ActionTriggerClock.FirstFiringOffsetOf(delay, _action), Is.EqualTo(firstOffset + DELAY_TICKS));
            Assert.That(ActionTriggerClock.FirstFiringOffsetOf(whole, _action), Is.EqualTo(firstOffset));
        }

        [TestCase(NonClockTrigger.Event)]
        [TestCase(NonClockTrigger.Missing)]
        [TestCase(NonClockTrigger.Unknown)]
        public void NonClockTriggers_KeepTheActiveFallbackAndNeverFireByTime(NonClockTrigger kind)
        {
            ActionTriggerData trigger = kind == NonClockTrigger.Event
                ? (ActionTriggerData)new EventActionTriggerData(ActionEvent.HitTarget)
                : kind == NonClockTrigger.Unknown ? new UnknownTrigger() : null;

            Assert.That(ActionTriggerClock.TryGetPhaseOf(trigger, out ActionTriggerPhase phase), Is.False);
            Assert.That(phase, Is.EqualTo(ActionTriggerPhase.Active));
            Assert.That(ActionTriggerClock.FiringCountOf(trigger, _action), Is.Zero);
            Assert.That(ActionTriggerClock.FirstFiringOffsetOf(trigger, _action), Is.Zero);
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START), Is.False);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, ACTION_START, PHASE_START), Is.False);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, OrdinaryState(), PHASE_START), Is.False);
            Assert.That(ActionTriggerClock.IsRepeating(trigger), Is.False);
            Assert.That(ActionTriggerClock.TryGetEventOf(trigger, out ActionEvent actionEvent), Is.EqualTo(kind == NonClockTrigger.Event));
            Assert.That(actionEvent, Is.EqualTo(kind == NonClockTrigger.Event ? ActionEvent.HitTarget : ActionEvent.Landed));

            if (kind != NonClockTrigger.Event)
                Assert.That(PayloadHash(trigger), Is.EqualTo(UNKNOWN_HASH));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PhaseFiring_IncludesTheStartAndExcludesTheEndWithoutMovingADelayedFiring(bool isWhole)
        {
            ActionTriggerData trigger = isWhole
                ? (ActionTriggerData)new WholePhaseActionTriggerData(ActionTriggerPhase.Active)
                : new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);

            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START - 1u), Is.False);
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START), Is.EqualTo(isWhole));
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START + DELAY_TICKS), Is.True);
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START + ACTIVE_TICKS - 1u), Is.EqualTo(isWhole));
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START + ACTIVE_TICKS), Is.False);
        }

        [TestCase(-1)]
        [TestCase(ACTIVE_TICKS)]
        [TestCase(ACTIVE_TICKS + 1)]
        public void NegativeAndOutsideDelaysHaveNoFirings(int delay)
        {
            PhaseDelayActionTriggerData trigger = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, delay);

            Assert.That(ActionTriggerClock.IsInsideItsPhase(trigger, _action), Is.False);
            Assert.That(ActionTriggerClock.FiringCountOf(trigger, _action), Is.Zero);
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, unchecked(PHASE_START + (uint)delay)), Is.False);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void MissingOrNegativeAuthoredPhasesNeverFireDespiteTheTimelineMinimumLength(int activeTicks)
        {
            _action.WithActiveTicks(activeTicks).WithFinishTicks(0);
            ActionTriggerData[] triggers =
            {
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0),
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Finish, 0),
                new WholePhaseActionTriggerData(ActionTriggerPhase.Finish)
            };

            foreach (ActionTriggerData trigger in triggers)
            {
                Assert.That(ActionTriggerClock.FiringCountOf(trigger, _action), Is.Zero);
                Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(trigger, _action, PHASE_START, PHASE_START), Is.False);
            }
        }

        [Test]
        public void FirstOffsetOfInvalidNegativeDelaysKeepsUncheckedUnsignedArithmetic()
        {
            const int NEGATIVE_DELAY = -1;

            Assert.That(ActionTriggerClock.FirstFiringOffsetOf(new PhaseDelayActionTriggerData(ActionTriggerPhase.Windup, NEGATIVE_DELAY), _action), Is.EqualTo(uint.MaxValue));
            Assert.That(ActionTriggerClock.FirstFiringOffsetOf(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, NEGATIVE_DELAY), _action), Is.EqualTo(2u));
        }

        [Test]
        public void TickWrapKeepsDelayedEqualityAndTheEmptyWrappedWholePhaseRange()
        {
            PhaseDelayActionTriggerData delay = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);
            WholePhaseActionTriggerData whole = new WholePhaseActionTriggerData(ActionTriggerPhase.Active);

            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(delay, _action, uint.MaxValue, 0u), Is.True);
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(whole, _action, uint.MaxValue, uint.MaxValue), Is.False);
            Assert.That(ActionTriggerClock.FiresInPhaseStartedAt(whole, _action, uint.MaxValue, 0u), Is.False);
        }

        [Test]
        public void OrdinaryActionStateAndStartTickOverloadsAgreeOnTheFiringTick()
        {
            PhaseDelayActionTriggerData trigger = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);
            uint firingTick = PHASE_START + DELAY_TICKS;
            CombatActionState state = OrdinaryState();

            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, ACTION_START, firingTick), Is.True);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, state, firingTick), Is.True);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, ACTION_START, firingTick - 1u), Is.False);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, state, firingTick + 1u), Is.False);
        }

        [Test]
        public void ChargedActionStateStartsItsTriggerAtReleaseWhileTheStartTickOverloadUsesAuthoredPhases()
        {
            MakeCharged();
            PhaseDelayActionTriggerData trigger = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);
            CombatActionState state = OrdinaryState();
            state.PhaseIndex = (byte)CombatActionPhase.Draw;

            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, state, PHASE_START + DELAY_TICKS), Is.False);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, ACTION_START, PHASE_START + DELAY_TICKS), Is.True);

            state.PhaseIndex = (byte)CombatActionPhase.Release;
            state.ReleasedAtTick = RELEASE_TICK;

            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, state, RELEASE_TICK + DELAY_TICKS), Is.True);
            Assert.That(ActionTriggerClock.FiresAt(trigger, _action, ACTION_START, RELEASE_TICK + DELAY_TICKS), Is.False);
            Assert.That(ActionTriggerClock.FiresAt(new WholePhaseActionTriggerData(ActionTriggerPhase.Windup), _action, state, ACTION_START), Is.False);

            _action.WithActiveTicks(1);
            Assert.That(ActionTriggerClock.FiresAt(new PhaseDelayActionTriggerData(ActionTriggerPhase.Recovery, 0), _action, state, RELEASE_TICK + 2u), Is.True);
            Assert.That(ActionTriggerClock.FiresAt(new PhaseDelayActionTriggerData(ActionTriggerPhase.Recovery, 0), _action, state, RELEASE_TICK + 1u), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UndefinedPhaseKeepsTheTimelineFinishFallbackWithoutNewValidation(bool isWhole)
        {
            ActionTriggerPhase phase = (ActionTriggerPhase)UNKNOWN_VALUE;
            ActionTriggerData trigger = isWhole
                ? (ActionTriggerData)new WholePhaseActionTriggerData(phase)
                : new PhaseDelayActionTriggerData(phase, 0);
            uint finishOffset = WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS;

            Validate(trigger);

            Assert.That(_errors, Is.Empty, JoinErrors());
            Assert.That(ActionTriggerClock.TryGetPhaseOf(trigger, out ActionTriggerPhase actual), Is.True);
            Assert.That(actual, Is.EqualTo(phase));
            Assert.That(ActionTriggerClock.FirstFiringOffsetOf(trigger, _action), Is.EqualTo(finishOffset));
            Assert.That(ActionTriggerClock.FiringCountOf(trigger, _action), Is.EqualTo(isWhole ? FINISH_TICKS : 1));
        }

        [TestCase(InvalidTrigger.Missing, "триггер не задан или потерян")]
        [TestCase(InvalidTrigger.Unknown, "триггер неизвестного вида")]
        [TestCase(InvalidTrigger.NegativeDelay, "задержка выводит срабатывание за конец фазы Active")]
        [TestCase(InvalidTrigger.OutsideDelay, "задержка выводит срабатывание за конец фазы Active")]
        [TestCase(InvalidTrigger.MissingDelayPhase, "фазы Active у действия нет, срабатывать не в чем")]
        [TestCase(InvalidTrigger.MissingWholePhase, "фазы Finish у действия нет, срабатывать не в чем")]
        [TestCase(InvalidTrigger.UndefinedEvent, "событие 250 неизвестного вида")]
        public void TriggerValidation_KeepsTheExactFailure(InvalidTrigger kind, string expected)
        {
            ActionTriggerData trigger;

            switch (kind)
            {
                case InvalidTrigger.Missing:
                    trigger = null;
                    break;
                case InvalidTrigger.Unknown:
                    trigger = new UnknownTrigger();
                    break;
                case InvalidTrigger.NegativeDelay:
                    trigger = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, -1);
                    break;
                case InvalidTrigger.OutsideDelay:
                    trigger = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, ACTIVE_TICKS);
                    break;
                case InvalidTrigger.MissingDelayPhase:
                    _action.WithActiveTicks(0);
                    trigger = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0);
                    break;
                case InvalidTrigger.MissingWholePhase:
                    _action.WithFinishTicks(0);
                    trigger = new WholePhaseActionTriggerData(ActionTriggerPhase.Finish);
                    break;
                default:
                    trigger = new EventActionTriggerData((ActionEvent)UNKNOWN_VALUE);
                    break;
            }

            Validate(trigger);

            Assert.That(_errors, Is.EqualTo(new[] { INSTRUCTION_OWNER + expected }));
        }

        [Test]
        public void ChargedAction_RejectsAnInstructionInThePhaseBeforeRelease()
        {
            MakeCharged();

            Validate(new WholePhaseActionTriggerData(ActionTriggerPhase.Windup));

            Assert.That(_errors, Is.EqualTo(new[] { INSTRUCTION_OWNER + "фаза Windup лежит до отпускания, у действия с зарядом её нет" }));
        }

        [Test]
        public void EventInstruction_RejectsAnOtherwiseValidProjectileBecauseTheOwnerCannotPredictItsTime()
        {
            ProjectileDefinition projectile = Own(ProjectileDefinition.Create(PROJECTILE_ID, HEAL, 0f, HEAL));
            _known.Projectiles.Add(PROJECTILE_ID, projectile);
            _action.WithInstructions(new ActionInstructionData(
                new EventActionTriggerData(ActionEvent.Landed),
                new SelfCombatTargetingData(),
                new SpawnProjectileCombatEffectData(projectile)
            ));

            CombatActionValidator.Validate(_action, OWNER, _known, _errors);

            Assert.That(_errors, Is.EqualTo(new[] { INSTRUCTION_OWNER + "снаряд по событию владелец не предскажет — он не знает, в какой тик событие случится" }));
        }

        [Test]
        public void TriggerClock_AllocatesNoManagedMemoryOnItsWarmedHotPath()
        {
            const int WARMUP_CALLS = 64;
            const int MEASURED_CALLS = 256;
            const int EXPECTED_PER_CALL = ACTIVE_TICKS + 3;
            PhaseDelayActionTriggerData delay = new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, DELAY_TICKS);
            WholePhaseActionTriggerData whole = new WholePhaseActionTriggerData(ActionTriggerPhase.Active);
            CombatActionState state = OrdinaryState();

            for (int call = 0; call < WARMUP_CALLS; call++)
                ReadHotClock(delay, whole, state);

            int total = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();

            for (int call = 0; call < MEASURED_CALLS; call++)
                total += ReadHotClock(delay, whole, state);

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(total, Is.EqualTo(MEASURED_CALLS * EXPECTED_PER_CALL));
            Assert.That(allocated, Is.Zero);
        }

        private int ReadHotClock(ActionTriggerData delay, ActionTriggerData whole, CombatActionState state)
        {
            uint firingTick = PHASE_START + DELAY_TICKS;
            int total = ActionTriggerClock.FiringCountOf(whole, _action);
            total += ActionTriggerClock.FiresAt(delay, _action, ACTION_START, firingTick) ? 1 : 0;
            total += ActionTriggerClock.FiresAt(delay, _action, state, firingTick) ? 1 : 0;
            total += ActionTriggerClock.FiresInPhaseStartedAt(delay, _action, PHASE_START, firingTick) ? 1 : 0;

            return total;
        }

        private void MakeCharged()
        {
            _action.WithHoldRules(new ChargeHoldRuleData())
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));
        }

        private CombatActionState OrdinaryState()
        {
            return new CombatActionState { ActionStartedAtTick = ACTION_START, PhaseIndex = (byte)CombatActionPhase.Active };
        }

        private ActionInstructionData Instruction(ActionTriggerData trigger)
        {
            return new ActionInstructionData(trigger, new SelfCombatTargetingData(), new HealCombatEffectData(HEAL));
        }

        private void Validate(ActionTriggerData trigger)
        {
            _action.WithInstructions(Instruction(trigger));
            CombatActionValidator.Validate(_action, OWNER, _known, _errors);
        }

        private ulong CatalogHash(ActionTriggerData trigger)
        {
            _action.WithInstructions(Instruction(trigger));
            CombatCatalogData data = new CombatCatalogData().WithActions(_action);

            return CombatContentHash.Compute(data, CombatAimParams.Default);
        }

        private ulong PayloadHash(ActionTriggerData trigger)
        {
            CombatContentHashWriter writer = new CombatContentHashWriter();
            _writeTrigger.Invoke(null, new object[] { writer, trigger });

            return writer.Hash;
        }

        private ActionTriggerData CreateTrigger(Type dataType)
        {
            if (dataType == typeof(PhaseDelayActionTriggerData))
                return new PhaseDelayActionTriggerData(ActionTriggerPhase.Recovery, GOLDEN_DELAY);

            if (dataType == typeof(WholePhaseActionTriggerData))
                return new WholePhaseActionTriggerData(ActionTriggerPhase.Active);

            return new EventActionTriggerData(ActionEvent.HitTarget);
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

        public enum NonClockTrigger
        {
            Event,
            Missing,
            Unknown
        }

        public enum InvalidTrigger
        {
            Missing,
            Unknown,
            NegativeDelay,
            OutsideDelay,
            MissingDelayPhase,
            MissingWholePhase,
            UndefinedEvent
        }

        [Serializable]
        private sealed class UnknownTrigger : ActionTriggerData
        {
        }

        [Serializable]
        private sealed class OtherUnknownTrigger : ActionTriggerData
        {
        }

        private sealed class TestModule<T> : ActionTriggerModule<T> where T : ActionTriggerData
        {
            private readonly byte _hashTag;

            public TestModule(byte hashTag)
            {
                _hashTag = hashTag;
            }

            public override byte HashTag => _hashTag;

            protected override void Validate(T trigger, CombatActionDefinition definition, string owner, List<string> errors)
            {
            }

            protected override void WriteFields(CombatContentHashWriter writer, T trigger)
            {
            }
        }
    }
}
