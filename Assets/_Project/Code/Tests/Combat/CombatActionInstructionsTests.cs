using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatActionInstructionsTests
    {
        private const ushort ACTION_ID = 201;
        private const uint ACTOR_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint ACTION_STARTED_AT_TICK = 10u;
        private const uint ACTION_INSTANCE_ID = 3u;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 8;
        private const int RECOVERY_TICKS = 2;
        private const int FIFTH_TICK_OF_PHASE = 5;
        private const float HEAL = 10f;
        private const float DAMAGE = 20f;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float FULL_HEALTH = 100f;
        private const float STRIKE_REACH = 2f;
        private const float STRIKE_HALF_ANGLE_DEGREES = 60f;
        private const byte WHOLE_BODY_ZONE = 0;
        private const float NEUTRAL_MULTIPLIER = 1f;

        private const uint TICKS_AFTER_ACTION = 5u;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionTimeline _combatActionTimeline;
        private readonly DamageTypeDefinition.DamageTypeDefinitionCreator _damageTypeDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatActionInstructionsTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionTimeline = _testComposition.Get<CombatActionTimeline>();
            _damageTypeDefinitionCreator = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
        }

        [TearDown]
        public void TearDown()
        {
            _systems?.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void PhaseDelayTrigger_ActivePlusFive_FiresExactlyOnTheFifthTickOfThePhase()
        {
            ActionInstructionData healAtFifthTick = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, FIFTH_TICK_OF_PHASE),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(HEAL)
            );
            CombatActionDefinition action = UseAction(healAtFifthTick);
            uint activeStartTick = _combatActionTimeline.PhaseStartTickOf(action, ACTION_STARTED_AT_TICK, ActionTriggerPhase.Active);
            uint expectedTick = activeStartTick + FIFTH_TICK_OF_PHASE;

            CreateActor();
            List<uint> firedTicks = CollectRequestTicksOverWholeAction(GameMatcher.HealRequest);

            Assert.That(activeStartTick, Is.EqualTo(ACTION_STARTED_AT_TICK + WINDUP_TICKS));
            Assert.That(firedTicks, Is.EqualTo(new List<uint> { expectedTick }));
        }

        [Test]
        public void WholePhaseTrigger_StrikeVolume_HitsOneTargetOnceForTheWholePhase()
        {
            ActionInstructionData cut = new ActionInstructionData(
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new StrikeVolumeCombatTargetingData(ForwardSector()),
                new DamageCombatEffectData(DAMAGE, _damageTypeDefinitionCreator.Create(1))
            );
            CombatActionDefinition action = UseAction(cut);
            uint activeStartTick = _combatActionTimeline.PhaseStartTickOf(action, ACTION_STARTED_AT_TICK, ActionTriggerPhase.Active);

            CreateActor();
            CreateTarget();
            List<uint> firedTicks = CollectRequestTicksOverWholeAction(GameMatcher.DamageRequest);

            Assert.That(firedTicks, Is.EqualTo(new List<uint> { activeStartTick }));
        }

        [Test]
        public void WholePhaseTrigger_OnSelf_TakesTheTargetOnceForTheWholePhase()
        {
            ActionInstructionData healEveryTick = new ActionInstructionData(
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(HEAL)
            );
            CombatActionDefinition action = UseAction(healEveryTick);
            uint activeStartTick = _combatActionTimeline.PhaseStartTickOf(action, ACTION_STARTED_AT_TICK, ActionTriggerPhase.Active);

            CreateActor();
            List<uint> firedTicks = CollectRequestTicksOverWholeAction(GameMatcher.HealRequest);

            Assert.That(firedTicks, Is.EqualTo(new List<uint> { activeStartTick }));
        }

        private CombatActionDefinition UseAction(ActionInstructionData instruction)
        {
            CombatActionDefinition action = _combatActionDefinitionCreator.Create(ACTION_ID, instruction)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS);

            _catalog.ApplyDefinitionsForAuthoring(
                new CombatCatalogData(null, null, null, null, null, null)
                    .WithActions(action)
            );

            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>()
                ));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new EmptyWorld(), _catalog,
                    actionEventRecorderDependency: _testComposition.Get<ActionEventRecorder>(),
                    actionEventRulesDependency: _testComposition.Get<ActionEventRules>(),
                    actionStepTimingDependency: _testComposition.Get<ActionStepTiming>(),
                    actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>(),
                    aimedTargetRulesDependency: _testComposition.Get<AimedTargetRules>(),
                    chargedShotsDependency: _testComposition.Get<ChargedShots>(),
                    combatActionSourceDependency: _testComposition.Get<CombatActionSource>(),
                    combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                    combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>(),
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                    combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                    combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                    combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    lookDirectionDependency: _testComposition.Get<LookDirection>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>(),
                    voxelRaycastDependency: _testComposition.Get<VoxelRaycast>(),
                    abilityAimCalculatorDependency: new AbilityAimCalculator(
                        claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(),
                        modules: _testComposition.Get<CombatTargetingModules>(),
                        lookDirection: _testComposition.Get<LookDirection>(),
                        aimOrigin: _testComposition.Get<CombatAimOrigin>()
                    )
                ));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();

            return action;
        }

        private List<uint> CollectRequestTicksOverWholeAction(IMatcher<GameEntity> requestMatcher)
        {
            List<uint> firedTicks = new List<uint>();
            IGroup<GameEntity> requests = _contexts.game.GetGroup(requestMatcher);
            uint lastTick = ACTION_STARTED_AT_TICK + WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS + TICKS_AFTER_ACTION;

            for (uint tick = ACTION_STARTED_AT_TICK; tick <= lastTick; tick++)
            {
                SetTick(tick);
                _systems.Execute();

                for (int request = 0; request < requests.count; request++)
                    firedTicks.Add(tick);

                foreach (GameEntity entity in requests.GetEntities())
                    entity.Destroy();
            }

            return firedTicks;
        }

        private void CreateActor()
        {
            GameEntity actor = _contexts.game.CreateEntity();
            actor.AddNetworkId(ACTOR_ID);
            actor.AddPosition(float3.zero);
            actor.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            actor.AddHealth(FULL_HEALTH, FULL_HEALTH);
            actor.AddCombatStatuses(default(CombatStatusBuffer));
            actor.AddCombatActionState(
                new CombatActionState
                {
                    DefinitionId = ACTION_ID,
                    PhaseIndex = (byte)CombatActionPhase.Windup,
                    ActionStartedAtTick = ACTION_STARTED_AT_TICK,
                    PhaseStartedAtTick = ACTION_STARTED_AT_TICK,
                    ActionInstanceId = ACTION_INSTANCE_ID,
                    ClaimedTick = ACTION_STARTED_AT_TICK
                }
            );
        }

        private void CreateTarget()
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(new float3(0f, 0f, 1f));
            target.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);
            target.AddCombatStatuses(default(CombatStatusBuffer));
        }

        private CombatHitShapeDefinition ForwardSector()
        {
            return new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                STRIKE_REACH,
                BODY_HEIGHT,
                STRIKE_HALF_ANGLE_DEGREES,
                WHOLE_BODY_ZONE,
                NEUTRAL_MULTIPLIER
            );
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
