using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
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
    public sealed class ProjectileAirflowTests
    {
        private const float TOLERANCE = 0.0001f;
        private const int FLOW_COLUMN = 3;
        private ProjectileDefinition _definition;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileAirflow _projectileAirflow;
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
        public ProjectileAirflowTests()
        {
            _claimedAimPoint = _testComposition.Get<ClaimedAimPoint>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatAimRayCast = _testComposition.Get<CombatAimRayCast>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _combatPoseGeometry = _testComposition.Get<CombatPoseGeometry>();
            _combatPoseReader = _testComposition.Get<CombatPoseReader>();
            _lookDirection = _testComposition.Get<LookDirection>();
            _parryWindowRules = _testComposition.Get<ParryWindowRules>();
            _playerInteraction = _testComposition.Get<PlayerInteraction>();
            _projectileAirflow = _testComposition.Get<ProjectileAirflow>();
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
            _definition = _projectileDefinitionCreator.Create(99, 30f, 0f, 0.05f).WithUpdraft(30f, 9f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [Test]
        public void OutsideFlow_HasNoEffectOnAnyVelocityAxis()
        {
            float3 velocity = new float3(12f, -4f, 7f);
            float3 expected = velocity;
            _projectileAirflow.Apply(new FlowWorld(FLOW_COLUMN), float3.zero, _definition, ref velocity, 1f);

            Assert.That(velocity, Is.EqualTo(expected));
        }

        [Test]
        public void FractionalTick_UsesOnlyItsShareOfAcceleration()
        {
            float3 velocity = new float3(12f, -3f, 7f);
            _projectileAirflow.Apply(new FlowWorld(FLOW_COLUMN), new float3(3.5f, 5f, 0f), _definition, ref velocity, 0.25f);

            Assert.That(velocity.y, Is.EqualTo(-2.75f).Within(TOLERANCE));
            Assert.That(velocity.x, Is.EqualTo(12f));
            Assert.That(velocity.z, Is.EqualTo(7f));
        }

        [TestCase(8.8f)]
        [TestCase(9.2f)]
        public void Updraft_ApproachesItsRiseSpeedWithoutOvershooting(float startSpeed)
        {
            float3 velocity = new float3(0f, startSpeed, 0f);
            _projectileAirflow.Apply(new FlowWorld(FLOW_COLUMN), new float3(3.5f, 5f, 0f), _definition, ref velocity, 1f);

            Assert.That(velocity.y, Is.EqualTo(_definition.UpdraftRiseSpeed).Within(TOLERANCE));
        }

        [Test]
        public void DisabledReaction_DoesNotLiftAProjectileInsideFlow()
        {
            _definition.WithUpdraft(0f, 9f);
            float3 velocity = new float3(30f, -1f, 0f);
            float3 expected = velocity;
            _projectileAirflow.Apply(new FlowWorld(FLOW_COLUMN), new float3(3.5f, 5f, 0f), _definition, ref velocity, 1f);

            Assert.That(velocity, Is.EqualTo(expected));
        }

        [Test]
        public void FastProjectile_CrossingAWholeFlowColumnWithinOneTickReceivesLift()
        {
            FlowWorld world = new FlowWorld(FLOW_COLUMN);
            float3 position = new float3(0.25f, 5f, 0.5f);
            float3 velocity = new float3(300f, 0f, 0f);

            bool hasHit = _projectileMotion.MoveThroughVoxels(world, _definition, isFalling: true, ref position, ref velocity, out _);

            Assert.That(hasHit, Is.False);
            Assert.That(position.x, Is.GreaterThan(10f));
            Assert.That(velocity.y, Is.GreaterThan(0f), "Tick endpoints are outside the updraft, but its column must not be skipped");
            Assert.That(velocity.x, Is.EqualTo(300f));
        }

        [Test]
        public void FlowAcceleration_DoesNotMakeAnySubstepLongerThanItsLimit()
        {
            _definition.WithUpdraft(30000f, 900f).WithMaxSubstep(0.1f);
            FlowWorld world = new FlowWorld(FLOW_COLUMN);
            float3 position = new float3(3.5f, 5f, 0.5f);
            float3 velocity = new float3(0f, -10f, 0f);
            int substeps = _projectileMotion.BeginSubsteps(_definition, false, isFalling: true, ref velocity, out float substepTickFraction);

            for (int index = 0; index < substeps; index++)
            {
                float3 displacement = _projectileMotion.CalculateSubstep(world, position, _definition, ref velocity, substepTickFraction);

                Assert.That(math.length(displacement), Is.LessThanOrEqualTo(_definition.MaxSubstep + TOLERANCE));
                position += displacement;
            }

            Assert.That(velocity.y, Is.EqualTo(900f).Within(0.01f));
        }

        [Test]
        public void Updraft_DoesNotAllowAProjectileToPassThroughTheNextWall()
        {
            FlowWorld world = new FlowWorld(FLOW_COLUMN, FLOW_COLUMN + 1);
            float3 position = new float3(3.25f, 5f, 0.5f);
            float3 velocity = new float3(90f, 0f, 0f);

            bool hasHit = _projectileMotion.MoveThroughVoxels(world, _definition, isFalling: true, ref position, ref velocity, out float3 impact);

            Assert.That(hasHit, Is.True);
            Assert.That(impact.x, Is.EqualTo(4f).Within(TOLERANCE));
            Assert.That(velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void OrdinaryAir_PreservesTheWholeTickGravityAndDisplacement()
        {
            ProjectileDefinition falling = _projectileDefinitionCreator.Create(98, 30f, -12f, 0.05f).WithUpdraft(30f, 9f);

            try
            {
                float3 position = new float3(0.25f, 5f, 0.5f);
                float3 start = position;
                float3 velocity = new float3(30f, 4f, 0f);
                float3 expectedVelocity = velocity + new float3(0f, falling.Gravity * SimulationTime.TICK_DELTA, 0f);
                _projectileMotion.MoveThroughVoxels(new FlowWorld(FLOW_COLUMN), falling, isFalling: true, ref position, ref velocity, out _);

                Assert.That(math.distance(velocity, expectedVelocity), Is.LessThan(TOLERANCE));
                Assert.That(math.distance(position, start + expectedVelocity * SimulationTime.TICK_DELTA), Is.LessThan(TOLERANCE));
            }
            finally
            {
                Object.DestroyImmediate(falling);
            }
        }

        [Test]
        public void CatchUp_MatchesPresentTicksThroughAnUpdraft()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();

            try
            {
                _combatCatalogTestFactory.ApplyBaseline(catalog);
                ProjectileDefinition arrow = catalog.Definitions.ProjectileById(1);
                FlowWorld world = new FlowWorld(FLOW_COLUMN);
                Contexts contexts = new Contexts();
                ProjectileFlight flight = new ProjectileFlight(contexts.game, world, catalog,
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
                    combatActionStateMachine: _combatActionStateMachine,
                    movementStep: _movementStep
                );
                List<GameEntity> targets = new List<GameEntity>();
                GameEntity present = CreateProjectile(contexts, arrow);
                GameEntity past = CreateProjectile(contexts, arrow);

                for (uint tick = 0; tick < 12; tick++)
                    Assert.That(flight.TryFlyAtPresent(present, arrow, targets, tick), Is.True);

                flight.CatchUp(past, arrow, targets, null, 0, 12);

                Assert.That(past.isEnabled, Is.True);
                Assert.That(past.position.Value, Is.EqualTo(present.position.Value));
                Assert.That(past.velocity.Value, Is.EqualTo(present.velocity.Value));

                float3 expectedPosition = new float3(0.25f, 5f, 0.5f);
                float3 expectedVelocity = new float3(30f, 0f, 0f);

                int straightTicks = _projectileFall.StraightTicksOf(arrow, expectedVelocity.x);

                for (int tick = 0; tick < 12; tick++)
                    _projectileMotion.MoveThroughVoxels(world, arrow, tick >= straightTicks, ref expectedPosition, ref expectedVelocity, out _);

                Assert.That(present.position.Value, Is.EqualTo(expectedPosition));
                Assert.That(present.velocity.Value, Is.EqualTo(expectedVelocity));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        private GameEntity CreateProjectile(Contexts contexts, ProjectileDefinition definition)
        {
            GameEntity projectile = contexts.game.CreateEntity();
            projectile.AddPosition(new float3(0.25f, 5f, 0.5f));
            projectile.AddVelocity(new float3(30f, 0f, 0f));
            projectile.AddProjectile(definition.Id, 1u, 1u, 0u, 90u, 1f, 30f);

            return projectile;
        }

        private sealed class FlowWorld : IWorld
        {
            private readonly int _flowColumn;
            private readonly int _wallColumn;

            public FlowWorld(int flowColumn, int wallColumn = int.MaxValue)
            {
                _flowColumn = flowColumn;
                _wallColumn = wallColumn;
            }

            public BlockType GetBlock(int3 position)
            {
                if (position.x == _wallColumn)
                    return BlockType.Stone;

                return position.x == _flowColumn ? BlockType.Updraft : BlockType.Air;
            }

            public bool IsSolid(int3 position)
            {
                return position.x == _wallColumn;
            }

            public bool IsResident(int3 coordinate)
            {
                return true;
            }
        }
    }
}
