using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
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
    public sealed class ProjectileLaunchRuleTests
    {
        private const ushort ARROW_ID = 1;
        private const ushort BOW_WEAPON_ID = 2;
        private const uint SHOOTER_ID = 7u;
        private const uint RELEASE_TICK = 20u;
        private const float FULL_CHARGE = 1f;
        private const float PLAYER_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float GOBLIN_HEIGHT = 1.53f;
        private const float SHOOTER_RADIUS = 0.3f;
        private const float CHEST_SHARE = 0.65f;
        private const float POSITION_TOLERANCE = 0.005f;
        private const float MAX_DIRECTION_ERROR_DEGREES = 0.05f;
        private const float FULL_POTENCY = 1f;
        private const ushort GOBLIN_SHOT_ID = 302;
        private const uint TARGET_ID = 8u;
        private const int WORLD_SEED = 4417;
        private const float FULL_HEALTH = 100f;
        private const int MAX_FLIGHT_TICKS = 90;

        private readonly float3 _measuredBowSide = new float3(0.525f, -0.1625f, 0.3813f);

        private readonly float3 _shoulderCamera = new float3(0.75f, 1.48f, -2f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private ChargedShotCombatEffectData _shot;
        private readonly ActionEventRecorder _actionEventRecorder;
        private readonly ActionEventRules _actionEventRules;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly AimedTargetRules _aimedTargetRules;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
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
        private readonly ProjectileArcAim _projectileArcAim;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileImpactEmitter _projectileImpactEmitter;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly ProjectileLeadAim _projectileLeadAim;
        private readonly ProjectileMotion _projectileMotion;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
        private readonly TeamRelation _teamRelation;
        private readonly VoxelRaycast _voxelRaycast;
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
        public ProjectileLaunchRuleTests()
        {
            _actionEventRecorder = _testComposition.Get<ActionEventRecorder>();
            _actionEventRules = _testComposition.Get<ActionEventRules>();
            _actionStepTiming = _testComposition.Get<ActionStepTiming>();
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _aimedTargetRules = _testComposition.Get<AimedTargetRules>();
            _bodyHitboxFinder = _testComposition.Get<BodyHitboxFinder>();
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
            _projectileArcAim = _testComposition.Get<ProjectileArcAim>();
            _projectileDamage = _testComposition.Get<ProjectileDamage>();
            _projectileFall = _testComposition.Get<ProjectileFall>();
            _projectileImpactEmitter = _testComposition.Get<ProjectileImpactEmitter>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
            _projectileLeadAim = _testComposition.Get<ProjectileLeadAim>();
            _projectileMotion = _testComposition.Get<ProjectileMotion>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
            _statusRemover = _testComposition.Get<StatusRemover>();
            _teamRelation = _testComposition.Get<TeamRelation>();
            _voxelRaycast = _testComposition.Get<VoxelRaycast>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)RELEASE_TICK);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _arrow = _catalog.Definitions.ProjectileById(ARROW_ID);
            _shot = ShotOf(_catalog.Definitions.BowWeaponById(BOW_WEAPON_ID).Shot);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void PlayerArrow_LeavesFromTheBowSide_StraightAtTheAimPoint()
        {
            float3 feet = float3.zero;
            float3 camera = feet + _shoulderCamera;
            float3 aimPoint = camera + new float3(0f, 0f, 14f);
            InputCommand command = LevelCommand(camera, aimPoint);

            ProjectileLaunch launch = _projectileLaunchCreator.OfChargedShot(new SolidCellWorld(), _catalog.Aim, _shot, FULL_CHARGE, feet, PLAYER_HEIGHT, command);

            float3 expected = ExpectedBowSideOf(feet, PLAYER_HEIGHT, aimPoint);
            AssertLaunch(launch.Position, launch.Velocity, expected, aimPoint, ChargedSpeed());
        }

        [Test]
        public void PlayerArrow_WithTheBowSideBehindABlock_LeavesFromTheChest()
        {
            float3 feet = new float3(0.8f, 0f, 0.3f);
            float3 camera = feet + _shoulderCamera;
            float3 aimPoint = camera + new float3(0f, 0f, 14f);
            SolidCellWorld world = new SolidCellWorld(new int3(1, 1, 0));
            float3 chest = ChestOf(feet, PLAYER_HEIGHT);
            float3 bowSide = ExpectedBowSideOf(feet, PLAYER_HEIGHT, aimPoint);

            Assert.That(world.IsSolid((int3)math.floor(chest)), Is.False, "Chest is clear");
            Assert.That(world.IsSolid((int3)math.floor(bowSide)), Is.True, "Bow side is inside a block");

            ProjectileLaunch launch = _projectileLaunchCreator.OfChargedShot(world, _catalog.Aim, _shot, FULL_CHARGE, feet, PLAYER_HEIGHT, LevelCommand(camera, aimPoint));

            AssertLaunch(launch.Position, launch.Velocity, chest, aimPoint, ChargedSpeed());
        }

        [Test]
        public void CreatureArrow_LeavesFromItsScaledBowSide_StraightAtTheAimPoint()
        {
            float3 feet = new float3(2f, 0f, 1f);
            float3 aimPoint = new float3(5f, 2.5f, 15f);
            GameEntity shooter = _contexts.game.CreateEntity();
            shooter.AddNetworkId(SHOOTER_ID);
            shooter.AddPosition(feet);
            shooter.AddCapsuleShape(SHOOTER_RADIUS, GOBLIN_HEIGHT);
            float3 direction = math.normalize(aimPoint - ChestOf(feet, GOBLIN_HEIGHT));
            _contexts.game.CreateEntity().AddProjectileSpawnRequest(ARROW_ID, SHOOTER_ID, aimPoint, direction, FULL_POTENCY, RELEASE_TICK);

            new SpawnRequestedProjectilesSystem(_contexts, new SolidCellWorld(), _catalog, null,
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
            ).Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            float3 expected = ExpectedBowSideOf(feet, GOBLIN_HEIGHT, aimPoint);
            AssertLaunch(arrow.position.Value, arrow.velocity.Value, expected, aimPoint, _arrow.Speed);
        }

        [TestCase(14f, 0f, 0f)]
        [TestCase(14f, 5f, 0f)]
        [TestCase(20f, -4f, 3f)]
        [TestCase(8f, 0f, -5f)]
        public void GoblinArrow_ThroughTheServerPath_HitsAStillOrSteadilyMovingTarget(float distance, float sideways, float away)
        {
            SolidCellWorld world = new SolidCellWorld();
            GameEntity goblin = CreateGoblin();
            float3 targetVelocity = new float3(sideways, 0f, away);
            GameEntity target = CreateWalkingTarget(new float3(0f, 0f, distance), targetVelocity);
            WorldSeed seed = new WorldSeed();
            seed.Assign(WORLD_SEED, default);

            new AimMobRangedAttacksSystem(_contexts, world, _catalog, seed,
                bodyHitboxFinderDependency: _bodyHitboxFinder,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                livingEntityFinderDependency: _livingEntityFinder,
                projectileArcAimDependency: _projectileArcAim,
                projectileLaunchPointDependency: _projectileLaunchPoint,
                projectileLeadAimDependency: _projectileLeadAim,
                teamRelationDependency: _teamRelation,
                voxelRaycastDependency: _voxelRaycast,
                trackedProjectileTargetingFinderDependency: new TrackedProjectileTargetingFinder()
            ).Execute();
            new FireActionInstructionsSystem(_contexts, world, _catalog,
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
            ).Execute();
            new SpawnRequestedProjectilesSystem(_contexts, world, _catalog, null,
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
            ).Execute();

            Assert.That(goblin.hasMobAimPoint, Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1), "Goblin fired an arrow");

            AdvanceProjectilesSystem flight = new AdvanceProjectilesSystem(_contexts, world, _catalog,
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
            );
            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();

            for (int tick = 1; tick <= MAX_FLIGHT_TICKS && arrow.hasProjectileResting == false; tick++)
            {
                _contexts.game.ReplaceSimulationTick((int)RELEASE_TICK + tick);
                target.ReplacePosition(target.position.Value + targetVelocity * SimulationTime.TICK_DELTA);
                flight.Execute();
            }

            Assert.That(arrow.hasProjectileResting, Is.True, "Arrow never stopped");
            Assert.That(arrow.projectileResting.SurfaceNetworkId, Is.EqualTo(TARGET_ID), "Arrow missed and stopped at " + arrow.position.Value);
        }

        private float ChargedSpeed()
        {
            return _chargedShots.SpeedOf(_shot, FULL_CHARGE);
        }

        private float3 ExpectedBowSideOf(float3 feet, float height, float3 aimPoint)
        {
            float3 chest = ChestOf(feet, height);
            float3 forward = math.normalize(aimPoint - chest);
            float3 right = math.normalize(math.cross(math.up(), forward));
            float3 up = math.cross(forward, right);
            float3 offset = _measuredBowSide * (height / PLAYER_HEIGHT);

            return chest + right * offset.x + up * offset.y + forward * offset.z;
        }

        private float3 ChestOf(float3 feet, float height)
        {
            return feet + new float3(0f, height * CHEST_SHARE, 0f);
        }

        private void AssertLaunch(float3 position, float3 velocity, float3 expectedPosition, float3 aimPoint, float speed)
        {
            float positionError = math.distance(position, expectedPosition);
            float3 straight = math.normalize(aimPoint - position);
            float3 actual = math.normalize(velocity);
            float directionError = math.degrees(math.acos(math.clamp(math.dot(straight, actual), -1f, 1f)));

            Assert.That(
                positionError,
                Is.LessThan(POSITION_TOLERANCE),
                "Launch from " + position + ", expected " + expectedPosition + " (error " + positionError + " m)"
            );
            Assert.That(
                directionError,
                Is.LessThan(MAX_DIRECTION_ERROR_DEGREES),
                "Direction deviates from the line to the aim point by " + directionError + "°"
            );
            Assert.That(math.length(velocity), Is.EqualTo(speed).Within(0.001f));
        }

        private GameEntity CreateGoblin()
        {
            uint drawTicks = (uint)_catalog.Definitions.ActionById(GOBLIN_SHOT_ID).WindupTicks;
            GameEntity goblin = _contexts.game.CreateEntity();
            goblin.isMob = true;
            goblin.isCanPerformCombatActions = true;
            goblin.AddNetworkId(SHOOTER_ID);
            goblin.AddPosition(float3.zero);
            goblin.AddCapsuleShape(SHOOTER_RADIUS, GOBLIN_HEIGHT);
            goblin.AddHealth(FULL_HEALTH, FULL_HEALTH);
            goblin.AddCombatActionTarget(TARGET_ID);
            goblin.AddCombatActionState(new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = GOBLIN_SHOT_ID,
                PhaseIndex = (byte)CombatActionPhase.Active,
                ActionStartedAtTick = RELEASE_TICK - drawTicks,
                PhaseStartedAtTick = RELEASE_TICK,
                PhaseEndsAtTick = RELEASE_TICK + 3u,
                ActionInstanceId = 1u,
                ClaimedTick = RELEASE_TICK - drawTicks
            });

            return goblin;
        }

        private GameEntity CreateWalkingTarget(float3 feet, float3 velocity)
        {
            BodyHitbox hitbox = new BodyHitbox(
                new BodyBox(new float3(0f, 0.9f, 0f), new float3(0.5f, 0.75f, 0.3f)),
                new BodyBox(new float3(0f, 1.55f, 0f), new float3(0.4f, 0.4f, 0.4f))
            );
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(feet);
            target.AddVelocity(velocity);
            target.AddCapsuleShape(SHOOTER_RADIUS, PLAYER_HEIGHT);
            target.AddBodyHitbox(hitbox);
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);
            target.AddCombatStatuses(default(CombatStatusBuffer));

            return target;
        }

        private InputCommand LevelCommand(float3 camera, float3 aimPoint)
        {
            return new InputCommand(
                RELEASE_TICK,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1,
                RELEASE_TICK,
                camera,
                aimPoint
            );
        }

        private ChargedShotCombatEffectData ShotOf(CombatActionDefinition shot)
        {
            foreach (ActionInstructionData instruction in shot.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData charged)
                        return charged;
                }
            }

            return null;
        }

        private sealed class SolidCellWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public SolidCellWorld()
            {
                _hasSolid = false;
            }

            public SolidCellWorld(int3 solid)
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
