using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectilePredictionTests
    {
        private const uint CASTER_ID = 1u;
        private const ushort KNIFE_THROW_ID = 2;
        private const uint COMMAND_TICK = 40u;
        private const uint FIRST_ACTION = 5u;
        private const uint SECOND_ACTION = 6u;
        private const float CASTER_RADIUS = 0.4f;
        private const float CASTER_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float LOCKED_YAW = 0.1f;
        private const float AIM_YAW = 0.3f;
        private const float AIM_PITCH = 0.05f;
        private const float CLAIMED_DISTANCE = 8f;
        private const ushort REQUEST_ID = 1;

        private readonly float3 _casterFeet = new float3(1f, 0f, 2f);
        private readonly float3 _cameraOffset = new float3(0.75f, 1.48f, -2f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private AbilityDefinition _knifeThrow;
        private ProjectileDefinition _knife;
        private TestWorld _world;
        private Systems _systems;
        private readonly ActionEventRecorder _actionEventRecorder;
        private readonly ActionEventRules _actionEventRules;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly ChargedShots _chargedShots;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatActionSource _combatActionSource;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileImpactEmitter _projectileImpactEmitter;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileMotion _projectileMotion;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly WindupTracking _windupTracking;
        private readonly CombatActionStateMachine _combatActionStateMachine = new CombatActionStateMachine(
            actionChargeDependency: new ActionCharge(),
            actionInputRulesDependency: new ActionInputRules(
                actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
            ),
            characterCapabilityRulesDependency: new CharacterCapabilityRules(),
            combatActionPhaseReaderDependency: new CombatActionPhaseReader(),
            combatActionTimelineDependency: new CombatActionTimeline(
                actionChargeDependency: new ActionCharge(),
                actionInputRulesDependency: new ActionInputRules(
                    actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
                ),
                combatActionPhaseReaderDependency: new CombatActionPhaseReader()
            )
        );
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ProjectilePredictionTests()
        {
            _actionEventRecorder = _testComposition.Get<ActionEventRecorder>();
            _actionEventRules = _testComposition.Get<ActionEventRules>();
            _actionStepTiming = _testComposition.Get<ActionStepTiming>();
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _aimedTargetRules = _testComposition.Get<AimedTargetRules>();
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _chargedShots = _testComposition.Get<ChargedShots>();
            _claimedAimPoint = _testComposition.Get<ClaimedAimPoint>();
            _combatActionSource = _testComposition.Get<CombatActionSource>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatAimRayCast = _testComposition.Get<CombatAimRayCast>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatPoseGeometry = _testComposition.Get<CombatPoseGeometry>();
            _combatPoseReader = _testComposition.Get<CombatPoseReader>();
            _combatTargetingModules = _testComposition.Get<CombatTargetingModules>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _lookDirection = _testComposition.Get<LookDirection>();
            _parryWindowRules = _testComposition.Get<ParryWindowRules>();
            _playerInteraction = _testComposition.Get<PlayerInteraction>();
            _projectileDamage = _testComposition.Get<ProjectileDamage>();
            _projectileFall = _testComposition.Get<ProjectileFall>();
            _projectileImpactEmitter = _testComposition.Get<ProjectileImpactEmitter>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectileMotion = _testComposition.Get<ProjectileMotion>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
            _statusRemover = _testComposition.Get<StatusRemover>();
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
            _knifeThrow = _catalog.Definitions.AbilityById(KNIFE_THROW_ID);
            _knife = FirstProjectileOf(_knifeThrow);
            _world = new TestWorld();
            _systems = AbilityProjectileSystems();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void OwnerKnife_MatchesServerLaunch_FromSameCommand()
        {
            Assert.That(_knife, Is.Not.Null, "Knife throw has no projectile");

            InputCommand command = ThrowCommand(COMMAND_TICK);
            CreateCaster(command, FIRST_ACTION);
            SetTick(COMMAND_TICK);

            _systems.Execute();
            _systems.Cleanup();

            GameEntity serverKnife = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            bool isPredicted = _projectileLaunchCreator.TryOfAction(
                _world,
                _catalog.Aim,
                KnifeThrowTargeting(),
                _knife,
                _casterFeet,
                CASTER_HEIGHT,
                LOCKED_YAW,
                command,
                out ProjectileLaunch ownerKnife
            );

            Assert.That(isPredicted, Is.True);
            Assert.That(serverKnife.position.Value, Is.EqualTo(ownerKnife.Position));
            Assert.That(serverKnife.velocity.Value, Is.EqualTo(ownerKnife.Velocity));
            Assert.That(serverKnife.projectile.PredictionKey, Is.EqualTo(_projectilePredictionKey.OfAction(FIRST_ACTION, 0)));
        }

        [Test]
        public void TwoAbilityProjectilesOfOnePlayer_HaveDifferentKeys()
        {
            GameEntity caster = CreateCaster(ThrowCommand(COMMAND_TICK), FIRST_ACTION);
            SetTick(COMMAND_TICK);
            _systems.Execute();
            _systems.Cleanup();

            uint secondTick = COMMAND_TICK + 1u;
            caster.ReplaceInput(ThrowCommand(secondTick));
            SetThrowingActionActiveAt(caster, secondTick, SECOND_ACTION);
            SetTick(secondTick);
            _systems.Execute();
            _systems.Cleanup();

            List<uint> keys = new List<uint>();

            foreach (GameEntity projectile in _contexts.game.GetGroup(GameMatcher.Projectile).GetEntities())
                keys.Add(projectile.projectile.PredictionKey);

            Assert.That(keys.Count, Is.EqualTo(2));
            Assert.That(keys, Is.Unique);
            Assert.That(keys, Does.Contain(_projectilePredictionKey.OfAction(FIRST_ACTION, 0)));
            Assert.That(keys, Does.Contain(_projectilePredictionKey.OfAction(SECOND_ACTION, 0)));
        }

        [Test]
        public void LateKnife_IsBornAtItsCommandTick_AndCaughtUp()
        {
            const uint lateTicks = 3u;
            InputCommand command = ThrowCommand(COMMAND_TICK);
            CreateCaster(command, FIRST_ACTION);
            SetTick(COMMAND_TICK + lateTicks);

            _systems.Execute();
            _systems.Cleanup();

            GameEntity serverKnife = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            _projectileLaunchCreator.TryOfAction(_world, _catalog.Aim, KnifeThrowTargeting(), _knife, _casterFeet, CASTER_HEIGHT, LOCKED_YAW, command, out ProjectileLaunch launch);
            float3 position = launch.Position;
            float3 velocity = launch.Velocity;

            int straightTicks = _projectileFall.StraightTicksOf(_knife, math.length(velocity));

            for (uint tick = 0u; tick < lateTicks; tick++)
                _projectileMotion.MoveThroughVoxels(_world, _knife, tick >= straightTicks, ref position, ref velocity, out _);

            Assert.That(serverKnife.projectile.SpawnTick, Is.EqualTo(COMMAND_TICK));
            Assert.That(serverKnife.position.Value, Is.EqualTo(position));
            Assert.That(serverKnife.velocity.Value, Is.EqualTo(velocity));
        }

        private Systems AbilityProjectileSystems()
        {
            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            systems.Add(new FireActionInstructionsSystem(_contexts, _world, _catalog,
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
            systems.Add(new SpawnRequestedProjectilesSystem(_contexts, _world, _catalog, null,
                    claimedAimPointDependency: _claimedAimPoint,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatAimRayCastDependency: _combatAimRayCast,
                    combatHitQueryDependency: _combatHitQuery,
                    combatInvulnerabilityDependency: _combatInvulnerability,
                    combatPoseGeometryDependency: _combatPoseGeometry,
                    combatPoseReaderDependency: _combatPoseReader,
                    lookDirectionDependency: _lookDirection,
                    parryWindowRulesDependency: _parryWindowRules,
                    playerInteractionDependency: _playerInteraction,
                    projectileDamageDependency: _projectileDamage,
                    projectileFallDependency: _projectileFall,
                    projectileImpactEmitterDependency: _projectileImpactEmitter,
                    projectileLaunchCreatorDependency: _projectileLaunchCreator,
                    projectileMotionDependency: _projectileMotion,
                    projectilePredictionKeyDependency: _projectilePredictionKey,
                    statusRemoverDependency: _statusRemover,
                    combatActionStateMachineDependency: _combatActionStateMachine,
                    movementStepDependency: _movementStep
                ));
            systems.Add(new CleanupProjectileSpawnRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private GameEntity CreateCaster(InputCommand command, uint actionInstanceId)
        {
            GameEntity caster = _contexts.game.CreateEntity();
            caster.AddNetworkId(CASTER_ID);
            caster.AddPosition(_casterFeet);
            caster.AddCapsuleShape(CASTER_RADIUS, CASTER_HEIGHT);
            caster.AddAbilityLoadout(KNIFE_THROW_ID, 0, 0);
            caster.AddInput(command);
            SetThrowingActionActiveAt(caster, command.ClaimedTick, actionInstanceId);

            return caster;
        }

        private void SetThrowingActionActiveAt(GameEntity caster, uint commandTick, uint actionInstanceId)
        {
            uint startedAtTick = commandTick - (uint)_knifeThrow.WindupTicks;

            if (caster.hasCombatActionState)
                caster.RemoveCombatActionState();

            caster.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Ability,
                    DefinitionId = KNIFE_THROW_ID,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = commandTick,
                    PhaseEndsAtTick = commandTick + 1u,
                    ActionStartedAtTick = startedAtTick,
                    ActionInstanceId = actionInstanceId,
                    LockedYaw = LOCKED_YAW,
                    ClaimedTick = startedAtTick,
                    RequestId = REQUEST_ID
                }
            );
        }

        private InputCommand ThrowCommand(uint tick)
        {
            float3 camera = _casterFeet + _cameraOffset;
            float3 aimPoint = camera + _testComposition.Get<LookDirection>().Of(AIM_YAW, AIM_PITCH) * CLAIMED_DISTANCE;

            return new InputCommand(
                tick,
                float2.zero,
                AIM_YAW,
                AIM_PITCH,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                REQUEST_ID,
                tick,
                camera,
                aimPoint
            );
        }

        private ProjectileDefinition FirstProjectileOf(AbilityDefinition ability)
        {
            foreach (ActionInstructionData instruction in ability.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is SpawnProjectileCombatEffectData spawn)
                        return spawn.Projectile;
                }
            }

            return null;
        }

        private CombatTargetingData KnifeThrowTargeting()
        {
            return _knifeThrow.Instructions[0].Targeting;
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
        }

        private sealed class TestWorld : IWorld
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
