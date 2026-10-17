using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class RangedMobTests
    {
        private const ushort ACTION_ID = 302;
        private const ushort PROJECTILE_ID = 1;
        private const uint SHOOTER_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint FRIEND_ID = 3u;
        private const byte CREATURE_TEAM = 255;
        private const byte PLAYER_TEAM = 0;
        private const uint START_TICK = 100u;
        private const int WORLD_SEED = 92821;
        private const int SPREAD_SAMPLES = 32;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 4;
        private const int RECOVERY_TICKS = 2;
        private const uint RELEASE_TICK = START_TICK + WINDUP_TICKS;
        private const float MINIMUM_DISTANCE = 6f;
        private const float PREFERRED_DISTANCE = 10f;
        private const float MAXIMUM_DISTANCE = 16f;
        private const float TARGET_DISTANCE = 12f;
        private const float CLOSE_TARGET_DISTANCE = 3f;
        private const float CAUGHT_UP_DISTANCE = 1.5f;
        private const float FLEE_SPEED_SHARE = 1f;
        private const float BACK_OFF_SPEED_SHARE = 0.5f;
        private const float STEP_ASIDE_SPEED_SHARE = 0.6f;
        private const float PROJECTILE_SPEED = 30f;
        private const float PROJECTILE_GRAVITY = 16f;
        private const float SHOOTER_HEIGHT = 2f;
        private const float TARGET_HITBOX_HEIGHT = 2.6f;
        private const float TARGET_MOVEMENT_HEIGHT = 3.4f;
        private const float BODY_RADIUS = 0.4f;
        private const float FULL_HEALTH = 100f;
        private const float HEAD_AIM_CHANCE = 0.5f;
        private const float AIM_OFFSET_SHARE = 0.7f;
        private const float EPSILON = 0.0001f;

        private static readonly BodyHitbox _targetWithHead = new BodyHitbox(
            new BodyBox(new float3(0f, 0.9f, 0f), new float3(0.6f, 0.8f, 0.4f)),
            new BodyBox(new float3(0f, 1.6f, 0.1f), new float3(0.5f, 0.5f, 0.5f))
        );

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private CombatActionDefinition _action;
        private ProjectileDefinition _arrow;
        private TrackedProjectileCombatTargetingData _targeting;
        private AimMobRangedAttacksSystem _aim;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _arrow = ProjectileDefinition.Create(PROJECTILE_ID, PROJECTILE_SPEED, PROJECTILE_GRAVITY, 0.03f);
            _targeting = new TrackedProjectileCombatTargetingData(_arrow).WithLead(0.5f, 12);
            ActionInstructionData shot = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0),
                _targeting,
                new SpawnProjectileCombatEffectData(_arrow)
            );
            _action = CombatActionDefinition.Create(ACTION_ID, shot)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(
                new CombatCatalogData(null, null, null, null, null, new[] { _arrow }).WithActions(_action)
            );
            _aim = CreateAim(_contexts, WORLD_SEED);
            SetTick(START_TICK);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_action);
            Object.DestroyImmediate(_arrow);
        }

        [TestCase(MINIMUM_DISTANCE)]
        [TestCase(PREFERRED_DISTANCE)]
        [TestCase(MAXIMUM_DISTANCE)]
        public void VisibleTargetInsideBand_StopsAndShoots(float distance)
        {
            MobSituation situation = SituationAt(distance);
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.WantsAttack, Is.True);
            Assert.That(decision.HasLookGoal, Is.True);
            Assert.That(decision.LooksWhileMoving, Is.False);
            Assert.That(decision.AttackYaw, Is.EqualTo(0f).Within(EPSILON));
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [Test]
        public void TargetAtThreeMeters_RunsAwayAtFullSpeedWithoutShooting()
        {
            MobSituation situation = SituationAt(3f);
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(FLEE_SPEED_SHARE).Within(EPSILON));
            Assert.That(decision.StopDistance, Is.EqualTo(0.5f).Within(EPSILON));
            Assert.That(decision.LooksWhileMoving, Is.False, "убегая, корпус следует пути, спиной к врагу");
            Assert.That(decision.WantsAttack, Is.False);
            AssertPoint(decision.Goal, new float3(0f, 0f, -7f));
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [Test]
        public void CaughtUpTarget_BacksOffFacingItAndShoots()
        {
            MobSituation situation = SituationAt(CAUGHT_UP_DISTANCE);
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(BACK_OFF_SPEED_SHARE).Within(EPSILON));
            Assert.That(decision.LooksWhileMoving, Is.True, "догнанный стрелок поворачивается к врагу");
            Assert.That(decision.WantsAttack, Is.True, "догнанный стрелок отбивается выстрелом");
            Assert.That(decision.AttackYaw, Is.EqualTo(0f).Within(EPSILON));
            AssertPoint(decision.Goal, new float3(0f, 0f, CAUGHT_UP_DISTANCE - PREFERRED_DISTANCE));
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        public void CaughtUpTarget_BacksOffWithoutShootingWhenBusyUnpermittedOrBlocked(bool canStart, bool hasPermission, bool isShotBlocked)
        {
            MobSituation situation = SituationAt(CAUGHT_UP_DISTANCE);
            situation.CanStartAttack = canStart;
            situation.HasAttackPermission = hasPermission;
            situation.IsShotBlocked = isShotBlocked;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(BACK_OFF_SPEED_SHARE).Within(EPSILON));
            Assert.That(decision.LooksWhileMoving, Is.True);
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void CornerDistanceBeyondTheMinimumDistance_IsRejectedByTheValidator()
        {
            RangedAttackActivityData activity = RangedAttackActivityData.Create(MINIMUM_DISTANCE, PREFERRED_DISTANCE, MAXIMUM_DISTANCE)
                .WithCornerDistance(MINIMUM_DISTANCE + 1f);
            MobBehaviourDefinition behaviour = MobBehaviourDefinition.Create(MobStateData.Create("Attack", activity));
            List<string> errors = new List<string>();

            MobBehaviourValidator.Validate(behaviour, "test", errors);
            Object.DestroyImmediate(behaviour);

            Assert.That(errors, Has.Some.Contains("догнали"));
        }

        [Test]
        public void TargetAtThirtyMeters_ApproachesNormallyAndLooksAtTargetWhenStopped()
        {
            MobSituation situation = SituationAt(30f);
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(1f));
            Assert.That(decision.StopDistance, Is.EqualTo(PREFERRED_DISTANCE));
            Assert.That(decision.LooksWhileMoving, Is.False);
            Assert.That(decision.WantsAttack, Is.False);
            AssertPoint(decision.Goal, situation.TargetPosition);
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [Test]
        public void TargetLostInsideBand_ApproachesItsLastPositionWithoutShooting()
        {
            MobSituation situation = SituationAt(PREFERRED_DISTANCE);
            situation.SeesTarget = false;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.StopDistance, Is.EqualTo(0.5f).Within(EPSILON));
            Assert.That(decision.LooksWhileMoving, Is.False);
            Assert.That(decision.WantsAttack, Is.False);
            AssertPoint(decision.Goal, situation.TargetPosition);
        }

        [TestCase(3f, 0f)]
        [TestCase(3f, 6f)]
        [TestCase(0f, 6f)]
        public void HiddenTargetInsideMinimumDistance_IsPursuedWithoutRetreating(float distance, float height)
        {
            MobSituation situation = SituationAt(distance);
            situation.TargetPosition.y = height;
            situation.SeesTarget = false;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(1f));
            Assert.That(decision.StopDistance, Is.EqualTo(0.5f).Within(EPSILON));
            Assert.That(decision.LooksWhileMoving, Is.False);
            Assert.That(decision.WantsAttack, Is.False);
            AssertPoint(decision.Goal, situation.TargetPosition);
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [TestCase(30f, true)]
        [TestCase(3f, false)]
        public void DrawingShot_DoesNotStartApproachingBeforeRelease(float distance, bool seesTarget)
        {
            MobSituation situation = SituationAt(distance);
            situation.SeesTarget = seesTarget;
            situation.CanStartAttack = false;
            situation.IsDrawingShot = true;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.WantsAttack, Is.False);
            Assert.That(decision.HasLookGoal, Is.True);
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [Test]
        public void DrawingShot_WhenTheEnemyApproaches_BacksOffFacingItWithoutStartingAnotherShot()
        {
            MobSituation situation = SituationAt(3f);
            situation.CanStartAttack = false;
            situation.IsDrawingShot = true;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.SpeedShare, Is.EqualTo(BACK_OFF_SPEED_SHARE).Within(EPSILON), "натягивая, пятится долей отхода, а не убегает");
            Assert.That(decision.LooksWhileMoving, Is.True);
            Assert.That(decision.WantsAttack, Is.False);
            AssertPoint(decision.Goal, new float3(0f, 0f, -7f));
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [TestCase(0f)]
        [TestCase(3f)]
        [TestCase(5.9f)]
        public void FleeOrBackOffAtAnUnreachablePathEnd_TurnsAndShootsWithoutDroppingItsMoveGoal(float distance)
        {
            MobSituation situation = SituationAt(distance);
            situation.IsMoveBlocked = true;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.LooksWhileMoving, Is.True);
            Assert.That(decision.WantsAttack, Is.True, "не ждёт недоступных 6 м до врага");
        }

        [TestCase(false, true, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(true, true, true, false)]
        [TestCase(true, true, false, true)]
        public void BlockedFlee_StillRequiresAFreeActionPackPermissionAndClearShot(bool canStart, bool hasPermission, bool isDrawing, bool isShotBlocked)
        {
            MobSituation situation = SituationAt(CLOSE_TARGET_DISTANCE);
            situation.IsMoveBlocked = true;
            situation.CanStartAttack = canStart;
            situation.HasAttackPermission = hasPermission;
            situation.IsDrawingShot = isDrawing;
            situation.IsShotBlocked = isShotBlocked;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.WantsAttack, Is.False);
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void BusyOrWithoutPackPermission_DoesNotShoot(bool canStart, bool hasPermission)
        {
            MobSituation situation = SituationAt(PREFERRED_DISTANCE);
            situation.CanStartAttack = canStart;
            situation.HasAttackPermission = hasPermission;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void NoTarget_StopsWithoutAimingOrShooting()
        {
            MobSituation situation = SituationAt(PREFERRED_DISTANCE);
            situation.HasTarget = false;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.HasLookGoal, Is.False);
            Assert.That(decision.WantsAttack, Is.False);
        }

        [Test]
        public void DistanceBand_IgnoresVerticalDistance()
        {
            MobSituation situation = SituationAt(PREFERRED_DISTANCE);
            situation.TargetPosition.y = 40f;
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.Stop));
            Assert.That(decision.WantsAttack, Is.True);
        }

        [Test]
        public void StationaryTarget_AimsAtTheTorsoBoxInsteadOfMovementCapsule()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            BodyHitbox hitbox = new BodyHitbox(new BodyBox(new float3(0f, 0.75f, 0.4f), new float3(0.8f, 0.6f, 2f)), new BodyBox(new float3(0f, 0.9f, 1.6f), new float3(0.5f, 0.5f, 0.5f)));
            target.ReplaceBodyHitbox(hitbox);
            target.AddRotation(quaternion.RotateY(math.PI * 0.5f));

            float3 point = ProjectileLeadAim.PointOf(new EmptyWorld(), shooter, target, _targeting);

            AssertPoint(point, new float3(0.4f, 0.75f, TARGET_DISTANCE));
        }

        [Test]
        public void MovingTarget_LeadsByHalfTheEstimatedFlightTime()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.AddVelocity(new float3(6f, 0f, 0f));

            float3 point = ProjectileLeadAim.PointOf(new EmptyWorld(), shooter, target, _targeting);

            // Движение вбок удлиняет полёт: 12 / sqrt(30² − (6 × 0.5)²), затем половина времени × 6.
            AssertPoint(point, new float3(1.206045f, 1.3f, TARGET_DISTANCE));
        }

        [Test]
        public void LongFlight_ClampsLeadToTwelveTicks()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.ReplacePosition(new float3(0f, 0f, 90f));
            target.AddVelocity(new float3(6f, 0f, 0f));

            float3 point = ProjectileLeadAim.PointOf(new EmptyWorld(), shooter, target, _targeting);

            AssertPoint(point, new float3(2.4f, 1.3f, 90f));
            Assert.That(12 * SimulationTime.TICK_DELTA, Is.EqualTo(0.4f).Within(EPSILON));
        }

        [Test]
        public void VerticalMovement_AlsoContributesToLead()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.AddVelocity(new float3(0f, 6f, 0f));

            float3 point = ProjectileLeadAim.PointOf(new EmptyWorld(), shooter, target, _targeting);

            AssertPoint(point, new float3(0f, 2.506045f, TARGET_DISTANCE));
        }

        [Test]
        public void Windup_UpdatesAimWhenTheTargetsVelocityChanges()
        {
            Assert.That(_targeting.HeadAimChance, Is.Zero);
            Assert.That(_targeting.AimOffsetShare, Is.Zero);
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            _aim.Execute();
            AssertPoint(shooter.mobAimPoint.Value, new float3(0f, 1.3f, TARGET_DISTANCE));

            target.AddVelocity(new float3(6f, 0f, 0f));
            SetTick(START_TICK + 1u);
            _aim.Execute();

            AssertPoint(shooter.mobAimPoint.Value, new float3(1.206045f, 1.3f, TARGET_DISTANCE));
        }

        [TestCase(0f, TARGET_DISTANCE)]
        [TestCase(TARGET_DISTANCE, 0f)]
        [TestCase(9.6f, 7.2f)]
        public void BodyAim_StaysInsideTheChosenBox_AndUsesBothHeadAndTorso(float targetX, float targetZ)
        {
            _targeting.WithBodyAim(HEAD_AIM_CHANCE, AIM_OFFSET_SHARE);
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            float3 feet = new(targetX, 0f, targetZ);
            BodyHitbox body = new BodyHitbox(
                new BodyBox(new float3(0f, 0.9f, 0f), new float3(0.6f, 0.8f, 0.4f)),
                new BodyBox(new float3(0f, 1.6f, 0.1f), new float3(0.5f, 0.5f, 0.5f))
            );
            target.ReplacePosition(feet);
            target.ReplaceBodyHitbox(body);
            int headShots = 0;
            int torsoShots = 0;
            bool hasOffset = false;

            for (uint sample = 0u; sample < SPREAD_SAMPLES; sample++)
            {
                uint shotTick = START_TICK + sample;
                CombatActionState action = shooter.combatActionState.Value;
                action.ActionStartedAtTick = shotTick;
                action.PhaseStartedAtTick = shotTick;
                action.PhaseEndsAtTick = shotTick + WINDUP_TICKS;
                action.ActionInstanceId = sample + 1u;
                shooter.ReplaceCombatActionState(action);
                SetTick(shotTick);
                _aim.Execute();
                float3 local = shooter.mobAimPoint.Value - feet;
                bool isInHead = IsInsideOffsetBox(local, body.Head);
                bool isInTorso = IsInsideOffsetBox(local, body.Torso);
                headShots += isInHead ? 1 : 0;
                torsoShots += isInTorso ? 1 : 0;
                hasOffset |= math.distance(local, body.Torso.Center) > EPSILON && math.distance(local, body.Head.Center) > EPSILON;

                Assert.That(isInHead || isInTorso, Is.True, "Shot " + sample + " aims outside both boxes: " + local);
            }

            Assert.That(headShots, Is.GreaterThan(0), "Some shots go to the head.");
            Assert.That(torsoShots, Is.GreaterThan(0), "Some shots go to the torso.");
            Assert.That(hasOffset, Is.True);
        }

        [Test]
        public void BodyAim_ReplaysTheSameShotRegardlessOfEntityCreationOrder()
        {
            _targeting.WithBodyAim(HEAD_AIM_CHANCE, AIM_OFFSET_SHARE);
            float3 first = SpreadPointFor(WORLD_SEED, SHOOTER_ID, START_TICK, false);
            float3 replayed = SpreadPointFor(WORLD_SEED, SHOOTER_ID, START_TICK, true);

            AssertPoint(replayed, first);
        }

        [TestCase(WORLD_SEED + 1, SHOOTER_ID, START_TICK)]
        [TestCase(WORLD_SEED, SHOOTER_ID + 2u, START_TICK)]
        [TestCase(WORLD_SEED, SHOOTER_ID, START_TICK + 1u)]
        public void BodyAim_ChangesForAnotherSeedShooterOrShot(int seed, uint shooterId, uint shotTick)
        {
            _targeting.WithBodyAim(HEAD_AIM_CHANCE, AIM_OFFSET_SHARE);
            float3 first = SpreadPointFor(WORLD_SEED, SHOOTER_ID, START_TICK, false);
            float3 changed = SpreadPointFor(seed, shooterId, shotTick, false);

            Assert.That(math.distance(changed, first), Is.GreaterThan(EPSILON));
        }

        [Test]
        public void BodyAim_StaysStillDuringWindupAndReleaseThenKeepsTheReleasedPoint()
        {
            _targeting.WithBodyAim(HEAD_AIM_CHANCE, AIM_OFFSET_SHARE);
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            _aim.Execute();
            float3 initialPoint = shooter.mobAimPoint.Value;

            for (uint tick = START_TICK + 1u; tick < RELEASE_TICK; tick++)
            {
                SetTick(tick);
                _aim.Execute();
                AssertPoint(shooter.mobAimPoint.Value, initialPoint);
            }

            EnterPhase(shooter, CombatActionPhase.Active, RELEASE_TICK);
            SetTick(RELEASE_TICK);
            _aim.Execute();
            AssertPoint(shooter.mobAimPoint.Value, initialPoint);
            target.ReplacePosition(new float3(10f, 5f, TARGET_DISTANCE));
            target.AddVelocity(new float3(-6f, 6f, 0f));
            SetTick(RELEASE_TICK + 1u);
            _aim.Execute();

            AssertPoint(shooter.mobAimPoint.Value, initialPoint);
        }

        [Test]
        public void BodyAim_KeepsItsOffsetWhileLeadUpdatesThroughRelease()
        {
            _targeting.WithBodyAim(HEAD_AIM_CHANCE, AIM_OFFSET_SHARE);
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            _aim.Execute();
            float3 initialPoint = shooter.mobAimPoint.Value;
            // Без скорости цели точка прицела и есть выбранная точка на теле; упреждение дальше считается от неё.
            float3 bodyPoint = initialPoint;
            target.AddVelocity(new float3(6f, 0f, 0f));
            SetTick(START_TICK + 1u);
            _aim.Execute();
            AssertPoint(shooter.mobAimPoint.Value, ProjectileLeadAim.PointFrom(new EmptyWorld(), shooter, target, _targeting, bodyPoint));
            target.ReplaceVelocity(new float3(0f, 6f, 0f));
            EnterPhase(shooter, CombatActionPhase.Active, RELEASE_TICK);
            SetTick(RELEASE_TICK);
            _aim.Execute();

            AssertPoint(shooter.mobAimPoint.Value, ProjectileLeadAim.PointFrom(new EmptyWorld(), shooter, target, _targeting, bodyPoint));
        }

        [Test]
        public void ReleaseTick_UpdatesAimAndTheFollowingActiveTicksKeepItFrozen()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            _aim.Execute();
            target.AddVelocity(new float3(6f, 0f, 0f));
            EnterPhase(shooter, CombatActionPhase.Active, RELEASE_TICK);
            SetTick(RELEASE_TICK);
            _aim.Execute();
            float3 releasedPoint = shooter.mobAimPoint.Value;
            AssertPoint(releasedPoint, new float3(1.206045f, 1.3f, TARGET_DISTANCE));

            target.ReplacePosition(new float3(10f, 5f, TARGET_DISTANCE));
            target.ReplaceVelocity(new float3(-6f, 6f, 0f));
            SetTick(RELEASE_TICK + 1u);
            _aim.Execute();

            AssertPoint(shooter.mobAimPoint.Value, releasedPoint);
        }

        [TestCase(CombatActionPhase.Windup)]
        [TestCase(CombatActionPhase.Active)]
        [TestCase(CombatActionPhase.Recovery)]
        public void LockedTargetDies_RemovesAimEvenAfterRelease(CombatActionPhase phase)
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            _aim.Execute();
            Assert.That(shooter.hasMobAimPoint, Is.True);
            EnterPhase(shooter, phase, RELEASE_TICK);
            SetTick(RELEASE_TICK + 1u);
            target.isDead = true;

            _aim.Execute();

            Assert.That(shooter.hasMobAimPoint, Is.False);
        }

        [Test]
        public void ArcherDies_RemovesAim()
        {
            GameEntity shooter = CreateShooter();
            CreateTarget();
            _aim.Execute();
            shooter.isDead = true;

            _aim.Execute();

            Assert.That(shooter.hasMobAimPoint, Is.False);
        }

        [Test]
        public void ReleaseInstruction_SpawnsTheSharedProjectileWithoutAPlayerCommand()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.AddVelocity(new float3(6f, 0f, 0f));
            EnterPhase(shooter, CombatActionPhase.Active, RELEASE_TICK);
            SetTick(RELEASE_TICK);
            _aim.Execute();
            EmptyWorld world = new EmptyWorld();
            FireActionInstructionsSystem fire = new FireActionInstructionsSystem(_contexts, world, _catalog);
            SpawnRequestedProjectilesSystem spawn = new SpawnRequestedProjectilesSystem(_contexts, world, _catalog, null);

            fire.Execute();
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileSpawnRequest).count, Is.EqualTo(1));
            spawn.Execute();

            IGroup<GameEntity> projectiles = _contexts.game.GetGroup(GameMatcher.Projectile);
            Assert.That(projectiles.count, Is.EqualTo(1));
            GameEntity projectile = projectiles.GetSingleEntity();
            float3 chest = ProjectileLaunchPoint.AtChestOf(shooter.position.Value, SHOOTER_HEIGHT);
            float3 point = shooter.mobAimPoint.Value;
            ProjectileLaunch expected = ProjectileLaunch.FromBody(world, _arrow, shooter.position.Value, SHOOTER_HEIGHT, point, point - chest, PROJECTILE_SPEED);
            Assert.That(shooter.hasInput, Is.False);
            Assert.That(projectile.projectile.DefinitionId, Is.EqualTo(PROJECTILE_ID));
            Assert.That(projectile.projectile.SourceNetworkId, Is.EqualTo(SHOOTER_ID));
            Assert.That(projectile.projectile.SpawnTick, Is.EqualTo(RELEASE_TICK));
            AssertPoint(projectile.position.Value, expected.Position);
            AssertPoint(projectile.velocity.Value, expected.Velocity);

            foreach (GameEntity request in _contexts.game.GetGroup(GameMatcher.ProjectileSpawnRequest).GetEntities())
                request.Destroy();

            SetTick(RELEASE_TICK + 1u);
            fire.Execute();
            Assert.That(_contexts.game.GetGroup(GameMatcher.ProjectileSpawnRequest).count, Is.Zero);
        }

        [Test]
        public void TargetDiesBeforeRelease_CommonProjectileSystemDoesNotSpawnAnArrow()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            _aim.Execute();
            target.isDead = true;
            EnterPhase(shooter, CombatActionPhase.Active, RELEASE_TICK);
            SetTick(RELEASE_TICK);
            EmptyWorld world = new EmptyWorld();

            _aim.Execute();
            new FireActionInstructionsSystem(_contexts, world, _catalog).Execute();
            new SpawnRequestedProjectilesSystem(_contexts, world, _catalog, null).Execute();

            Assert.That(shooter.hasMobAimPoint, Is.False);
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.Zero);
        }

        [Test]
        public void FriendInTheLineOfFire_StepsAsideFacingTheEnemyWithoutShooting()
        {
            MobSituation situation = SituationAt(PREFERRED_DISTANCE);
            situation.IsShotBlocked = true;
            situation.ShotStepAside = new float3(-1f, 0f, 0f);
            MobDecision decision = Decide(situation);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.WantsAttack, Is.False);
            Assert.That(decision.LooksWhileMoving, Is.True);
            Assert.That(decision.SpeedShare, Is.EqualTo(STEP_ASIDE_SPEED_SHARE).Within(EPSILON));
            AssertPoint(decision.Goal, new float3(-2f, 0f, 0f));
            AssertPoint(decision.LookGoal, situation.TargetPosition);
        }

        [Test]
        public void FriendCoversTheTorso_AimsAtTheOpenHead()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.ReplaceBodyHitbox(_targetWithHead);
            shooter.AddTeamId(CREATURE_TEAM);
            target.AddTeamId(PLAYER_TEAM);
            CreateBody(FRIEND_ID, new float3(0f, 0f, 6f), new BodyBox(new float3(0f, 0.9f, 0f), new float3(1f, 0.7f, 0.4f)), CREATURE_TEAM);

            MobShot shot = CreateShots().Find(shooter, target, _targeting, START_TICK);

            Assert.That(shot.IsBlockedByFriend, Is.False);
            Assert.That(shot.AimPoint.y, Is.GreaterThan(_targetWithHead.Head.Center.y - _targetWithHead.Head.Size.y * 0.5f));
        }

        [TestCase(CREATURE_TEAM, true)]
        [TestCase(PLAYER_TEAM, false)]
        public void BodyCoversTheWholeTarget_OnlyAFriendBlocksTheShot(byte bodyTeam, bool isBlocked)
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.ReplaceBodyHitbox(_targetWithHead);
            shooter.AddTeamId(CREATURE_TEAM);
            target.AddTeamId(PLAYER_TEAM);
            BodyBox wall = new BodyBox(new float3(0f, 1.5f, 0f), new float3(1.2f, 3f, 0.4f));
            CreateBody(FRIEND_ID, new float3(0.2f, 0f, 6f), wall, bodyTeam);

            MobShot shot = CreateShots().Find(shooter, target, _targeting, START_TICK);

            Assert.That(shot.IsBlockedByFriend, Is.EqualTo(isBlocked));

            if (isBlocked)
                AssertPoint(shot.StepAside, new float3(-1f, 0f, 0f));
        }

        [Test]
        public void FriendCoversEverythingOnTheReleaseTick_TheArrowIsWithheld()
        {
            GameEntity shooter = CreateShooter();
            GameEntity target = CreateTarget();
            target.ReplaceBodyHitbox(_targetWithHead);
            shooter.AddTeamId(CREATURE_TEAM);
            target.AddTeamId(PLAYER_TEAM);
            _aim.Execute();
            Assert.That(shooter.hasMobAimPoint, Is.True);
            BodyBox wall = new BodyBox(new float3(0f, 1.5f, 0f), new float3(1.2f, 3f, 0.4f));
            CreateBody(FRIEND_ID, new float3(0f, 0f, 6f), wall, CREATURE_TEAM);
            EnterPhase(shooter, CombatActionPhase.Active, RELEASE_TICK);
            SetTick(RELEASE_TICK);
            EmptyWorld world = new EmptyWorld();

            _aim.Execute();
            new FireActionInstructionsSystem(_contexts, world, _catalog).Execute();
            new SpawnRequestedProjectilesSystem(_contexts, world, _catalog, null).Execute();

            Assert.That(shooter.hasMobAimPoint, Is.False);
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.Zero);
        }

        [TestCase(ContentField.LeadShare)]
        [TestCase(ContentField.MaximumLeadTicks)]
        [TestCase(ContentField.RestTicks)]
        [TestCase(ContentField.MaximumRestingOnBody)]
        [TestCase(ContentField.UpdraftAcceleration)]
        [TestCase(ContentField.UpdraftRiseSpeed)]
        public void CombatHash_ChangesWhenRangedSimulationSettingsChange(ContentField field)
        {
            ulong before = CombatContentHash.Compute(_catalog.Definitions, CombatAimParams.Default);

            switch (field)
            {
                case ContentField.LeadShare:
                    _targeting.WithLead(0.75f, _targeting.MaxLeadTicks);
                    break;

                case ContentField.MaximumLeadTicks:
                    _targeting.WithLead(_targeting.LeadShare, 18);
                    break;

                case ContentField.RestTicks:
                    _arrow.WithRestTicks(_arrow.RestTicks + 1);
                    break;

                case ContentField.MaximumRestingOnBody:
                    _arrow.WithMaxRestingOnBody(_arrow.MaxRestingOnBody + 1);
                    break;

                case ContentField.UpdraftAcceleration:
                    _arrow.WithUpdraft(_arrow.UpdraftAcceleration + 1f, _arrow.UpdraftRiseSpeed);
                    break;

                case ContentField.UpdraftRiseSpeed:
                    _arrow.WithUpdraft(_arrow.UpdraftAcceleration, _arrow.UpdraftRiseSpeed + 1f);
                    break;
            }

            ulong after = CombatContentHash.Compute(_catalog.Definitions, CombatAimParams.Default);

            Assert.That(after, Is.Not.EqualTo(before));
        }

        private static MobSituation SituationAt(float distance)
        {
            return new MobSituation
            {
                NetworkId = SHOOTER_ID,
                Position = float3.zero,
                TargetPosition = new float3(0f, 0f, distance),
                HasTarget = true,
                SeesTarget = true,
                CanStartAttack = true,
                HasAttackPermission = true
            }
                .WithReadyAttack(MAXIMUM_DISTANCE);
        }

        private static MobDecision Decide(in MobSituation situation)
        {
            RangedAttackActivityData activity = RangedAttackActivityData.Create(MINIMUM_DISTANCE, PREFERRED_DISTANCE, MAXIMUM_DISTANCE);
            MobDecision decision = default;
            activity.Act(situation, ref decision);

            return decision;
        }

        private GameEntity CreateShooter()
        {
            return CreateShooter(_contexts.game, SHOOTER_ID, START_TICK);
        }

        private static GameEntity CreateShooter(GameContext game, uint networkId, uint startedAtTick)
        {
            GameEntity shooter = game.CreateEntity();
            shooter.isMob = true;
            shooter.isCanPerformCombatActions = true;
            shooter.AddNetworkId(networkId);
            shooter.AddPosition(float3.zero);
            shooter.AddCapsuleShape(BODY_RADIUS, SHOOTER_HEIGHT);
            shooter.AddHealth(FULL_HEALTH, FULL_HEALTH);
            shooter.AddCombatActionTarget(TARGET_ID);
            shooter.AddCombatActionState(new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = ACTION_ID,
                PhaseIndex = (byte)CombatActionPhase.Windup,
                ActionStartedAtTick = startedAtTick,
                PhaseStartedAtTick = startedAtTick,
                PhaseEndsAtTick = startedAtTick + WINDUP_TICKS,
                ActionInstanceId = 1u,
                ClaimedTick = startedAtTick
            });

            return shooter;
        }

        private GameEntity CreateTarget()
        {
            return CreateTarget(_contexts.game);
        }

        private static GameEntity CreateTarget(GameContext game)
        {
            GameEntity target = game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(new float3(0f, 0f, TARGET_DISTANCE));
            target.AddCapsuleShape(BODY_RADIUS, TARGET_MOVEMENT_HEIGHT);
            target.AddBodyHitbox(BodyHitbox.Standing(BODY_RADIUS, TARGET_HITBOX_HEIGHT));
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);

            return target;
        }

        private void CreateBody(uint networkId, float3 feet, BodyBox torso, byte team)
        {
            GameEntity body = _contexts.game.CreateEntity();
            body.AddNetworkId(networkId);
            body.AddPosition(feet);
            body.AddBodyHitbox(new BodyHitbox(torso, default(BodyBox)));
            body.AddHealth(FULL_HEALTH, FULL_HEALTH);
            body.AddTeamId(team);
        }

        private ClearShotFinder CreateShots()
        {
            WorldSeed seed = new();
            seed.Assign(WORLD_SEED, default);

            return new ClearShotFinder(_contexts, new EmptyWorld(), _catalog, seed);
        }

        private AimMobRangedAttacksSystem CreateAim(Contexts contexts, int seedValue)
        {
            WorldSeed seed = new();
            seed.Assign(seedValue, default);

            return new AimMobRangedAttacksSystem(contexts, new EmptyWorld(), _catalog, seed);
        }

        private float3 SpreadPointFor(int seed, uint shooterId, uint shotTick, bool targetCreatedFirst)
        {
            Contexts contexts = new();
            contexts.game.SetSimulationTick((int)shotTick);

            if (targetCreatedFirst)
                CreateTarget(contexts.game);

            GameEntity shooter = CreateShooter(contexts.game, shooterId, shotTick);

            if (targetCreatedFirst == false)
                CreateTarget(contexts.game);

            CreateAim(contexts, seed).Execute();

            return shooter.mobAimPoint.Value;
        }

        private static void EnterPhase(GameEntity shooter, CombatActionPhase phase, uint startedAt)
        {
            CombatActionState action = shooter.combatActionState.Value;
            action.PhaseIndex = (byte)phase;
            action.PhaseStartedAtTick = startedAt;
            shooter.ReplaceCombatActionState(action);
        }

        private void SetTick(uint tick)
        {
            _contexts.game.ReplaceSimulationTick((int)tick);
        }

        /// <remarks>Цель в тесте не повёрнута: оси коробки совпадают с осями мира, сдвиг только вбок и вверх.</remarks>
        private static bool IsInsideOffsetBox(float3 local, BodyBox box)
        {
            float3 offset = local - box.Center;
            float3 limit = box.Size * 0.5f * AIM_OFFSET_SHARE + EPSILON;
            bool isInsideAcross = math.abs(offset.x) <= limit.x;
            bool isInsideHeight = math.abs(offset.y) <= limit.y;
            bool isOnTheMiddleDepth = math.abs(offset.z) <= EPSILON;

            return isInsideAcross && isInsideHeight && isOnTheMiddleDepth;
        }

        private static void AssertPoint(float3 actual, float3 expected)
        {
            Assert.That(math.distance(actual, expected), Is.LessThan(EPSILON));
        }

        public enum ContentField
        {
            LeadShare,
            MaximumLeadTicks,
            RestTicks,
            MaximumRestingOnBody,
            UpdraftAcceleration,
            UpdraftRiseSpeed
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
