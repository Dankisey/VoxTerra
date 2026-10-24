using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class MeleeFeatureTests
    {
        private const uint ATTACK_STARTED_AT_TICK = 10u;
        private const uint SWING_STARTED_AT_TICK = 3u;

        private const uint ARRIVAL_DELAY_TICKS = 2u;
        private const uint STRIKE_TICK = 9u;
        private const uint SWING_INSTANCE_ID = 4u;
        private const ushort SWING_REQUEST_ID = 7;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 1.6875f;
        private const float FULL_HEALTH = 100f;
        private const ushort SHORT_SMOKE_STATUS_ID = 100;
        private const ushort LONG_SMOKE_STATUS_ID = 101;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;
        private const int SHORT_SMOKE_TICKS = 2;
        private const int LONG_SMOKE_TICKS = 100;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private StatusDefinition _shortSmoke;
        private StatusDefinition _longSmoke;

        private uint _firstActiveTick;
        private readonly ActionEventRecorder _actionEventRecorder;
        private readonly ActionEventRules _actionEventRules;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly ChargedShots _chargedShots;
        private readonly CombatActionSource _combatActionSource;
        private readonly CombatActionTimeline _combatActionTimeline;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly StatusApplier _statusApplier;
        private readonly StrikeVolumeFinder _strikeVolumeFinder;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly WindupTracking _windupTracking;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MeleeFeatureTests()
        {
            _actionEventRecorder = _testComposition.Get<ActionEventRecorder>();
            _actionEventRules = _testComposition.Get<ActionEventRules>();
            _actionStepTiming = _testComposition.Get<ActionStepTiming>();
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _aimedTargetRules = _testComposition.Get<AimedTargetRules>();
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _chargedShots = _testComposition.Get<ChargedShots>();
            _combatActionSource = _testComposition.Get<CombatActionSource>();
            _combatActionTimeline = _testComposition.Get<CombatActionTimeline>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatPoseGeometry = _testComposition.Get<CombatPoseGeometry>();
            _combatPoseReader = _testComposition.Get<CombatPoseReader>();
            _combatTargetingModules = _testComposition.Get<CombatTargetingModules>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _lookDirection = _testComposition.Get<LookDirection>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _strikeVolumeFinder = _testComposition.Get<StrikeVolumeFinder>();
            _teamRelation = _testComposition.Get<TeamRelation>();
            _voxelRaycast = _testComposition.Get<VoxelRaycast>();
            _windupTracking = _testComposition.Get<WindupTracking>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _catalog.ApplyDefinitionsForAuthoring(WithSmokeOfTestLengths(_catalog.Definitions));
            _firstActiveTick = ActiveStartOf(ATTACK_STARTED_AT_TICK);
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(), _catalog,
                    actionEventRecorderDependency: _actionEventRecorder,
                    actionEventRulesDependency: _actionEventRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    aimedTargetRulesDependency: _aimedTargetRules,
                    chargedShotsDependency: _chargedShots,
                    combatActionSourceDependency: _combatActionSource,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatEffectEmitterDependency: _combatEffectEmitter,
                    combatHitQueryDependency: _combatHitQuery,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    combatPoseGeometryDependency: _combatPoseGeometry,
                    combatPoseReaderDependency: _combatPoseReader,
                    combatTargetingModulesDependency: _combatTargetingModules,
                    livingEntityFinderDependency: _livingEntityFinder,
                    lookDirectionDependency: _lookDirection,
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _voxelRaycast,
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    )
                ));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Execute_CleavesTargetsInNetworkIdOrderAndHitsEachOnlyOnce()
        {
            CreateAttacker(10u, 1u);
            CreateTarget(3u, new float3(0f, 1f, 0.65f));
            CreateTarget(2u, new float3(0.2f, 1f, 0.7f));

            Execute(_firstActiveTick);

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(2));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(2u));
            Assert.That(requests[1].damageRequest.TargetNetworkId, Is.EqualTo(3u));

            Execute(_firstActiveTick + 1u);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(2));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ActionHitRecord).count, Is.EqualTo(2));
        }

        [Test]
        public void Execute_WallBlocksKatanaDamageRequest()
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog,
                    actionEventRecorderDependency: _actionEventRecorder,
                    actionEventRulesDependency: _actionEventRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    aimedTargetRulesDependency: _aimedTargetRules,
                    chargedShotsDependency: _chargedShots,
                    combatActionSourceDependency: _combatActionSource,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatEffectEmitterDependency: _combatEffectEmitter,
                    combatHitQueryDependency: _combatHitQuery,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    combatPoseGeometryDependency: _combatPoseGeometry,
                    combatPoseReaderDependency: _combatPoseReader,
                    combatTargetingModulesDependency: _combatTargetingModules,
                    livingEntityFinderDependency: _livingEntityFinder,
                    lookDirectionDependency: _lookDirection,
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _voxelRaycast,
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    )
                ));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();

            CreateAttacker(10u, 3u);
            CreateTarget(2u, new float3(0f, 1f, 1.1f));

            Execute(_firstActiveTick);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void Execute_HitsATargetOnALedgeFromItsFoot()
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog,
                    actionEventRecorderDependency: _actionEventRecorder,
                    actionEventRulesDependency: _actionEventRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    aimedTargetRulesDependency: _aimedTargetRules,
                    chargedShotsDependency: _chargedShots,
                    combatActionSourceDependency: _combatActionSource,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatEffectEmitterDependency: _combatEffectEmitter,
                    combatHitQueryDependency: _combatHitQuery,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    combatPoseGeometryDependency: _combatPoseGeometry,
                    combatPoseReaderDependency: _combatPoseReader,
                    combatTargetingModulesDependency: _combatTargetingModules,
                    livingEntityFinderDependency: _livingEntityFinder,
                    lookDirectionDependency: _lookDirection,
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _voxelRaycast,
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    )
                ));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();

            GameEntity attacker = CreateAttacker(10u, 3u);
            attacker.ReplacePosition(new float3(0.5f, 1f, 0.9f));
            CreateTarget(2u, new float3(0.5f, 2f, 1.6f));

            Execute(_firstActiveTick);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void Execute_HitsTheTargetWhereItStoodAtTheStrikeTick()
        {
            uint claimedTick = _firstActiveTick;
            uint serverTick = _firstActiveTick + ARRIVAL_DELAY_TICKS;

            CombatHistory history = new CombatHistory();
            history.BeginTick(claimedTick);
            history.Record(Pose(2u, new float3(0f, 1f, 0.7f), false));
            UseSystemsReadingHistory(history);

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddInput(CommandClaiming(claimedTick));
            GameEntity target = CreateTarget(2u, new float3(12f, 1f, 0f));

            Execute(serverTick);

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(target.networkId.Value));
            Assert.That(requests[0].isDamageHistoricalStateValidated, Is.True);
        }

        [Test]
        public void Execute_DoesNotHitTargetInvulnerableAtTheStrikeTick()
        {
            uint claimedTick = _firstActiveTick;
            uint serverTick = _firstActiveTick + ARRIVAL_DELAY_TICKS;

            CombatHistory history = new CombatHistory();
            history.BeginTick(claimedTick);
            history.Record(Pose(2u, new float3(0f, 1f, 0.7f), true));
            UseSystemsReadingHistory(history);

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddInput(CommandClaiming(claimedTick));
            CreateTarget(2u, new float3(0f, 1f, 0.7f));

            Execute(serverTick);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void KatanaStrike_LandingAfterSmokeEnded_Hits()
        {
            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity attacker = CreateSwingingAttacker(10u, new float3(0f, 1f, 0f));
            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));
            _statusApplier.Apply(target, _shortSmoke, target.networkId.Value, 1f, SWING_STARTED_AT_TICK);

            for (uint tick = SWING_STARTED_AT_TICK; tick < STRIKE_TICK; tick++)
                ExecuteSwingStep(attacker, tick, CombatActionPhase.Windup);

            ExecuteSwingStep(attacker, STRIKE_TICK, CombatActionPhase.Active);

            uint shownUntilTick = _combatInvulnerability.UntilTick(target, _catalog.Definitions);
            bool isShownAsInvulnerable = _combatInvulnerability.IsInvulnerableAt(shownUntilTick, STRIKE_TICK);

            Assert.That(isShownAsInvulnerable, Is.False);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void KatanaStrike_DodgeStartedDuringWindup_Protects()
        {
            const uint DODGE_STARTED_AT_TICK = SWING_STARTED_AT_TICK + 2u;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity attacker = CreateSwingingAttacker(10u, new float3(0f, 1f, 0f));
            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));

            for (uint tick = SWING_STARTED_AT_TICK; tick < STRIKE_TICK; tick++)
            {
                if (tick == DODGE_STARTED_AT_TICK)
                    StartDodge(target, tick);

                ClaimTick(target, tick);
                ExecuteSwingStep(attacker, tick, CombatActionPhase.Windup);
            }

            ClaimTick(target, STRIKE_TICK);
            ExecuteSwingStep(attacker, STRIKE_TICK, CombatActionPhase.Active);

            bool isDodgingAtStrike = _combatInvulnerability.IsInvulnerable(target, _catalog.Definitions, STRIKE_TICK);

            Assert.That(isDodgingAtStrike, Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void KatanaStrike_JudgedInThePastDuringDodgeFrames_IsStillBlocked()
        {
            const uint DODGE_STARTED_AT_TICK = 5u;
            const uint STRIKE_CLAIMED_TICK = 8u;
            const uint STRIKE_ARRIVES_AT_TICK = 15u;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));
            StartDodge(target, DODGE_STARTED_AT_TICK);

            for (uint tick = DODGE_STARTED_AT_TICK; tick < STRIKE_ARRIVES_AT_TICK; tick++)
            {
                ClaimTick(target, tick);
                Execute(tick);
            }

            GameEntity attacker = CreateSwingingAttacker(10u, new float3(0f, 1f, 0f));
            attacker.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = STRIKE_CLAIMED_TICK,
                    PhaseEndsAtTick = STRIKE_CLAIMED_TICK + 1u,
                    ActionStartedAtTick = StartedAtTickFor(STRIKE_CLAIMED_TICK),
                    ActionInstanceId = SWING_INSTANCE_ID,
                    ClaimedTick = STRIKE_CLAIMED_TICK,
                    RequestId = SWING_REQUEST_ID
                }
            );
            attacker.ReplaceInput(CommandClaiming(STRIKE_CLAIMED_TICK));
            ClaimTick(target, STRIKE_ARRIVES_AT_TICK);
            Execute(STRIKE_ARRIVES_AT_TICK);

            bool isInvulnerableNow = _combatInvulnerability.IsInvulnerable(target, _catalog.Definitions, STRIKE_ARRIVES_AT_TICK);

            Assert.That(isInvulnerableNow, Is.False, "Dodge invulnerability has ended by the hit tick");
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void RunningAttacker_IsJudgedFromWhereItStandsInTheActivePhase()
        {
            const float RUN_STEP_PER_TICK = 0.5f;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            float3 strikePosition = new float3(0f, 1f, 0f);
            float3 runDirection = new float3(0f, 0f, 1f);
            float runDistance = RUN_STEP_PER_TICK * (STRIKE_TICK - SWING_STARTED_AT_TICK);
            float3 swingStartPosition = strikePosition - runDirection * runDistance;

            GameEntity attacker = CreateSwingingAttacker(10u, swingStartPosition);
            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));

            for (uint tick = SWING_STARTED_AT_TICK; tick < STRIKE_TICK; tick++)
            {
                float distanceRun = RUN_STEP_PER_TICK * (tick - SWING_STARTED_AT_TICK);
                attacker.ReplacePosition(swingStartPosition + runDirection * distanceRun);
                ExecuteSwingStep(attacker, tick, CombatActionPhase.Windup);
            }

            attacker.ReplacePosition(strikePosition);
            ExecuteSwingStep(attacker, STRIKE_TICK, CombatActionPhase.Active);

            bool isHitOnClient = IsHitFromPresentPositions(attacker, target);

            Assert.That(isHitOnClient, Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void SmokeInvulnerability_BlocksKatanaHit()
        {
            const uint TICK = 15u;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddRotation(quaternion.identity);
            attacker.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            attacker.AddHealth(FULL_HEALTH, FULL_HEALTH);
            attacker.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = TICK,
                    PhaseEndsAtTick = TICK + 2u,
                    ActionStartedAtTick = StartedAtTickFor(TICK),
                    ActionInstanceId = 4u,
                    ClaimedTick = TICK,
                    RequestId = 7
                }
            );

            GameEntity target = CreateTarget(2u, new float3(0f, 1f, 0.7f));
            target.AddRotation(quaternion.identity);
            _statusApplier.Apply(target, _longSmoke, target.networkId.Value, 1f, TICK);

            Execute(TICK);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        private GameEntity CreateAttacker(uint networkId, uint actionInstanceId)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(new float3(0f, 1f, 0f));
            entity.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = _firstActiveTick,
                    PhaseEndsAtTick = _firstActiveTick + 2u,
                    ActionStartedAtTick = ATTACK_STARTED_AT_TICK,
                    ActionInstanceId = actionInstanceId
                }
            );

            return entity;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private GameEntity CreateRecordedTarget(uint networkId, float3 position)
        {
            GameEntity entity = CreateTarget(networkId, position);
            entity.AddRotation(quaternion.identity);

            return entity;
        }

        private GameEntity CreateSwingingAttacker(uint networkId, float3 position)
        {
            GameEntity entity = CreateAttacker(networkId, SWING_INSTANCE_ID);
            entity.ReplacePosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);
            entity.AddInput(CommandClaiming(SWING_STARTED_AT_TICK));

            return entity;
        }

        private void ExecuteSwingStep(GameEntity attacker, uint tick, CombatActionPhase phase)
        {
            attacker.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)phase,
                    PhaseStartedAtTick = tick,
                    PhaseEndsAtTick = tick + 1u,
                    ActionStartedAtTick = SWING_STARTED_AT_TICK,
                    ActionInstanceId = SWING_INSTANCE_ID,
                    ClaimedTick = SWING_STARTED_AT_TICK,
                    RequestId = SWING_REQUEST_ID
                }
            );
            attacker.ReplaceInput(CommandClaiming(tick));

            Execute(tick);
        }

        private void StartDodge(GameEntity target, uint tick)
        {
            DodgeDefinition dodge = _catalog.Definitions.Dodge;

            target.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Dodge,
                    PhaseIndex = (byte)CombatActionPhase.Dodge,
                    PhaseStartedAtTick = tick,
                    PhaseEndsAtTick = tick + (uint)dodge.DurationTicks,
                    ActionStartedAtTick = tick,
                    ActionInstanceId = 1u,
                    ClaimedTick = tick
                }
            );
        }

        private void ClaimTick(GameEntity entity, uint tick)
        {
            if (entity.hasInput)
                entity.ReplaceInput(CommandClaiming(tick));
            else
                entity.AddInput(CommandClaiming(tick));
        }

        private CombatCatalogData WithSmokeOfTestLengths(CombatCatalogData baseline)
        {
            _shortSmoke = SmokeLasting(SHORT_SMOKE_STATUS_ID, SHORT_SMOKE_TICKS);
            _longSmoke = SmokeLasting(LONG_SMOKE_STATUS_ID, LONG_SMOKE_TICKS);
            List<StatusDefinition> statuses = new List<StatusDefinition>(baseline.Statuses) { _shortSmoke, _longSmoke };
            EffectSetDefinition[] effectSets = new List<EffectSetDefinition>(baseline.EffectSets).ToArray();

            return new CombatCatalogData(
                baseline.Abilities,
                statuses,
                baseline.Stats,
                baseline.DamageTypes,
                baseline.Weapons,
                baseline.Projectiles,
                baseline.Zones,
                baseline.Dodge,
                baseline.Health
            )
                .WithEffectSets(effectSets)
                .WithActions(new List<CombatActionDefinition>(baseline.Actions).ToArray());
        }

        private StatusDefinition SmokeLasting(ushort id, int durationTicks)
        {
            return _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(true));
        }

        private bool IsHitFromPresentPositions(GameEntity attacker, GameEntity target)
        {
            CombatHitShapeDefinition firstStrikeVolume = _strikeVolumeFinder.FindFirst(FirstStrike());
            CombatHitShape attack = firstStrikeVolume.ToWorld(attacker.position.Value, attacker.combatActionState.Value.LockedYaw);
            List<CombatHitShape> targetZones = new List<CombatHitShape>
            {
                new CombatHitShape(target.position.Value, BODY_RADIUS, BODY_HEIGHT, 0, 1f)
            };
            HitboxPose targetPose = new HitboxPose(target.networkId.Value, targetZones);

            return _combatHitQuery.TryHit(attack, targetPose, out _);
        }

        private InputCommand CommandClaiming(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
        }

        private CombatHistoryPose Pose(uint networkId, float3 position, bool isInvulnerable)
        {
            return new CombatHistoryPose
            {
                NetworkId = networkId,
                Position = position,
                Rotation = quaternion.identity,
                Hitbox = new BodyHitbox(BODY_RADIUS, BODY_HEIGHT),
                IsAlive = true,
                IsInvulnerable = isInvulnerable
            };
        }

        private void UseSystemsReadingHistory(ICombatHistory history)
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(), _catalog,
                    actionEventRecorderDependency: _actionEventRecorder,
                    actionEventRulesDependency: _actionEventRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    aimedTargetRulesDependency: _aimedTargetRules,
                    chargedShotsDependency: _chargedShots,
                    combatActionSourceDependency: _combatActionSource,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatEffectEmitterDependency: _combatEffectEmitter,
                    combatHitQueryDependency: _combatHitQuery,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    combatPoseGeometryDependency: _combatPoseGeometry,
                    combatPoseReaderDependency: _combatPoseReader,
                    combatTargetingModulesDependency: _combatTargetingModules,
                    livingEntityFinderDependency: _livingEntityFinder,
                    lookDirectionDependency: _lookDirection,
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _voxelRaycast,
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    ),
                    history: history));
            _systems.Initialize();
        }

        private void UseSystemsRecordingHistory(ICombatHistory history)
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            _systems.Add(new ApplyDodgeIframesSystem(_contexts, _catalog, statusApplierDependency: _statusApplier));
            _systems.Add(new RecordCombatHistorySystem(_contexts, history, _catalog, combatPoseReaderDependency: _combatPoseReader));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(), _catalog,
                    actionEventRecorderDependency: _actionEventRecorder,
                    actionEventRulesDependency: _actionEventRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    aimedTargetRulesDependency: _aimedTargetRules,
                    chargedShotsDependency: _chargedShots,
                    combatActionSourceDependency: _combatActionSource,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatEffectEmitterDependency: _combatEffectEmitter,
                    combatHitQueryDependency: _combatHitQuery,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    combatPoseGeometryDependency: _combatPoseGeometry,
                    combatPoseReaderDependency: _combatPoseReader,
                    combatTargetingModulesDependency: _combatTargetingModules,
                    livingEntityFinderDependency: _livingEntityFinder,
                    lookDirectionDependency: _lookDirection,
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _voxelRaycast,
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    ),
                    history: history));
            _systems.Initialize();
        }

        private CombatActionDefinition FirstStrike()
        {
            return _catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana).StrikeActionAt(0);
        }

        private uint ActiveStartOf(uint startedAtTick)
        {
            return _combatActionTimeline.PhaseStartTickOf(FirstStrike(), startedAtTick, ActionTriggerPhase.Active);
        }

        private uint StartedAtTickFor(uint activeTick)
        {
            return activeTick - ActiveStartOf(0u);
        }

        private void Execute(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
        }

        private sealed class TestWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public TestWorld()
            {
                _hasSolid = false;
            }

            public TestWorld(int3 solid)
            {
                _hasSolid = true;
                _solid = solid;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _hasSolid && math.all(worldPosition == _solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
