using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileFeatureTests
    {
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;
        private const float PROJECTILE_DAMAGE_MULTIPLIER = 1f;

        private const float NO_LAUNCH_SPEED = 0f;
        private const uint SHOOTER_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint RELEASE_TICK = 6u;
        private const float VELOCITY_TOLERANCE = 0.0001f;
        private const float POINT_TOLERANCE = 0.0001f;

        private readonly float3 _shoulderCamera = new float3(0.75f, 1.48f, -2f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private BowWeaponDefinition _bow;
        private ChargedShotCombatEffectData _arrowShot;
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly BowWeaponDefinition.BowWeaponDefinitionCreator _bowWeaponDefinitionCreator;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly ChargedShots _chargedShots;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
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
        private readonly ProjectileAim _projectileAim;
        private readonly ProjectileArcAim _projectileArcAim;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileImpactEmitter _projectileImpactEmitter;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly ProjectileMotion _projectileMotion;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusApplier _statusApplier;
        private readonly StatusRemover _statusRemover;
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
        public ProjectileFeatureTests()
        {
            _actionCharge = _testComposition.Get<ActionCharge>();
            _actionInputRules = _testComposition.Get<ActionInputRules>();
            _actionStepTiming = _testComposition.Get<ActionStepTiming>();
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _bowWeaponDefinitionCreator = _testComposition.Get<BowWeaponDefinition.BowWeaponDefinitionCreator>();
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _chargedShots = _testComposition.Get<ChargedShots>();
            _claimedAimPoint = _testComposition.Get<ClaimedAimPoint>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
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
            _projectileAim = _testComposition.Get<ProjectileAim>();
            _projectileArcAim = _testComposition.Get<ProjectileArcAim>();
            _projectileDamage = _testComposition.Get<ProjectileDamage>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _projectileFall = _testComposition.Get<ProjectileFall>();
            _projectileImpactEmitter = _testComposition.Get<ProjectileImpactEmitter>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
            _projectileMotion = _testComposition.Get<ProjectileMotion>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _statusRemover = _testComposition.Get<StatusRemover>();
            _windupTracking = _testComposition.Get<WindupTracking>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);
            _arrow = _catalog.Definitions.ProjectileById(1).WithRestTicks(0);
            _bow = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            _arrowShot = ArrowShotOf(_bow.Shot);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void MoveThroughVoxels_AppliesGravityAndStopsAtTheFirstWall()
        {
            TestWorld world = new TestWorld(new int3(0, 1, 1));
            float3 position = new float3(0.5f, 1.5f, 0.5f);
            float3 velocity = new float3(0f, 0f, _arrow.Speed);

            bool hit = _projectileMotion.MoveThroughVoxels(world, _arrow, isFalling: true, ref position, ref velocity, out float3 impact);

            Assert.That(hit, Is.True);
            Assert.That(impact.z, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(velocity.y, Is.EqualTo(_arrow.Gravity * SimulationTime.TICK_DELTA).Within(0.0001f));
        }

        [Test]
        public void Advance_UsesTheLowestNetworkIdWhenTwoTargetsOverlap()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog,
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

            CreateProjectile(new float3(0f, 1f, 0f), float3.zero);
            CreateTarget(3u, new float3(0f, 0f, 0f));
            CreateTarget(2u, new float3(0f, 0f, 0f));
            SetTick(1u);

            systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(2u));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
        }

        [Test]
        public void Advance_ChecksTargetsAtEveryConfiguredSubstep()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog,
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

            CreateProjectile(new float3(0f, 1f, 0f), new float3(0f, 0f, 30f));
            CreateTarget(2u, new float3(0f, 0f, 0.4f));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
        }

        [Test]
        public void SpawnRelease_FastForwardMatchesSteppingFromTheClaimedTick_WhenSimulationTickDiffers()
        {
            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            systems.Add(new LaunchChargedShotsSystem(_contexts, new TestWorld(), _catalog, null,
                    actionChargeDependency: _actionCharge,
                    actionInputRulesDependency: _actionInputRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    chargedShotsDependency: _chargedShots,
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
            systems.Initialize();

            GameEntity source = _contexts.game.CreateEntity();
            source.AddNetworkId(1u);
            source.AddPosition(float3.zero);
            source.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            source.AddInput(new InputCommand(
                8u,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1,
                6u
            ));
            source.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Bow,
                    DefinitionId = _bow.Shot.Id,
                    PhaseIndex = (byte)CombatActionPhase.Release,
                    PhaseStartedAtTick = 6u,
                    PhaseEndsAtTick = 9u,
                    ReleasedAtTick = 6u,
                    ActionInstanceId = 1u,
                    RequestId = 1
                }
            );
            SetTick(9u);

            systems.Execute();

            GameEntity projectile = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            InputCommand input = source.input.Value;
            float maximumDistance = _arrowShot.MinSpeed * _arrow.LifetimeTicks * SimulationTime.TICK_DELTA;
            float3 aimPoint = _projectileAim.PointOf(
                new TestWorld(),
                _catalog.Aim,
                float3.zero,
                input,
                maximumDistance
            );
            ProjectileLaunch launch = _projectileLaunchCreator.FromBody(
                new TestWorld(),
                _arrow,
                float3.zero,
                TARGET_HEIGHT,
                aimPoint,
                _lookDirection.Of(input.Yaw, input.Pitch),
                _arrowShot.MinSpeed
            );
            float3 expectedPosition = launch.Position;
            float3 expectedVelocity = launch.Velocity;

            int straightTicks = _projectileFall.StraightTicksOf(_arrow, math.length(launch.Velocity));

            for (int tick = 0; tick < 3; tick++)
                _projectileMotion.MoveThroughVoxels(new TestWorld(), _arrow, tick >= straightTicks, ref expectedPosition, ref expectedVelocity, out _);

            Assert.That(projectile.position.Value, Is.EqualTo(expectedPosition));
            Assert.That(projectile.velocity.Value, Is.EqualTo(expectedVelocity));
            systems.TearDown();
        }

        [Test]
        public void ServerArrow_FliesAtThePointTheShooterSawUnderTheCrosshair()
        {
            Systems systems = BowReleaseSystems(null);
            float3 seenTarget = new float3(_shoulderCamera.x, _shoulderCamera.y, 4f);
            CreateReleasingShooter(float3.zero, ReleaseCommand(seenTarget));
            CreateTarget(TARGET_ID, new float3(_shoulderCamera.x, 0f, 5f));
            SetTick(RELEASE_TICK);

            systems.Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            float3 expected = math.normalize(seenTarget - arrow.position.Value) * _arrowShot.MinSpeed;

            AssertClose(arrow.velocity.Value, expected, VELOCITY_TOLERANCE);
            systems.TearDown();
        }

        [Test]
        public void OwnerArrow_LeavesAlongTheServerArrow_FromTheSameCommand()
        {
            Systems systems = BowReleaseSystems(null);
            InputCommand command = ReleaseCommand(new float3(_shoulderCamera.x, _shoulderCamera.y, 4f));
            CreateReleasingShooter(float3.zero, command);
            CreateTarget(TARGET_ID, new float3(_shoulderCamera.x, 0f, 5f));
            SetTick(RELEASE_TICK);

            systems.Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            GameEntity shooter = _contexts.game.GetEntityWithNetworkId(SHOOTER_ID);
            float charge = _chargedShots.ChargeAtRelease(_bow.Shot, shooter.combatActionState.Value);
            ProjectileLaunch owner = _projectileLaunchCreator.OfChargedShot(
                new TestWorld(),
                _catalog.Aim,
                _arrowShot,
                charge,
                float3.zero,
                TARGET_HEIGHT,
                command
            );

            Assert.That(arrow.position.Value, Is.EqualTo(owner.Position));
            Assert.That(arrow.velocity.Value, Is.EqualTo(owner.Velocity));
            systems.TearDown();
        }

        [Test]
        public void ServerArrow_LeavesFromWhereTheReleaseCommandLeftTheShooter()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(RELEASE_TICK);
            history.Record(new CombatHistoryPose
            {
                NetworkId = SHOOTER_ID,
                Position = new float3(3f, 0f, 0f),
                Rotation = quaternion.identity,
                Hitbox = new BodyHitbox(TARGET_RADIUS, TARGET_HEIGHT),
                IsAlive = true
            });
            Systems systems = BowReleaseSystems(history);
            CreateReleasingShooter(float3.zero, ReleaseCommand(float3.zero));
            SetTick(RELEASE_TICK);

            systems.Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            GameEntity shooter = _contexts.game.GetEntityWithNetworkId(SHOOTER_ID);
            float charge = _chargedShots.ChargeAtRelease(_bow.Shot, shooter.combatActionState.Value);
            ProjectileLaunch fromCommandFeet = _projectileLaunchCreator.OfChargedShot(
                new TestWorld(),
                _catalog.Aim,
                _arrowShot,
                charge,
                float3.zero,
                TARGET_HEIGHT,
                shooter.input.Value
            );

            Assert.That(arrow.position.Value, Is.EqualTo(fromCommandFeet.Position));
            Assert.That(arrow.position.Value.x, Is.LessThan(1f), "Launch is not from the historical pose at x = 3");
            systems.TearDown();
        }

        [Test]
        public void ClaimedAimPoint_OffTheCrosshairRay_GivesWayToTheFirstBlock()
        {
            float3 point = _claimedAimPoint.Resolve(new TestWorld(new int3(0, 1, 6)), ForwardRay(), 10f, new float3(1.5f, 1.5f, 3f));

            AssertClose(point, new float3(0.5f, 1.5f, 6f), POINT_TOLERANCE);
        }

        [Test]
        public void ClaimedAimPoint_OnTheCrosshairRay_IsTaken()
        {
            float3 point = _claimedAimPoint.Resolve(new TestWorld(new int3(0, 1, 6)), ForwardRay(), 10f, new float3(0.5f, 1.5f, 3f));

            AssertClose(point, new float3(0.5f, 1.5f, 3f), POINT_TOLERANCE);
        }

        [Test]
        public void ClaimedAimPoint_BeyondTheRange_StopsAtTheRange()
        {
            float3 point = _claimedAimPoint.Resolve(new TestWorld(), ForwardRay(), 10f, new float3(0.5f, 1.5f, 50f));

            AssertClose(point, new float3(0.5f, 1.5f, 10f), POINT_TOLERANCE);
        }

        [TestCase(0f, 0f, 0f)]
        [TestCase(0.5f, 1.5f, -3f)]
        public void ClaimedAimPoint_MissingOrBehind_AimsAtTheFirstBlock(float x, float y, float z)
        {
            float3 point = _claimedAimPoint.Resolve(new TestWorld(new int3(0, 1, 6)), ForwardRay(), 10f, new float3(x, y, z));

            AssertClose(point, new float3(0.5f, 1.5f, 6f), POINT_TOLERANCE);
        }

        [Test]
        public void CatchUpArrow_StuckInABlock_EmitsImpactEffects()
        {
            ZoneDefinition zone = _catalog.Definitions.ZoneById(1);
            ProjectileDefinition zoneArrow = ArrowWithImpact(true, new SpawnZoneCombatEffectData(zone));
            CombatCatalog catalog = CatalogWithBowShooting(zoneArrow);
            Systems systems = BowReleaseSystems(catalog, new TestWorld(new int3(0, 1, 1)), null);
            CreateReleasingShooter(float3.zero, ReleaseCommand(float3.zero));
            SetTick(RELEASE_TICK + 3u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).count, Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void CatchUpArrow_RespectsHitsCharacters()
        {
            ZoneDefinition zone = _catalog.Definitions.ZoneById(1);
            ProjectileDefinition ghostArrow = ArrowWithImpact(false, new SpawnZoneCombatEffectData(zone));
            CombatCatalog catalog = CatalogWithBowShooting(ghostArrow);
            Systems systems = BowReleaseSystems(catalog, new TestWorld(), null);
            float3 standingInTheWay = new float3(_shoulderCamera.x, 0f, 1.2f);
            CreateReleasingShooter(float3.zero, ReleaseCommand(new float3(_shoulderCamera.x, _shoulderCamera.y, 1.2f)));
            CreateTarget(TARGET_ID, standingInTheWay);
            SetTick(RELEASE_TICK + 3u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).count, Is.EqualTo(0));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1));
            systems.TearDown();
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void LiveArrow_FliesThroughAnInvulnerableTarget()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog,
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
            systems.Initialize();

            GameEntity target = CreateTarget(TARGET_ID, new float3(0.5f, 0f, 1f));
            _statusApplier.Apply(target, _catalog.Definitions.Health.SpawnProtectionStatus, TARGET_ID, 1f, 1u);
            CreateProjectile(new float3(0.5f, 1f, 0.2f), new float3(0f, 0f, _arrow.Speed));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1));
            systems.TearDown();
        }

        [Test]
        public void PlayerArrow_CorrectsShoulderCameraOffset()
        {
            InputCommand input = new InputCommand(
                1u,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1,
                0u,
                new float3(0.75f, 1.48f, -2f)
            );
            ProjectileLaunch launch = _projectileLaunchCreator.OfChargedShot(new TestWorld(), _catalog.Aim, _arrowShot, 0f, float3.zero, TARGET_HEIGHT, input);

            Assert.That(launch.Velocity.x, Is.GreaterThan(0f));
            Assert.That(launch.Velocity.z, Is.GreaterThan(0f));
        }

        [TestCase(2f, 0f)]
        [TestCase(10f, 0f)]
        [TestCase(19f, 0f)]
        [TestCase(12f, 5f)]
        [TestCase(12f, -4f)]
        public void ArrowWithinItsStraightDistance_ArrivesExactlyAtTheAimPoint(float distance, float height)
        {
            float3 aimPoint = new float3(0f, TARGET_HEIGHT + height, distance);
            ProjectileLaunch launch = _projectileLaunchCreator.FromBody(new TestWorld(), _arrow, float3.zero, TARGET_HEIGHT, aimPoint, math.forward(), _arrow.Speed);

            float closest = ClosestFlightDistanceTo(_arrow, launch, aimPoint);

            Assert.That(_arrow.StraightDistance, Is.GreaterThanOrEqualTo(distance), "Test expects range within the straight segment");
            Assert.That(closest, Is.LessThan(0.01f), "Arrow must reach the crosshair rather than pass below");
        }

        [TestCase(6f, 0f)]
        [TestCase(30f, 0f)]
        [TestCase(45f, 3f)]
        [TestCase(35f, -6f)]
        public void CreatureArcAim_LiftsThePointSoTheArcPassesThroughTheTarget(float distance, float height)
        {
            float3 target = new float3(0f, TARGET_HEIGHT + height, distance);
            float3 aimPoint = _projectileArcAim.PointFor(new TestWorld(), _arrow, float3.zero, TARGET_HEIGHT, target);
            float3 chest = _projectileLaunchPoint.AtChestOf(float3.zero, TARGET_HEIGHT);
            ProjectileLaunch launch = _projectileLaunchCreator.FromBody(new TestWorld(), _arrow, float3.zero, TARGET_HEIGHT, aimPoint, aimPoint - chest, _arrow.Speed);

            float closest = ClosestFlightDistanceTo(_arrow, launch, target);

            Assert.That(closest, Is.LessThan(0.15f), "Arc must pass through the target");
        }

        [Test]
        public void StraightTicks_CoverTheStraightDistanceAtLaunchSpeed()
        {
            ProjectileDefinition straight = _projectileDefinitionCreator.Create(97, 30f, -9.8f, 0.05f).WithStraightDistance(20f);

            try
            {
                Assert.That(_projectileFall.StraightTicksOf(straight, 30f), Is.EqualTo(20));
                Assert.That(_projectileFall.StraightTicksOf(straight, 16f), Is.EqualTo(37));
                Assert.That(_projectileFall.StraightTicksOf(straight, 0f), Is.EqualTo(0));
                Assert.That(_projectileFall.VerticalShiftAfter(straight, 30f, 0.5f), Is.EqualTo(0f));
                Assert.That(_projectileFall.VerticalShiftAfter(straight, 30f, 1f), Is.LessThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(straight);
            }
        }

        [Test]
        public void ReflectedArrow_FallsFromItsFirstTick()
        {
            const uint SPAWN_TICK = 10u;
            ProjectileDefinition straight = _projectileDefinitionCreator.Create(97, 30f, -9.8f, 0.05f).WithStraightDistance(20f);
            GameEntity arrow = new Contexts().game.CreateEntity();
            arrow.AddProjectile(straight.Id, 1u, 1u, SPAWN_TICK, SPAWN_TICK + 90u, 1f, 30f);

            try
            {
                uint flownStart = _projectileFall.StartTickOf(straight, arrow);
                arrow.isProjectileReflected = true;
                uint reflectedStart = _projectileFall.StartTickOf(straight, arrow);

                Assert.That(flownStart, Is.EqualTo(SPAWN_TICK + 20u));
                Assert.That(reflectedStart, Is.EqualTo(SPAWN_TICK));
            }
            finally
            {
                Object.DestroyImmediate(straight);
            }
        }

        private float ClosestFlightDistanceTo(ProjectileDefinition projectile, ProjectileLaunch launch, float3 point)
        {
            float3 position = launch.Position;
            float3 velocity = launch.Velocity;
            int straightTicks = _testComposition.Get<ProjectileFall>().StraightTicksOf(projectile, math.length(velocity));
            float closest = float.MaxValue;
            TestWorld world = new TestWorld();

            for (int tick = 0; tick < projectile.LifetimeTicks; tick++)
            {
                float3 previous = position;
                _testComposition.Get<ProjectileMotion>().MoveThroughVoxels(world, projectile, tick >= straightTicks, ref position, ref velocity, out _);
                closest = math.min(closest, DistanceToSegment(point, previous, position));
            }

            return closest;
        }

        [Test]
        public void Advance_ProjectileThatHitsABlock_FiresItsTargetlessEffects()
        {
            ProjectileDefinition trapDart = _catalog.Definitions.ProjectileById(3);
            ZoneDefinition trapZone = _catalog.Definitions.ZoneById(1);

            Assert.That(trapDart, Is.Not.Null, "Catalog lacks trap projectile");
            Assert.That(trapZone, Is.Not.Null, "Catalog lacks trap zone");

            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog,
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
            projectile.AddPosition(new float3(0.5f, 1.5f, 0.5f));
            projectile.AddVelocity(new float3(0f, 0f, trapDart.Speed));
            projectile.AddProjectile(trapDart.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER, NO_LAUNCH_SPEED);
            SetTick(1u);

            systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].zoneSpawnRequest.DefinitionId, Is.EqualTo(trapZone.Id));
            Assert.That(requests[0].zoneSpawnRequest.Position.z, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
        }

        [Test]
        public void Advance_ArrowThatHitsABlock_DoesNotDamageAnyone()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog,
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
            systems.Initialize();

            CreateProjectile(new float3(0.5f, 1.5f, 0.5f), new float3(0f, 0f, _arrow.Speed));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
            systems.TearDown();
        }

        [Test]
        public void Advance_TrapDart_FliesThroughCharacters()
        {
            ProjectileDefinition trapDart = _catalog.Definitions.ProjectileById(3);

            Assert.That(trapDart, Is.Not.Null);
            Assert.That(trapDart.HitsCharacters, Is.False, "Trap projectile must ignore characters");

            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog,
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
            systems.Initialize();

            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(new float3(0f, 1f, 0f));
            projectile.AddVelocity(new float3(0f, 0f, trapDart.Speed));
            projectile.AddProjectile(trapDart.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER, NO_LAUNCH_SPEED);
            CreateTarget(2u, new float3(0f, 0f, 0.4f));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).count, Is.EqualTo(0), "Zone is not placed on a character");
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1), "Projectile keeps flying");
            systems.TearDown();
        }

        [Test]
        public void SmokeScreen_CloudLastsExactlyAsLongAsItsInvulnerability()
        {
            AbilityDefinition smokeScreen = _catalog.Definitions.AbilityById(7);

            Assert.That(smokeScreen, Is.Not.Null, "Catalog lacks smoke screen");

            int invulnerableTicks = 0;
            int invisibleTicks = 0;
            ZoneDefinition cloud = null;

            for (int index = 0; index < smokeScreen.Instructions[0].Effects.Count; index++)
            {
                if (smokeScreen.Instructions[0].Effects[index] is ApplyStatusCombatEffectData applyStatus)
                {
                    StatusDefinition status = applyStatus.Status;

                    if (status.Carries<InvulnerabilityLastingEffectData>())
                        invulnerableTicks = status.DurationTicks;

                    if (status.Carries<InvisibilityLastingEffectData>())
                        invisibleTicks = status.DurationTicks;
                }

                if (smokeScreen.Instructions[0].Effects[index] is SpawnZoneCombatEffectData zone)
                    cloud = zone.Zone;
            }

            Assert.That(invulnerableTicks, Is.GreaterThan(0));
            Assert.That(cloud, Is.Not.Null, "Smoke screen does not create a cloud");
            Assert.That(cloud.EnterEffects.Count, Is.EqualTo(0), "Cloud only provides visuals");
            Assert.That(cloud.StayEffects.Count, Is.EqualTo(0), "Cloud only provides visuals");
            Assert.That(cloud.LifetimeTicks, Is.EqualTo(invulnerableTicks));
            Assert.That(invisibleTicks, Is.GreaterThan(invulnerableTicks), "Smoke must hide longer than it protects");
        }

        private float DistanceToSegment(float3 point, float3 from, float3 to)
        {
            float3 segment = to - from;
            float lengthSquared = math.lengthsq(segment);

            if (lengthSquared <= math.EPSILON)
                return math.distance(point, from);

            float share = math.saturate(math.dot(point - from, segment) / lengthSquared);

            return math.distance(point, from + segment * share);
        }

        private GameEntity CreateProjectile(float3 position, float3 velocity)
        {
            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(position);
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(_arrow.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER, NO_LAUNCH_SPEED);

            return projectile;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(networkId);
            target.AddPosition(position);
            target.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            target.AddHealth(100f, 100f);
            target.AddCombatStatuses(default(CombatStatusBuffer));

            return target;
        }

        private Systems BowReleaseSystems(ICombatHistory history)
        {
            return BowReleaseSystems(_catalog, new TestWorld(), history);
        }

        private Systems BowReleaseSystems(CombatCatalog catalog, IWorld world, ICombatHistory history)
        {
            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog,
                    characterCapabilityRulesDependency: _characterCapabilityRules,
                    windupTrackingDependency: _windupTracking
                ));
            systems.Add(new LaunchChargedShotsSystem(_contexts, world, catalog, history,
                    actionChargeDependency: _actionCharge,
                    actionInputRulesDependency: _actionInputRules,
                    actionStepTimingDependency: _actionStepTiming,
                    actionTriggerClockDependency: _actionTriggerClock,
                    chargedShotsDependency: _chargedShots,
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
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, catalog, livingEntityFinderDependency: _livingEntityFinder));
            systems.Initialize();

            return systems;
        }

        private ProjectileDefinition ArrowWithImpact(bool hitsCharacters, CombatEffectData impactEffect)
        {
            return _projectileDefinitionCreator.Create(_arrow.Id, _arrow.Speed, _arrow.Gravity, _arrow.Radius, impactEffect)
                .WithLifetimeTicks(_arrow.LifetimeTicks)
                .WithMaxSubstep(_arrow.MaxSubstep)
                .WithHitsCharacters(hitsCharacters);
        }

        private CombatCatalog CatalogWithBowShooting(ProjectileDefinition projectile)
        {
            CombatActionDefinition realShot = _bow.Shot;
            ActionInstructionData arrowInstruction = realShot.Instructions[0];
            CombatActionDefinition shot = _combatActionDefinitionCreator.Create(
                realShot.Id,
                new ActionInstructionData(
                    arrowInstruction.Trigger,
                    arrowInstruction.Targeting,
                    new ChargedShotCombatEffectData(
                        projectile,
                        _arrowShot.MinSpeed,
                        _arrowShot.MaxSpeed,
                        _arrowShot.MinDamageMultiplier,
                        _arrowShot.MaxDamageMultiplier
                    )
                )
            )
                .WithWindupTicks(realShot.WindupTicks)
                .WithActiveTicks(realShot.ActiveTicks)
                .WithRecoveryTicks(realShot.RecoveryTicks)
                .WithHoldRules(_actionInputRules.ChargeOf(realShot))
                .WithReleaseRules(new List<ActionReleaseRuleData>(realShot.ReleaseRules).ToArray());
            BowWeaponDefinition bow = _bowWeaponDefinitionCreator.Create(_bow.Id, shot);
            CombatCatalogData definitions = new CombatCatalogData(
                new AbilityDefinition[0],
                new StatusDefinition[0],
                new StatDefinition[0],
                new DamageTypeDefinition[0],
                new WeaponDefinition[] { bow },
                new[] { projectile },
                _catalog.Definitions.Zones,
                _catalog.Definitions.Dodge
            )
                .WithActions(shot);
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            catalog.ApplyDefinitionsForAuthoring(definitions);

            return catalog;
        }

        private ChargedShotCombatEffectData ArrowShotOf(CombatActionDefinition shot)
        {
            foreach (ActionInstructionData instruction in shot.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData arrowShot)
                        return arrowShot;
                }
            }

            return null;
        }

        private GameEntity CreateReleasingShooter(float3 feet, InputCommand command)
        {
            GameEntity shooter = _contexts.game.CreateEntity();
            shooter.AddNetworkId(SHOOTER_ID);
            shooter.AddPosition(feet);
            shooter.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            shooter.AddInput(command);
            shooter.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Bow,
                    DefinitionId = _bow.Shot.Id,
                    PhaseIndex = (byte)CombatActionPhase.Release,
                    PhaseStartedAtTick = RELEASE_TICK,
                    PhaseEndsAtTick = RELEASE_TICK + 1u,
                    ReleasedAtTick = RELEASE_TICK,
                    ActionInstanceId = 1u,
                    RequestId = 1
                }
            );

            return shooter;
        }

        private InputCommand ReleaseCommand(float3 aimPoint)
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
                _shoulderCamera,
                aimPoint
            );
        }

        private CombatAimRay ForwardRay()
        {
            return new CombatAimRay(new float3(0.5f, 1.5f, 0f), new float3(0f, 0f, 1f));
        }

        private void AssertClose(float3 actual, float3 expected, float tolerance)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(tolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(tolerance));
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(tolerance));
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
