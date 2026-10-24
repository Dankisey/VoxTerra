using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileWaterTests
    {
        private const ushort ARROW_ID = 1;
        private const ushort HARPOON_ID = 99;
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;
        private const float FULL_DAMAGE = 1f;
        private const uint SHOOTER_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const float TOLERANCE = 0.0001f;
        private const float ARROW_SPEED = 30f;

        private const float HIT_SPEED = 6f;

        private const int TICKS_TO_ALMOST_STOP = 10;

        private const float ALMOST_STOPPED_SHARE = 0.05f;

        private const int WATER_TOP_Y = 0;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private WaterWorld _world;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileImpactEmitter _projectileImpactEmitter;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileMotion _projectileMotion;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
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
        public ProjectileWaterTests()
        {
            _claimedAimPoint = _testComposition.Get<ClaimedAimPoint>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatAimRayCast = _testComposition.Get<CombatAimRayCast>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatPoseGeometry = _testComposition.Get<CombatPoseGeometry>();
            _combatPoseReader = _testComposition.Get<CombatPoseReader>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _lookDirection = _testComposition.Get<LookDirection>();
            _parryWindowRules = _testComposition.Get<ParryWindowRules>();
            _playerInteraction = _testComposition.Get<PlayerInteraction>();
            _projectileDamage = _testComposition.Get<ProjectileDamage>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _projectileFall = _testComposition.Get<ProjectileFall>();
            _projectileImpactEmitter = _testComposition.Get<ProjectileImpactEmitter>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectileMotion = _testComposition.Get<ProjectileMotion>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
            _statusRemover = _testComposition.Get<StatusRemover>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _arrow = _catalog.Definitions.ProjectileById(ARROW_ID).WithRestTicks(0);
            _world = new WaterWorld();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void ArrowInWater_LosesSpeedEveryTickAndAlmostStopsInAThirdOfASecond()
        {
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(ARROW_SPEED, 0f, 0f);
            _projectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);
            float afterOneTick = velocity.x;

            for (int tick = 1; tick < TICKS_TO_ALMOST_STOP; tick++)
                _projectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);

            Assert.That(afterOneTick, Is.EqualTo(ARROW_SPEED * _arrow.WaterSpeedKeptPerTick).Within(TOLERANCE));
            Assert.That(velocity.x, Is.LessThan(ARROW_SPEED * ALMOST_STOPPED_SHARE), "Like Minecraft: arrow nearly stops in water");
            Assert.That(velocity.y, Is.LessThan(0f), "And sinks");
        }

        [Test]
        public void GravityInWater_IsTheSameAsInAir()
        {
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(5f, 0f, 0f);
            _projectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);

            Assert.That(velocity.y, Is.EqualTo(_arrow.Gravity * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void ArrowAboveWater_FliesUntouched()
        {
            float3 position = new float3(0f, 5f, 0f);
            float3 velocity = new float3(ARROW_SPEED, 0f, 0f);
            _projectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);

            Assert.That(velocity.x, Is.EqualTo(ARROW_SPEED).Within(TOLERANCE));
        }

        [Test]
        public void Hit_DealsDamageInShareOfItsSpeedToTheLaunchSpeed()
        {
            float3 flight = new float3(HIT_SPEED, 0f, 0f);
            float impactSpeed = math.length(SpeedAfterTickInAir(flight));

            float fullDamage = DamageOfAHitAt(new float3(0f, 5f, 0f), flight, impactSpeed);
            float halfDamage = DamageOfAHitAt(new float3(0f, 5f, 0f), flight, impactSpeed * 2f);

            Assert.That(fullDamage, Is.GreaterThan(0f));
            Assert.That(halfDamage, Is.EqualTo(fullDamage * 0.5f).Within(TOLERANCE), "Like Minecraft: damage depends on speed");
        }

        [Test]
        public void HitFromWater_IsWeakerBecauseTheWaterSlowedTheArrow()
        {
            float3 flight = new float3(HIT_SPEED, 0f, 0f);
            float launchSpeed = math.length(SpeedAfterTickInAir(flight));
            float3 slowed = flight * _arrow.WaterSpeedKeptPerTick + new float3(0f, _arrow.Gravity * SimulationTime.TICK_DELTA, 0f);

            float damageInAir = DamageOfAHitAt(new float3(0f, 5f, 0f), flight, launchSpeed);
            float damageInWater = DamageOfAHitAt(new float3(0f, -5f, 0f), flight, launchSpeed);

            Assert.That(damageInWater, Is.EqualTo(damageInAir * math.length(slowed) / math.length(flight)).Within(TOLERANCE));
            Assert.That(damageInWater, Is.LessThan(damageInAir));
        }

        [Test]
        public void ProjectileWithoutWaterDrag_KeepsSpeedAndDamage()
        {
            ProjectileDefinition harpoon = _projectileDefinitionCreator.Create(HARPOON_ID, ARROW_SPEED, _arrow.Gravity, _arrow.Radius).WithoutWaterDrag();
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(10f, 0f, 0f);
            _projectileMotion.MoveThroughVoxels(_world, harpoon, isFalling: true, ref position, ref velocity, out _);

            Assert.That(velocity.x, Is.EqualTo(10f).Within(TOLERANCE));
            Object.DestroyImmediate(harpoon);
        }

        private float3 SpeedAfterTickInAir(float3 velocity)
        {
            return velocity + new float3(0f, _arrow.Gravity * SimulationTime.TICK_DELTA, 0f);
        }

        private float DamageOfAHitAt(float3 targetFeet, float3 velocity, float launchSpeed)
        {
            _contexts = new Contexts();
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, _world, _catalog,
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
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, _catalog, livingEntityFinderDependency: _livingEntityFinder));
            systems.Initialize();

            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(targetFeet + new float3(0f, 1f, 0f));
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(_arrow.Id, SHOOTER_ID, 1u, 0u, 90u, FULL_DAMAGE, launchSpeed);

            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(targetFeet);
            target.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            target.AddHealth(100f, 100f);
            target.AddCombatStatuses(default(CombatStatusBuffer));
            _contexts.game.ReplaceSimulationTick(1);

            systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();
            systems.TearDown();

            Assert.That(requests.Length, Is.EqualTo(1), "Arrow missed");

            return requests[0].damageRequest.Amount;
        }

        private sealed class WaterWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return worldPosition.y < WATER_TOP_Y ? BlockType.Water : BlockType.Air;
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
