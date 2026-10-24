using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileParryAndRestTests
    {
        private const uint SHOOTER_ID = 30u;
        private const uint SECOND_SHOOTER_ID = 40u;
        private const uint DEFENDER_ID = 10u;
        private const uint SECOND_DEFENDER_ID = 20u;
        private const uint START_TICK = 100u;
        private const uint ORIGINAL_SPAWN_TICK = 90u;
        private const uint FLIGHT_END_TICK = 180u;
        private const uint FIRST_KEY = 1u;
        private const uint UNPREDICTED_FLAG = 1u << 31;
        private const ushort ARROW_ID = 1;
        private const ushort GUARD_ID = 2;
        private const ushort PHYSICAL_ID = 3;
        private const ushort REPLY_ID = 4;
        private const int REST_TICKS = 600;
        private const int GUARD_TICKS = 30;
        private const int STAGGER_TICKS = 30;
        private const int BODY_LIMIT = 3;
        private const float HEALTH = 100f;
        private const float ARROW_DAMAGE = 20f;
        private const float POTENCY = 0.5f;
        private const float FLIGHT_SPEED = 12f;
        private const float LAUNCH_SPEED = 24f;
        private const float HIT_DAMAGE = 5f;
        private const float BODY_RADIUS = 0.4f;
        private const float MOVEMENT_RADIUS = 0.2f;
        private const float BODY_HEIGHT = 2f;
        private const float PROJECTILE_RADIUS = 0.1f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float PARRY_SPEED_SHARE = 0.65f;
        private const float REFLECTED_GRAVITY = -4f;
        private const float MAX_BODY_DIRECTION_PARALLAX_DEGREES = 2f;
        private const float MAX_STRAIGHT_REFLECTION_DEGREES = 0.01f;

        private readonly CombatContentHash _contentHash;
        private readonly CombatCatalogValidator _catalogValidator;
        private readonly float3 _shooterFeet = new(0f, 0f, -3f);
        private readonly float3 _incomingPosition = new(0f, 1f, -0.5f);
        private readonly float3 _incomingVelocity = new(0f, 0f, FLIGHT_SPEED);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private DamageTypeDefinition _physical;
        private EffectSetDefinition _reply;
        private StatusDefinition _guard;
        private TestWorld _world;
        private GameEntity _shooter;
        private GameEntity _defender;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly DamageTypeDefinition.DamageTypeDefinitionCreator _damageTypeDefinitionCreator;
        private readonly EffectSetDefinition.EffectSetDefinitionCreator _effectSetDefinitionCreator;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly StatusApplier _statusApplier;
        private readonly StatusDefinition.StatusDefinitionCreator _statusDefinitionCreator;
        private readonly CombatModeRules _combatModeRules = new CombatModeRules();
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ProjectileParryAndRestTests()
        {
            _contentHash = new CombatContentHash(
                new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>()),
                actionInputRuleModulesDependency: _testComposition.Get<ActionInputRuleModules>(),
                actionTriggerModulesDependency: _testComposition.Get<ActionTriggerModules>(),
                combatEffectModulesDependency: _testComposition.Get<CombatEffectModules>(),
                combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>()
            );
            _catalogValidator = new CombatCatalogValidator(
                new CombatDefinitionsValidator(
                    new LastingEffectsValidator(new LastingEffectModules(combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>())),
                    combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(),
                    combatEffectsValidatorDependency: _testComposition.Get<CombatEffectsValidator>(),
                    combatTargetLimitValidatorDependency: _testComposition.Get<CombatTargetLimitValidator>()
                ),
                combatActionValidatorDependency: _testComposition.Get<CombatActionValidator>(),
                combatReferenceValidatorDependency: _testComposition.Get<CombatReferenceValidator>(),
                combatRuntimeCapacityValidatorDependency: _testComposition.Get<CombatRuntimeCapacityValidator>(),
                combatStatusCycleValidatorDependency: _testComposition.Get<CombatStatusCycleValidator>(),
                combatWeaponValidatorDependency: _testComposition.Get<CombatWeaponValidator>()
            );
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _damageTypeDefinitionCreator = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>();
            _effectSetDefinitionCreator = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>();
            _lookDirection = _testComposition.Get<LookDirection>();
            _parryWindowRules = _testComposition.Get<ParryWindowRules>();
            _projectileDamage = _testComposition.Get<ProjectileDamage>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _statusDefinitionCreator = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)START_TICK);
            _world = new TestWorld();
            _physical = _damageTypeDefinitionCreator.Create(PHYSICAL_ID);
            _reply = _effectSetDefinitionCreator.Create(REPLY_ID, new StaggerCombatEffectData(STAGGER_TICKS));
            _guard = _statusDefinitionCreator.Create(GUARD_ID, GUARD_TICKS, 1)
                .WithLastingEffects(new ParryWindowLastingEffectData(_reply));
            _arrow = CreateArrow(new DamageCombatEffectData(ARROW_DAMAGE, _physical));
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            ApplyDefinitions();
            _shooter = CreateCombatant(SHOOTER_ID, _shooterFeet, false);
            _defender = CreateCombatant(DEFENDER_ID, float3.zero, true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_arrow);
            Object.DestroyImmediate(_guard);
            Object.DestroyImmediate(_reply);
            Object.DestroyImmediate(_physical);
        }

        [Test]
        public void OpenGuard_ReflectsWithANewSourceAndKeyButPreservesTheShot()
        {
            OpenGuard();
            GameEntity original = CreateIncoming(FIRST_KEY);

            Advance();
            ApplyDamage();
            FinishRest();

            GameEntity reflected = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            Assert.That(original.isEnabled, Is.False);
            Assert.That(reflected, Is.Not.SameAs(original));
            AssertReflectedShot(reflected);
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH));
            Assert.That(_parryWindowRules.UntilTick(_defender, _catalog.Definitions), Is.Zero);
            Assert.That(_parryWindowRules.CaughtAtTick(_defender), Is.EqualTo(START_TICK));
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.Zero);
            Assert.That(_contexts.game.GetGroup(GameMatcher.ParryReplyRequest).count, Is.Zero);
            Assert.That(_shooter.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
            AssertEarlyParryEvent();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CurrentDefenderAim_WithShoulderCamera_ReflectsTowardTheCrosshair(bool isLateGuard)
        {
            float3 camera = new(0.75f, 1.5f, -2f);
            float yaw = math.PI * 0.5f;
            float3 aimPoint = camera + _lookDirection.Of(yaw, 0f) * 5.5f;
            SetDefenderAim(camera, yaw, 0f, aimPoint);
            _shooter.ReplacePosition(new float3(-20f, 3f, -30f));

            GameEntity reflected = ReflectWithGuard(isLateGuard);

            AssertVelocityToward(reflected, aimPoint, FLIGHT_SPEED * PARRY_SPEED_SHARE);
            Assert.That(reflected.velocity.Value.x, Is.GreaterThan(0f));
            Assert.That(reflected.velocity.Value.z, Is.LessThan(-1f), "The contact must converge with the shoulder-camera ray.");
            Assert.That(reflected.projectile.LaunchSpeed, Is.EqualTo(LAUNCH_SPEED));
            Assert.That(reflected.projectile.DamageMultiplier, Is.EqualTo(POTENCY));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CurrentDefenderPitch_ChangesTheReflectedVerticalDirection(bool isLateGuard)
        {
            float3 camera = new(0f, 1f, 0f);
            float yaw = math.PI * 0.5f;
            float pitch = -0.4f;
            float3 aimPoint = camera + _lookDirection.Of(yaw, pitch) * 5f;
            SetDefenderAim(camera, yaw, pitch, aimPoint);

            GameEntity reflected = ReflectWithGuard(isLateGuard);

            AssertVelocityToward(reflected, aimPoint, FLIGHT_SPEED * PARRY_SPEED_SHARE);
            Assert.That(reflected.velocity.Value.y, Is.GreaterThan(2f));
        }

        [Test]
        public void GuardOpenedAfterFlight_UsesTheDefendersLatestCommand()
        {
            SetDefenderAim(new float3(0f, 1f, 0f), math.PI, 0f, new float3(0f, 1f, -8f));
            CreateIncoming(FIRST_KEY);
            Advance();
            float3 aimPoint = new(7f, 1.2f, 0f);
            SetDefenderAim(new float3(0f, 1.2f, 0f), math.PI * 0.5f, 0f, aimPoint);
            ApplyLateGuard();

            GameEntity reflected = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();

            AssertVelocityToward(reflected, aimPoint, FLIGHT_SPEED * PARRY_SPEED_SHARE);
        }

        [TestCase(0.35f)]
        [TestCase(0.8f)]
        public void ConfiguredParrySpeedShare_SlowsTheCurrentSpeedAndPreservesTheOriginalDamageReference(float share)
        {
            _arrow.WithParrySpeedShare(share);
            SetDefenderAim(new float3(0f, 1f, 0f), math.PI * 0.5f, 0f, new float3(8f, 1f, 0f));

            GameEntity reflected = ReflectWithGuard(false);

            Assert.That(math.length(reflected.velocity.Value), Is.EqualTo(FLIGHT_SPEED * share).Within(POSITION_TOLERANCE));
            Assert.That(reflected.projectile.LaunchSpeed, Is.EqualTo(LAUNCH_SPEED));
            Assert.That(reflected.projectile.LifetimeEndsAtTick, Is.EqualTo(FLIGHT_END_TICK));
            Assert.That(reflected.projectile.DamageMultiplier, Is.EqualTo(POTENCY));
            float expectedDamageShare = FLIGHT_SPEED * share / LAUNCH_SPEED;
            Assert.That(
                _projectileDamage.SpeedShareOf(reflected.projectile.LaunchSpeed, reflected.velocity.Value),
                Is.EqualTo(expectedDamageShare).Within(POSITION_TOLERANCE));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DefenderAim_CannotSelectAPointBehindTheFirstWorldBlock(bool isValidClaim)
        {
            float3 camera = new(0.5f, 1.5f, 0.5f);
            float3 claim = isValidClaim ? new float3(10.5f, 1.5f, 0.5f) : new float3(-20f, 5f, 30f);
            SetDefenderAim(camera, math.PI * 0.5f, 0f, claim);
            _world.SolidCell = new int3(3, 1, 0);

            GameEntity reflected = ReflectWithGuard(false);

            AssertVelocityToward(reflected, new float3(3f, 1.5f, 0.5f), FLIGHT_SPEED * PARRY_SPEED_SHARE);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Reflection_LeavesStraightAtTheDefendersAimPoint_WithoutArcCompensation(bool isLateGuard)
        {
            Object.DestroyImmediate(_arrow);
            _arrow = _projectileDefinitionCreator.Create(ARROW_ID, FLIGHT_SPEED, REFLECTED_GRAVITY, PROJECTILE_RADIUS,
                new DamageCombatEffectData(ARROW_DAMAGE, _physical)).WithRestTicks(REST_TICKS);
            ApplyDefinitions();
            float3 camera = new(0.6f, 1.1f, 0f);
            float3 aimPoint = camera + new float3(3f, 0f, 0f);
            SetDefenderAim(camera, math.PI * 0.5f, 0f, aimPoint);

            GameEntity reflected = ReflectWithGuard(isLateGuard);

            float3 straight = math.normalize(aimPoint - reflected.position.Value);
            float3 actual = math.normalize(reflected.velocity.Value);
            float offStraightDegrees = math.degrees(math.acos(math.clamp(math.dot(straight, actual), -1f, 1f)));
            Assert.That(offStraightDegrees, Is.LessThan(MAX_STRAIGHT_REFLECTION_DEGREES), "Deflection rises above the line to the aim point by " + offStraightDegrees + "°");
            float3 incomingAtContact = _incomingVelocity + new float3(0f, REFLECTED_GRAVITY * SimulationTime.TICK_DELTA, 0f);
            float expectedSpeed = math.length(incomingAtContact) * PARRY_SPEED_SHARE;
            Assert.That(math.length(reflected.velocity.Value), Is.EqualTo(expectedSpeed).Within(POSITION_TOLERANCE));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingDefenderInput_UsesItsCurrentBodyDirection(bool isLateGuard)
        {
            _defender.ReplaceRotation(quaternion.RotateY(math.PI * 0.5f));

            GameEntity reflected = ReflectWithGuard(isLateGuard);

            float sidewaysDegrees = math.degrees(math.atan2(math.abs(reflected.velocity.Value.z), reflected.velocity.Value.x));
            Assert.That(reflected.velocity.Value.x, Is.GreaterThan(FLIGHT_SPEED * PARRY_SPEED_SHARE * 0.99f));
            Assert.That(sidewaysDegrees, Is.LessThan(MAX_BODY_DIRECTION_PARALLAX_DEGREES));
            Assert.That(math.length(reflected.velocity.Value), Is.EqualTo(FLIGHT_SPEED * PARRY_SPEED_SHARE).Within(POSITION_TOLERANCE));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ShortRemainingRange_WithARearCamera_DoesNotAimBehindTheContact(bool isLateGuard)
        {
            Object.DestroyImmediate(_arrow);
            _arrow = _projectileDefinitionCreator.Create(ARROW_ID, FLIGHT_SPEED, REFLECTED_GRAVITY, PROJECTILE_RADIUS,
                new DamageCombatEffectData(ARROW_DAMAGE, _physical)).WithRestTicks(REST_TICKS).WithParrySpeedShare(0.05f);
            ApplyDefinitions();
            float3 camera = new(0f, 1.5f, -6f);
            SetDefenderAim(camera, 0f, 0f, new float3(0f, 1.5f, 15f));

            GameEntity reflected = ReflectWithGuard(isLateGuard);

            Assert.That(reflected.velocity.Value.z, Is.GreaterThan(0f));
            Assert.That(math.length(reflected.velocity.Value), Is.LessThan(FLIGHT_SPEED));
        }

        [Test]
        public void DefaultParrySpeedShare_IsConfigurableAndValid()
        {
            Assert.That(_arrow.ParrySpeedShare, Is.EqualTo(PARRY_SPEED_SHARE));
            Assert.That(ProjectileValidationErrors(), Is.Empty);
        }

        [TestCase(0.01f)]
        [TestCase(PARRY_SPEED_SHARE)]
        [TestCase(1f)]
        public void FinitePositiveParrySpeedShareUpToOne_IsValid(float share)
        {
            _arrow.WithParrySpeedShare(share);

            Assert.That(ProjectileValidationErrors(), Is.Empty);
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(1.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void InvalidParrySpeedShare_IsRejectedBeforeGameplay(float share)
        {
            _arrow.WithParrySpeedShare(share);

            Assert.That(ProjectileValidationErrors(), Is.Not.Empty);
        }

        [Test]
        public void ParrySpeedShare_ParticipatesInTheCombatContentHash()
        {
            ulong before = _contentHash.Compute(_catalog.Definitions, _catalog.Aim);
            _arrow.WithParrySpeedShare(0.4f);
            ulong after = _contentHash.Compute(_catalog.Definitions, _catalog.Aim);

            Assert.That(after, Is.Not.EqualTo(before));
        }

        [Test]
        public void ReflectedArrow_CanDamageTheOriginalShooter()
        {
            SetDefenderAim(new float3(0f, 1f, 0f), math.PI, 0f, _shooterFeet + math.up());
            OpenGuard();
            CreateIncoming(FIRST_KEY);
            Advance();
            GameEntity reflected = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();

            for (uint tick = START_TICK + 1u; tick < START_TICK + 15u; tick++)
            {
                SetTick(tick);
                Advance();
                ApplyDamage();
                FinishRest();
                CleanDamage();
            }

            Assert.That(_shooter.health.Current, Is.EqualTo(HEALTH - HIT_DAMAGE * PARRY_SPEED_SHARE).Within(POSITION_TOLERANCE));
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH));
            Assert.That(reflected.projectile.SourceNetworkId, Is.EqualTo(DEFENDER_ID));
            Assert.That(reflected.projectileResting.SurfaceNetworkId, Is.EqualTo(SHOOTER_ID));
            Assert.That(_shooter.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OneGuardWindow_CatchesTheLowestKeyAndOnlyOneOfTwoArrowsInTheSameTick(bool reverseCreation)
        {
            OpenGuard();

            if (reverseCreation)
            {
                CreateIncoming(FIRST_KEY + 1u);
                CreateIncoming(FIRST_KEY);
            }
            else
            {
                CreateIncoming(FIRST_KEY);
                CreateIncoming(FIRST_KEY + 1u);
            }

            Advance();
            ApplyDamage();
            FinishRest();

            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - HIT_DAMAGE));
            Assert.That(CountProjectilesFrom(DEFENDER_ID), Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileResting).count, Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileResting).GetSingleEntity().projectile.PredictionKey,
                Is.EqualTo(FIRST_KEY + 1u));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ParryReplyRequest).count, Is.Zero);
            AssertEarlyParryEvent();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpenGuard_ChoosesTheLowestSourceRegardlessOfProjectileCreationOrder(bool reverseCreation)
        {
            CreateCombatant(SECOND_SHOOTER_ID, new float3(5f, 0f, -3f), false);
            OpenGuard();

            if (reverseCreation)
            {
                CreateIncomingFrom(SECOND_SHOOTER_ID, 1f);
                CreateIncomingFrom(SHOOTER_ID, POTENCY);
            }
            else
            {
                CreateIncomingFrom(SHOOTER_ID, POTENCY);
                CreateIncomingFrom(SECOND_SHOOTER_ID, 1f);
            }

            Advance();
            ApplyDamage();
            FinishRest();

            AssertLowestSourceWasReflected();
            AssertEarlyParryEvent();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LateGuard_ChoosesTheLowestSourceRegardlessOfDamageRequestCreationOrder(bool reverseCreation)
        {
            CreateCombatant(SECOND_SHOOTER_ID, new float3(5f, 0f, -3f), false);

            if (reverseCreation)
            {
                CreateIncomingFrom(SECOND_SHOOTER_ID, 1f);
                Advance();
                CreateIncomingFrom(SHOOTER_ID, POTENCY);
                Advance();
            }
            else
            {
                CreateIncomingFrom(SHOOTER_ID, POTENCY);
                Advance();
                CreateIncomingFrom(SECOND_SHOOTER_ID, 1f);
                Advance();
            }

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(2));
            _contexts.game.CreateEntity().AddStatusApplyRequest(DEFENDER_ID, DEFENDER_ID, GUARD_ID, 1f, 0u);

            new ApplyStatusRequestsSystem(_contexts, _catalog,
                statusApplierDependency: _statusApplier,
                statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
            ).Execute();
            ApplyDamage();
            FinishRest();

            AssertLowestSourceWasReflected();
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileParriedEvent).count, Is.Zero);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageParried).count, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(REST_TICKS)]
        public void GuardAppliedAfterFlightInTheSameTick_ReflectsTheRecordedImpact(int restTicks)
        {
            _arrow.WithRestTicks(restTicks);
            GameEntity original = CreateIncoming(FIRST_KEY);
            Advance();
            GameEntity damage = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetSingleEntity();
            Assert.That(original.hasProjectileImpact, Is.True);
            Assert.That(original.projectileImpact.Value, Is.EqualTo(damage.damageRequest.EffectBatchId));
            _contexts.game.CreateEntity().AddStatusApplyRequest(DEFENDER_ID, DEFENDER_ID, GUARD_ID, 1f, 0u);

            new ApplyStatusRequestsSystem(_contexts, _catalog,
                statusApplierDependency: _statusApplier,
                statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
            ).Execute();
            ApplyDamage();
            FinishRest();

            Assert.That(original.isEnabled, Is.False);
            Assert.That(damage.isDamageParried, Is.True);
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH));
            AssertReflectedShot(_contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity());
            Assert.That(_contexts.game.GetGroup(GameMatcher.ParryReplyRequest).count, Is.Zero);
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileParriedEvent).count, Is.Zero);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageParried).count, Is.EqualTo(1));
        }

        [Test]
        public void GuardAppliedAfterFlight_ParriesAllDamageEffectsOfTheSameArrow()
        {
            Object.DestroyImmediate(_arrow);
            _arrow = CreateArrow(
                new DamageCombatEffectData(ARROW_DAMAGE, _physical),
                new DamageCombatEffectData(ARROW_DAMAGE, _physical)
            );
            ApplyDefinitions();
            CreateIncoming(FIRST_KEY);
            Advance();
            GameEntity[] damage = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();
            Assert.That(damage.Length, Is.EqualTo(2));
            Assert.That(damage[0].damageRequest.EffectBatchId, Is.EqualTo(damage[1].damageRequest.EffectBatchId));
            _contexts.game.CreateEntity().AddStatusApplyRequest(DEFENDER_ID, DEFENDER_ID, GUARD_ID, 1f, 0u);

            new ApplyStatusRequestsSystem(_contexts, _catalog,
                statusApplierDependency: _statusApplier,
                statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
            ).Execute();
            ApplyDamage();
            FinishRest();

            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH));
            Assert.That(damage[0].isDamageParried, Is.True);
            Assert.That(damage[1].isDamageParried, Is.True);
            Assert.That(CountProjectilesFrom(DEFENDER_ID), Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileParriedEvent).count, Is.Zero);
        }

        [TestCase(CombatSourceKind.Action)]
        [TestCase(CombatSourceKind.Ability)]
        public void MeleeOrAbilityParry_StillRepliesWithTheConfiguredStagger(CombatSourceKind sourceKind)
        {
            OpenGuard();
            _contexts.game.CreateEntity().AddDamageRequest(
                DEFENDER_ID, SHOOTER_ID, ARROW_DAMAGE, sourceKind,
                1, 0, PHYSICAL_ID, START_TICK, 0u, false
            );
            ApplyDamage();
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ParryReplyRequest).count, Is.EqualTo(1));
            SetTick(START_TICK + 1u);

            new EmitParryRepliesSystem(_contexts, _catalog,
                combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()
            ).Execute();
            new ApplyStaggerRequestsSystem(_contexts, _catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>()).Execute();

            Assert.That(_shooter.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
            Assert.That(_shooter.combatActionState.Value.PhaseEndsAtTick, Is.EqualTo(START_TICK + 1u + STAGGER_TICKS));
        }

        [Test]
        public void BlockContact_StaysAtTheImpactPointForSixHundredTicks()
        {
            _world.SolidCell = new int3(0, 1, 1);
            GameEntity arrow = CreateProjectile(FIRST_KEY, new float3(0.5f, 1.5f, 0.8f), _incomingVelocity);
            Advance();
            FinishRest();
            float3 contact = arrow.position.Value;
            Assert.That(contact.z, Is.EqualTo(1f).Within(POSITION_TOLERANCE));
            Assert.That(arrow.projectileResting.SurfaceNetworkId, Is.Zero);
            Assert.That(arrow.projectileResting.LocalPosition, Is.EqualTo(contact));
            Assert.That(arrow.projectileResting.UntilTick, Is.EqualTo(START_TICK + REST_TICKS));
            SetTick(START_TICK + REST_TICKS - 1u);

            Advance();
            FinishRest();

            Assert.That(arrow.isEnabled, Is.True);
            Assert.That(arrow.position.Value, Is.EqualTo(contact));
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.Zero);
            SetTick(START_TICK + REST_TICKS);
            FinishRest();
            Assert.That(arrow.isEnabled, Is.False);
        }

        [Test]
        public void BodyContact_KeepsItsLocalAnchorAndNeverAppliesDamageAgain()
        {
            quaternion rotation = quaternion.RotateY(math.PI * 0.5f);
            _defender.ReplaceRotation(rotation);
            GameEntity arrow = CreateIncoming(FIRST_KEY);
            Advance();
            ApplyDamage();
            FinishRest();
            CleanDamage();
            float3 contact = arrow.position.Value;
            float3 localPosition = math.mul(math.inverse(rotation), contact - _defender.position.Value);
            float3 localDirection = math.mul(math.inverse(rotation), new float3(0f, 0f, 1f));
            Assert.That(arrow.projectileResting.SurfaceNetworkId, Is.EqualTo(DEFENDER_ID));
            Assert.That(arrow.projectileResting.LocalPosition, Is.EqualTo(localPosition));
            Assert.That(arrow.projectileResting.LocalDirection, Is.EqualTo(localDirection));
            _defender.ReplacePosition(new float3(10f, 2f, 4f));
            _defender.ReplaceRotation(quaternion.identity);

            for (uint tick = START_TICK + 1u; tick < START_TICK + 10u; tick++)
            {
                SetTick(tick);
                Advance();
                ApplyDamage();
                FinishRest();
                CleanDamage();
            }

            Assert.That(arrow.position.Value, Is.EqualTo(contact));
            Assert.That(arrow.projectileResting.LocalPosition, Is.EqualTo(localPosition));
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - HIT_DAMAGE));
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.Zero);
            Assert.That(arrow.hasProjectileImpact, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LostOrDeadSurface_RemovesItsRestingArrow(bool isDestroyed)
        {
            GameEntity arrow = CreateIncoming(FIRST_KEY);
            Advance();
            ApplyDamage();
            FinishRest();

            if (isDestroyed)
                _defender.Destroy();
            else
            {
                _defender.ReplaceHealth(0f, HEALTH);
                new MarkDeadSystem(_contexts, _catalog, combatActionStateMachine: _combatActionStateMachine).Execute();
            }

            FinishRest();

            Assert.That(arrow.isEnabled, Is.False);
        }

        [Test]
        public void LethalArrowContact_IsRemovedAfterHealthInTheSameTick()
        {
            _defender.ReplaceHealth(HIT_DAMAGE, HEALTH);
            GameEntity arrow = CreateIncoming(FIRST_KEY);

            Advance();
            ApplyDamage();
            FinishRest();

            Assert.That(_defender.isDead, Is.True);
            Assert.That(arrow.isEnabled, Is.False);
        }

        [Test]
        public void ZeroRestTicks_DealsDamageAndDisappearsAtTheEndOfTheContactTick()
        {
            _arrow.WithRestTicks(0);
            GameEntity arrow = CreateIncoming(FIRST_KEY);
            Advance();
            Assert.That(arrow.isEnabled, Is.True, "Health still needs the contact for a window opened by Status in this tick.");

            ApplyDamage();
            FinishRest();

            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - HIT_DAMAGE));
            Assert.That(arrow.isEnabled, Is.False);
        }

        [Test]
        public void FourthBodyHit_ReplacesTheOldestArrowButAllFourHitsDealDamage()
        {
            GameEntity[] arrows = new GameEntity[BODY_LIMIT + 1];

            for (int index = 0; index < arrows.Length; index++)
            {
                SetTick(START_TICK + (uint)index);
                arrows[index] = CreateIncoming(FIRST_KEY + (uint)index);
                Advance();
                ApplyDamage();
                FinishRest();
                CleanDamage();
            }

            AssertBodyLimit(arrows);
        }

        [Test]
        public void FourthBodyHitInTheSameTick_ReplacesTheOldestContact()
        {
            GameEntity[] arrows = new GameEntity[BODY_LIMIT + 1];

            for (int index = 0; index < arrows.Length; index++)
                arrows[index] = CreateIncoming(FIRST_KEY + (uint)index);

            Advance();
            ApplyDamage();
            FinishRest();

            AssertBodyLimit(arrows);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FourShootersInTheSameTick_RetainTheirThreeLatestContacts(bool reverseCreation)
        {
            uint[] sources = new[] { SHOOTER_ID, SECOND_SHOOTER_ID, SECOND_SHOOTER_ID + 10u, SECOND_SHOOTER_ID + 20u };

            for (int index = 1; index < sources.Length; index++)
                CreateCombatant(sources[index], new float3(index * 5f, 0f, -3f), false);

            for (int index = 0; index < sources.Length; index++)
            {
                int sourceIndex = reverseCreation ? sources.Length - 1 - index : index;
                CreateIncomingFrom(sources[sourceIndex], POTENCY);
            }

            Advance();
            ApplyDamage();
            FinishRest();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileResting).count, Is.EqualTo(BODY_LIMIT));
            Assert.That(CountProjectilesFrom(sources[0]), Is.Zero);

            for (int index = 1; index < sources.Length; index++)
                Assert.That(CountProjectilesFrom(sources[index]), Is.EqualTo(1));

            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - sources.Length * HIT_DAMAGE));
        }

        [Test]
        public void BodyLimit_IsIndependentForTwoTargets()
        {
            GameEntity second = CreateCombatant(SECOND_DEFENDER_ID, new float3(5f, 0f, 0f), true);

            for (int index = 0; index < BODY_LIMIT; index++)
            {
                SetTick(START_TICK + (uint)index);
                CreateIncoming(FIRST_KEY + (uint)index);
                CreateProjectile(FIRST_KEY + BODY_LIMIT + (uint)index, _incomingPosition + second.position.Value, _incomingVelocity);
                Advance();
                ApplyDamage();
                FinishRest();
                CleanDamage();
            }

            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileResting).count, Is.EqualTo(BODY_LIMIT * 2));
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - BODY_LIMIT * HIT_DAMAGE));
            Assert.That(second.health.Current, Is.EqualTo(HEALTH - BODY_LIMIT * HIT_DAMAGE));
        }

        private ProjectileDefinition CreateArrow(params CombatEffectData[] effects)
        {
            return _projectileDefinitionCreator.Create(ARROW_ID, FLIGHT_SPEED, 0f, PROJECTILE_RADIUS, effects)
                .WithRestTicks(REST_TICKS)
                .WithMaxRestingOnBody(BODY_LIMIT);
        }

        private void ApplyDefinitions()
        {
            CombatCatalogData definitions = new(
                Array.Empty<AbilityDefinition>(), new[] { _guard }, Array.Empty<StatDefinition>(),
                new[] { _physical }, Array.Empty<WeaponDefinition>(), new[] { _arrow }
            );
            _catalog.ApplyDefinitionsForAuthoring(definitions.WithEffectSets(_reply));
        }

        private List<string> ProjectileValidationErrors()
        {
            List<string> errors = new List<string>();
            _catalogValidator.TryValidate(_catalog.Definitions, _catalog.Aim, errors);

            return errors;
        }

        private GameEntity CreateCombatant(uint networkId, float3 feet, bool isPlayer)
        {
            GameEntity combatant = _contexts.game.CreateEntity();
            combatant.AddNetworkId(networkId);
            combatant.isPlayer = isPlayer;
            combatant.isMob = isPlayer == false;
            combatant.AddPosition(feet);
            combatant.AddRotation(quaternion.identity);
            combatant.AddVelocity(float3.zero);
            combatant.AddCapsuleShape(MOVEMENT_RADIUS, BODY_HEIGHT);
            combatant.AddBodyHitbox(new BodyHitbox(BODY_RADIUS, BODY_HEIGHT));
            combatant.AddHealth(HEALTH, HEALTH);
            combatant.AddCombatStatuses(default);
            combatant.AddCombatActionState(_combatActionStateMachine.Idle);

            return combatant;
        }

        private GameEntity CreateIncoming(uint key)
        {
            return CreateProjectile(key, _incomingPosition, _incomingVelocity);
        }

        private void CreateIncomingFrom(uint sourceNetworkId, float potency)
        {
            GameEntity arrow = CreateIncoming(FIRST_KEY);
            arrow.ReplaceProjectile(ARROW_ID, sourceNetworkId, FIRST_KEY, ORIGINAL_SPAWN_TICK, FLIGHT_END_TICK, potency, LAUNCH_SPEED);
        }

        private GameEntity CreateProjectile(uint key, float3 position, float3 velocity)
        {
            GameEntity arrow = _contexts.game.CreateEntity();
            arrow.AddPosition(position);
            arrow.AddVelocity(velocity);
            arrow.AddProjectile(ARROW_ID, SHOOTER_ID, key, ORIGINAL_SPAWN_TICK, FLIGHT_END_TICK, POTENCY, LAUNCH_SPEED);

            return arrow;
        }

        private void OpenGuard()
        {
            _statusApplier.Apply(_defender, _guard, DEFENDER_ID, 1f, (uint)_contexts.game.simulationTick.Value);
        }

        private void SetDefenderAim(float3 camera, float yaw, float pitch, float3 aimPoint)
        {
            InputCommand input = new InputCommand(START_TICK, float2.zero, yaw, pitch, false)
            {
                CameraPosition = camera,
                AimPoint = aimPoint
            };
            _defender.ReplaceInput(input);
        }

        private GameEntity ReflectWithGuard(bool isLateGuard)
        {
            if (isLateGuard == false)
                OpenGuard();

            CreateIncoming(FIRST_KEY);
            Advance();

            if (isLateGuard)
                ApplyLateGuard();
            else
            {
                ApplyDamage();
                FinishRest();
            }

            return _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
        }

        private void ApplyLateGuard()
        {
            _contexts.game.CreateEntity().AddStatusApplyRequest(DEFENDER_ID, DEFENDER_ID, GUARD_ID, 1f, 0u);
            new ApplyStatusRequestsSystem(_contexts, _catalog,
                statusApplierDependency: _statusApplier,
                statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
            ).Execute();
            ApplyDamage();
            FinishRest();
        }

        private void AssertVelocityToward(GameEntity reflected, float3 aimPoint, float speed)
        {
            float3 offset = aimPoint - reflected.position.Value;
            float3 expected = offset / math.length(offset) * speed;
            Assert.That(math.distance(reflected.velocity.Value, expected), Is.LessThan(POSITION_TOLERANCE));
        }

        private void Advance()
        {
            new AdvanceProjectilesSystem(_contexts, _world, _catalog,
                claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(),
                combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                lookDirectionDependency: _lookDirection,
                parryWindowRulesDependency: _parryWindowRules,
                playerInteractionDependency: _testComposition.Get<PlayerInteraction>(),
                projectileDamageDependency: _projectileDamage,
                projectileFallDependency: _testComposition.Get<ProjectileFall>(),
                projectileImpactEmitterDependency: _testComposition.Get<ProjectileImpactEmitter>(),
                projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(),
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>(),
                projectilePredictionKeyDependency: _testComposition.Get<ProjectilePredictionKey>(),
                statusRemoverDependency: _testComposition.Get<StatusRemover>(),
                combatActionStateMachineDependency: _combatActionStateMachine,
                movementStepDependency: _movementStep
            ).Execute();
        }

        private void ApplyDamage()
        {
            new ValidateDamageRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()).Execute();
            new FilterDamageByPvPSystem(_contexts, playerInteractionDependency: _testComposition.Get<PlayerInteraction>()).Execute();
            new FilterParriedDamageSystem(_contexts, _world, _catalog,
                claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(),
                combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(),
                lookDirectionDependency: _lookDirection,
                parryWindowRulesDependency: _parryWindowRules,
                playerInteractionDependency: _testComposition.Get<PlayerInteraction>(),
                projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(),
                projectilePredictionKeyDependency: _testComposition.Get<ProjectilePredictionKey>(),
                statusRemoverDependency: _testComposition.Get<StatusRemover>(),
                combatActionStateMachine: _combatActionStateMachine,
                movementStep: _movementStep
            ).Execute();
            new FilterInvulnerableDamageSystem(_contexts, _catalog, combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>()).Execute();
            new ApplyDamageSystem(_contexts, _catalog,
                combatDamageDependency: _testComposition.Get<CombatDamage>(),
                combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                combatModeRules: _combatModeRules
            ).Execute();
            new MarkDeadSystem(_contexts, _catalog, combatActionStateMachine: _combatActionStateMachine).Execute();
        }

        private void FinishRest()
        {
            new ExpireRestingProjectilesSystem(_contexts, _catalog, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()).Execute();
        }

        private void CleanDamage()
        {
            new CleanupDamageRequestsSystem(_contexts).Cleanup();
        }

        private void SetTick(uint tick)
        {
            _contexts.game.ReplaceSimulationTick((int)tick);
        }

        private void AssertReflectedShot(GameEntity reflected)
        {
            Assert.That(reflected.isProjectileReflected, Is.True);
            Assert.That(reflected.projectile.SourceNetworkId, Is.EqualTo(DEFENDER_ID));
            Assert.That(reflected.projectile.PredictionKey, Is.Not.EqualTo(FIRST_KEY));
            Assert.That(reflected.projectile.PredictionKey & UNPREDICTED_FLAG, Is.Not.Zero);
            Assert.That(math.length(reflected.velocity.Value), Is.EqualTo(FLIGHT_SPEED * PARRY_SPEED_SHARE).Within(POSITION_TOLERANCE));
            Assert.That(reflected.velocity.Value.z, Is.GreaterThan(0f), "Without input the defender uses its present body direction.");
            Assert.That(reflected.projectile.DefinitionId, Is.EqualTo(ARROW_ID));
            Assert.That(reflected.projectile.DamageMultiplier, Is.EqualTo(POTENCY));
            Assert.That(reflected.projectile.LaunchSpeed, Is.EqualTo(LAUNCH_SPEED));
            Assert.That(reflected.projectile.SpawnTick, Is.EqualTo(START_TICK));
            Assert.That(reflected.projectile.LifetimeEndsAtTick, Is.EqualTo(FLIGHT_END_TICK));
            Assert.That(reflected.hasProjectileResting, Is.False);
        }

        private int CountProjectilesFrom(uint sourceNetworkId)
        {
            int count = 0;

            foreach (GameEntity projectile in _contexts.game.GetGroup(GameMatcher.Projectile).GetEntities())
            {
                if (projectile.projectile.SourceNetworkId == sourceNetworkId)
                    count++;
            }

            return count;
        }

        private void AssertBodyLimit(GameEntity[] arrows)
        {
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileResting).count, Is.EqualTo(BODY_LIMIT));
            Assert.That(arrows[0].isEnabled, Is.False);

            for (int index = 1; index < arrows.Length; index++)
                Assert.That(arrows[index].isEnabled, Is.True);

            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - arrows.Length * HIT_DAMAGE));
        }

        private void AssertLowestSourceWasReflected()
        {
            Assert.That(_defender.health.Current, Is.EqualTo(HEALTH - HIT_DAMAGE / POTENCY));
            Assert.That(CountProjectilesFrom(DEFENDER_ID), Is.EqualTo(1));
            GameEntity resting = _contexts.game.GetGroup(GameMatcher.ProjectileResting).GetSingleEntity();
            Assert.That(resting.projectile.SourceNetworkId, Is.EqualTo(SECOND_SHOOTER_ID));
            Assert.That(resting.projectile.PredictionKey, Is.EqualTo(FIRST_KEY));
        }

        private void AssertEarlyParryEvent()
        {
            GameEntity[] events = _contexts.game.GetGroup(GameMatcher.ProjectileParriedEvent).GetEntities();
            Assert.That(events.Length, Is.EqualTo(1));
            ProjectileParriedEventComponent parried = events[0].projectileParriedEvent;
            Assert.That(parried.SourceNetworkId, Is.EqualTo(SHOOTER_ID));
            Assert.That(parried.TargetNetworkId, Is.EqualTo(DEFENDER_ID));
            Assert.That(parried.Tick, Is.EqualTo(START_TICK));

            foreach (GameEntity projectile in _contexts.game.GetGroup(GameMatcher.Projectile).GetEntities())
            {
                if (projectile.projectile.SourceNetworkId == DEFENDER_ID)
                    Assert.That(parried.Position, Is.EqualTo(projectile.position.Value));
            }
        }

        private sealed class TestWorld : IWorld
        {
            public int3? SolidCell;

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return SolidCell.HasValue && math.all(worldPosition == SolidCell.Value);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
