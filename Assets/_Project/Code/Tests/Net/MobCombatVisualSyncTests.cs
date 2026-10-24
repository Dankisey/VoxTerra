using System;
using System.Collections.Generic;
using _Project.Code.Server.Net.Systems;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class MobCombatVisualSyncTests
    {
        private const uint MOB_ID = 30u;
        private const uint SECOND_MOB_ID = 40u;
        private const uint PLAYER_ID = 10u;
        private const uint PREDICTION_KEY = 75u;
        private const uint FIRST_TICK = 100u;
        private const uint EXPIRES_AT_TICK = 160u;
        private const uint LOCAL_TICK = 10u;
        private const uint ACTION_INSTANCE_ID = 9u;
        private const uint UNPREDICTED_FLAG = 1u << 31;
        private const ushort PROJECTILE_ID = 2;
        private const ushort ZONE_ID = 3;
        private const ushort ACTION_ID = 4;
        private const float FULL_POTENCY = 1f;
        private const float LAUNCH_SPEED = 12f;
        private const float GRAVITY = -4f;
        private const float PROJECTILE_RADIUS = 0.1f;
        private const float BODY_RADIUS = 0.35f;
        private const float BODY_HEIGHT = 1.5f;

        private readonly float3 _position = new(2f, 6f, -4f);
        private readonly float3 _velocity = new(0f, 2f, LAUNCH_SPEED);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _projectile;
        private ZoneDefinition _zone;
        private CombatActionDefinition _action;
        private RecordingSender _sender;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly ZoneDefinition.ZoneDefinitionCreator _zoneDefinitionCreator;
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
        public MobCombatVisualSyncTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _projectilePredictionKey = _testComposition.Get<ProjectilePredictionKey>();
            _zoneDefinitionCreator = _testComposition.Get<ZoneDefinition.ZoneDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)FIRST_TICK);
            _sender = new RecordingSender();
            _projectile = _projectileDefinitionCreator.Create(PROJECTILE_ID, LAUNCH_SPEED, GRAVITY, PROJECTILE_RADIUS);
            _zone = _zoneDefinitionCreator.Create(ZONE_ID, 2f, 3f, (int)(EXPIRES_AT_TICK - FIRST_TICK), 15);
            ActionInstructionData launch = new(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0),
                new SelfCombatTargetingData(),
                new SpawnProjectileCombatEffectData(_projectile)
            );
            _action = _combatActionDefinitionCreator.Create(ACTION_ID, launch).WithWindupTicks(1);
            CombatCatalogData definitions = new(
                Array.Empty<AbilityDefinition>(),
                Array.Empty<StatusDefinition>(),
                Array.Empty<StatDefinition>(),
                Array.Empty<DamageTypeDefinition>(),
                Array.Empty<WeaponDefinition>(),
                new[] { _projectile },
                new[] { _zone }
            );
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(definitions.WithActions(_action));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_action);
            Object.DestroyImmediate(_zone);
            Object.DestroyImmediate(_projectile);
        }

        [Test]
        public void MobProjectileWithoutInput_IsBroadcastAtTheCurrentServerTick()
        {
            GameEntity mob = CreateMob();
            _contexts.game.CreateEntity().AddProjectileSpawnRequest(
                PROJECTILE_ID, MOB_ID, _position, new float3(0f, 0f, 1f), FULL_POTENCY, FIRST_TICK - 10u
            );
            SpawnRequestedProjectilesSystem spawn = new(_contexts, new EmptyWorld(), _catalog, null,
                claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(),
                combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(),
                combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                lookDirectionDependency: _testComposition.Get<LookDirection>(),
                parryWindowRulesDependency: _testComposition.Get<ParryWindowRules>(),
                playerInteractionDependency: _testComposition.Get<PlayerInteraction>(),
                projectileDamageDependency: _testComposition.Get<ProjectileDamage>(),
                projectileFallDependency: _testComposition.Get<ProjectileFall>(),
                projectileImpactEmitterDependency: _testComposition.Get<ProjectileImpactEmitter>(),
                projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(),
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                statusRemoverDependency: _testComposition.Get<StatusRemover>(),
                combatActionStateMachineDependency: _combatActionStateMachine,
                movementStepDependency: _movementStep
            );
            spawn.Execute();
            GameEntity projectile = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();

            new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            ).Execute();

            Assert.That(mob.hasInput, Is.False);
            Assert.That(projectile.projectile.SpawnTick, Is.EqualTo(FIRST_TICK));
            Assert.That(projectile.projectile.PredictionKey & UNPREDICTED_FLAG, Is.Not.Zero);
            Assert.That(_sender.Projectiles.Count, Is.EqualTo(1));
            ProjectileVisualMessage sent = _sender.Projectiles[0];
            Assert.That(sent.SourceNetworkId, Is.EqualTo(MOB_ID));
            Assert.That(sent.PredictionKey, Is.EqualTo(projectile.projectile.PredictionKey));
            Assert.That(sent.Position, Is.EqualTo((Vector3)projectile.position.Value));
            Assert.That(sent.Velocity, Is.EqualTo((Vector3)projectile.velocity.Value));
            Assert.That(sent.Gravity, Is.EqualTo(GRAVITY));
            Assert.That(sent.StartsAtContact, Is.False);
        }

        [Test]
        public void ProjectileRemovedAfterItsMob_IsCancelledExactlyOnce()
        {
            GameEntity mob = CreateMob();
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            IExecuteSystem sync = new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            );
            sync.Execute();
            sync.Execute();
            mob.Destroy();
            projectile.Destroy();

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.Projectiles.Count, Is.EqualTo(1));
            Assert.That(_sender.Cancellations.Count, Is.EqualTo(1));
            Assert.That(_sender.Cancellations[0].SourceNetworkId, Is.EqualTo(MOB_ID));
            Assert.That(_sender.Cancellations[0].PredictionKey, Is.EqualTo(PREDICTION_KEY));
        }

        [Test]
        public void EqualPredictionKeysOfDifferentSources_RemainSeparate()
        {
            GameEntity second = CreateProjectile(SECOND_MOB_ID, PREDICTION_KEY);
            GameEntity first = CreateProjectile(MOB_ID, PREDICTION_KEY);
            IExecuteSystem sync = new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            );
            sync.Execute();
            first.Destroy();
            sync.Execute();

            Assert.That(_sender.Projectiles.Count, Is.EqualTo(2));
            Assert.That(_sender.Projectiles[0].SourceNetworkId, Is.EqualTo(MOB_ID));
            Assert.That(_sender.Projectiles[1].SourceNetworkId, Is.EqualTo(SECOND_MOB_ID));
            Assert.That(_sender.Cancellations.Count, Is.EqualTo(1));
            Assert.That(_sender.Cancellations[0].SourceNetworkId, Is.EqualTo(MOB_ID));
            Assert.That(second.isEnabled, Is.True);
        }

        [Test]
        public void ReflectedProjectileWithANewAimAndSpeed_ReplacesTheOldVisualAtContact()
        {
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            IExecuteSystem sync = new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            );
            sync.Execute();
            projectile.Destroy();
            uint reflectedKey = _projectilePredictionKey.Unpredicted((int)PREDICTION_KEY + 1);
            GameEntity reflected = CreateProjectile(PLAYER_ID, reflectedKey);
            float3 reflectedVelocity = new(7f, 2f, 0f);
            reflected.ReplaceVelocity(reflectedVelocity);
            reflected.isProjectileReflected = true;

            sync.Execute();

            Assert.That(_sender.Projectiles.Count, Is.EqualTo(2));
            Assert.That(_sender.Projectiles[1].SourceNetworkId, Is.EqualTo(PLAYER_ID));
            Assert.That(_sender.Projectiles[1].PredictionKey, Is.EqualTo(reflectedKey));
            Assert.That(_sender.Projectiles[1].Velocity, Is.EqualTo((Vector3)reflectedVelocity));
            Assert.That(_sender.Projectiles[1].Position, Is.EqualTo((Vector3)_position));
            Assert.That(_sender.Projectiles[1].Gravity, Is.EqualTo(GRAVITY));
            Assert.That(_sender.Projectiles[1].StartsAtContact, Is.True);
            Assert.That(_sender.Cancellations.Count, Is.EqualTo(1));
            Assert.That(_sender.Cancellations[0].SourceNetworkId, Is.EqualTo(MOB_ID));
            Assert.That(_sender.Cancellations[0].PredictionKey, Is.EqualTo(PREDICTION_KEY));
        }

        [Test]
        public void ProjectileRestingBeforeItsFirstAnnouncement_IsSpawnedThenRestedOnce()
        {
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            projectile.AddProjectileResting(EXPIRES_AT_TICK, 0u, _position, new float3(0f, 0f, 1f));
            IExecuteSystem sync = new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            );

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.ProjectileEvents, Is.EqualTo(new[] { "Spawn", "Rest" }));
            Assert.That(_sender.Projectiles.Count, Is.EqualTo(1));
            Assert.That(_sender.Rests.Count, Is.EqualTo(1));
            Assert.That(_sender.Rests[0].UntilTick, Is.EqualTo(EXPIRES_AT_TICK));
            Assert.That(_sender.Rests[0].DefinitionId, Is.EqualTo(PROJECTILE_ID));
            Assert.That(_sender.Rests[0].Position, Is.EqualTo((Vector3)_position));
            Assert.That(_sender.Rests[0].SurfaceNetworkId, Is.Zero);
        }

        [Test]
        public void ProjectileViewThatRests_AnnouncesTheTransitionAndRemovalOnce()
        {
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            IExecuteSystem sync = new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            );
            sync.Execute();
            projectile.AddProjectileResting(EXPIRES_AT_TICK, 0u, _position, new float3(0f, 0f, 1f));
            sync.Execute();
            sync.Execute();
            projectile.Destroy();

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.ProjectileEvents, Is.EqualTo(new[] { "Spawn", "Rest", "Cancel" }));
            Assert.That(_sender.Projectiles.Count, Is.EqualTo(1));
            Assert.That(_sender.Rests.Count, Is.EqualTo(1));
            Assert.That(_sender.Cancellations.Count, Is.EqualTo(1));
        }

        [Test]
        public void BodyRest_UsesTheCurrentSurfacePoseAndPreservesItsLocalAnchor()
        {
            GameEntity mob = CreateMob();
            quaternion rotation = quaternion.RotateY(math.PI * 0.5f);
            mob.ReplaceRotation(rotation);
            float3 localPosition = new(0.5f, 1f, -0.25f);
            float3 localDirection = new(0f, 0f, 1f);
            GameEntity projectile = CreateProjectile(SECOND_MOB_ID, PREDICTION_KEY);
            projectile.AddProjectileResting(EXPIRES_AT_TICK, MOB_ID, localPosition, localDirection);

            new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            ).Execute();

            Assert.That(_sender.Rests.Count, Is.EqualTo(1));
            ProjectileRestMessage rest = _sender.Rests[0];
            Assert.That(rest.Position, Is.EqualTo((Vector3)(_position + math.mul(rotation, localPosition))));
            Assert.That(rest.Direction, Is.EqualTo((Vector3)math.mul(rotation, localDirection)));
            Assert.That(rest.LocalPosition, Is.EqualTo((Vector3)localPosition));
            Assert.That(rest.LocalDirection, Is.EqualTo((Vector3)localDirection));
        }

        [Test]
        public void AcceptedPlayerProjectile_KeepsTheOwnerPredictionKey()
        {
            uint key = _projectilePredictionKey.OfAction(ACTION_INSTANCE_ID, 0);
            CreatePlayerAction();
            CreateProjectile(PLAYER_ID, key);

            new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            ).Execute();

            Assert.That(_sender.Projectiles.Count, Is.EqualTo(1));
            Assert.That(_sender.Projectiles[0].SourceNetworkId, Is.EqualTo(PLAYER_ID));
            Assert.That(_sender.Projectiles[0].PredictionKey, Is.EqualTo(key));
            Assert.That(_sender.Cancellations, Is.Empty);
        }

        [Test]
        public void RejectedPlayerProjectile_UsesTheClaimedTickToCancelPrediction()
        {
            CreatePlayerAction();

            new SynchronizeProjectileVisualsSystem(_contexts, _sender, _catalog,
                actionProjectilesDependency: _testComposition.Get<ActionProjectiles>(),
                projectilePredictionKeyDependency: _projectilePredictionKey,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>()
            ).Execute();

            Assert.That(_sender.Projectiles, Is.Empty);
            Assert.That(_sender.Cancellations.Count, Is.EqualTo(1));
            Assert.That(_sender.Cancellations[0].SourceNetworkId, Is.EqualTo(PLAYER_ID));
            Assert.That(_sender.Cancellations[0].PredictionKey,
                Is.EqualTo(_projectilePredictionKey.OfAction(ACTION_INSTANCE_ID, 0)));
        }

        [TestCase(MOB_ID)]
        [TestCase(0u)]
        public void ZoneWithoutPlayerOwner_IsBroadcastAndRemovedOnce(uint ownerNetworkId)
        {
            GameEntity mob = CreateMob();
            GameEntity zone = CreateZone(ownerNetworkId);
            uint key = (uint)zone.creationIndex;
            IExecuteSystem sync = new SynchronizeZoneVisualsSystem(_contexts, _sender, _catalog,
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            );
            sync.Execute();
            sync.Execute();
            mob.Destroy();
            zone.Destroy();

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.Zones.Count, Is.EqualTo(1));
            Assert.That(_sender.Zones[0].Key, Is.EqualTo(key));
            Assert.That(_sender.Zones[0].Position, Is.EqualTo((Vector3)_position));
            Assert.That(_sender.RemovedZones.Count, Is.EqualTo(1));
            Assert.That(_sender.RemovedZones[0].Key, Is.EqualTo(key));
        }

        [Test]
        public void LatePlayer_ReceivesTheMobZoneWithItsRemainingLifetime()
        {
            GameEntity mob = CreateMob();
            GameEntity zone = CreateZone(MOB_ID);
            mob.Destroy();
            CreatePlayer();
            _sender.Players.Add(PLAYER_ID);
            _contexts.game.ReplaceSimulationTick((int)(FIRST_TICK + 15u));
            IExecuteSystem sync = new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            );

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.Snapshots.Count, Is.EqualTo(1));
            Assert.That(_sender.SnapshotPlayers[0], Is.EqualTo(PLAYER_ID));
            Assert.That(_sender.Snapshots[0].Key, Is.EqualTo((uint)zone.creationIndex));
            Assert.That(_sender.Snapshots[0].LifetimeSeconds,
                Is.EqualTo((EXPIRES_AT_TICK - FIRST_TICK - 15u) * SimulationTime.TICK_DELTA));
        }

        [Test]
        public void PlayerNotReady_RetriesSnapshotsWhenItsConnectionBecomesReady()
        {
            CreatePlayer();
            CreateZone(MOB_ID);
            IExecuteSystem sync = new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            );
            sync.Execute();
            Assert.That(_sender.Snapshots, Is.Empty);

            _sender.Players.Add(PLAYER_ID);
            _sender.CanSendSnapshot = false;
            sync.Execute();
            _sender.CanSendSnapshot = true;

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.Snapshots.Count, Is.EqualTo(1));
        }

        [Test]
        public void ReconnectedPlayer_ReceivesTheStillLivingZoneAgain()
        {
            CreatePlayer();
            CreateZone(MOB_ID);
            _sender.Players.Add(PLAYER_ID);
            IExecuteSystem sync = new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            );
            sync.Execute();
            _sender.Players.Remove(PLAYER_ID);
            sync.Execute();
            _sender.Players.Add(PLAYER_ID);
            _contexts.game.ReplaceSimulationTick((int)(FIRST_TICK + 30u));

            sync.Execute();

            Assert.That(_sender.Snapshots.Count, Is.EqualTo(2));
            Assert.That(_sender.Snapshots[1].LifetimeSeconds,
                Is.EqualTo((EXPIRES_AT_TICK - FIRST_TICK - 30u) * SimulationTime.TICK_DELTA));
        }

        [Test]
        public void ExpiredZone_IsNotBroadcastOrSentToANewPlayer()
        {
            CreateZone(MOB_ID);
            CreatePlayer();
            _sender.Players.Add(PLAYER_ID);
            _contexts.game.ReplaceSimulationTick((int)EXPIRES_AT_TICK);

            new SynchronizeZoneVisualsSystem(_contexts, _sender, _catalog,
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            ).Execute();
            new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            ).Execute();

            Assert.That(_sender.Zones, Is.Empty);
            Assert.That(_sender.Snapshots, Is.Empty);
        }

        [Test]
        public void LatePlayer_ReceivesARestingArrowAfterItsFlightLifetimeHasEnded()
        {
            CreatePlayer();
            _sender.Players.Add(PLAYER_ID);
            uint restEndsAtTick = EXPIRES_AT_TICK + 60u;
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            projectile.AddProjectileResting(restEndsAtTick, 0u, _position, new float3(0f, 0f, 1f));
            _contexts.game.ReplaceSimulationTick((int)(EXPIRES_AT_TICK + 15u));
            IExecuteSystem sync = new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            );

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.RestSnapshots.Count, Is.EqualTo(1));
            Assert.That(_sender.RestSnapshotPlayers, Is.EqualTo(new[] { PLAYER_ID }));
            Assert.That(_sender.RestSnapshots[0].DefinitionId, Is.EqualTo(PROJECTILE_ID));
            Assert.That(_sender.RestSnapshots[0].UntilTick, Is.EqualTo(restEndsAtTick));
            Assert.That(_sender.SnapshotEvents, Is.EqualTo(new[] { "Rest" }));
        }

        [Test]
        public void FailedRestSnapshot_RetriesInsteadOfMarkingThePlayerKnown()
        {
            CreatePlayer();
            _sender.Players.Add(PLAYER_ID);
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            projectile.AddProjectileResting(EXPIRES_AT_TICK, 0u, _position, new float3(0f, 0f, 1f));
            _sender.CanSendRestSnapshot = false;
            IExecuteSystem sync = new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            );
            sync.Execute();
            _sender.CanSendRestSnapshot = true;

            sync.Execute();
            sync.Execute();

            Assert.That(_sender.RestSnapshots.Count, Is.EqualTo(1));
            Assert.That(_sender.SnapshotEvents, Is.EqualTo(new[] { "Rest" }));
        }

        [Test]
        public void ExpiredRest_IsNotSentToANewPlayer()
        {
            CreatePlayer();
            _sender.Players.Add(PLAYER_ID);
            GameEntity projectile = CreateProjectile(MOB_ID, PREDICTION_KEY);
            projectile.AddProjectileResting(EXPIRES_AT_TICK, 0u, _position, new float3(0f, 0f, 1f));
            _contexts.game.ReplaceSimulationTick((int)EXPIRES_AT_TICK);

            new SendLastingCombatVisualsToNewPlayersSystem(_contexts, _sender, _catalog,
                projectileVisualMessageBuilderDependency: _testComposition.Get<ProjectileVisualMessageBuilder>(),
                zoneVisualMessageBuilderDependency: _testComposition.Get<ZoneVisualMessageBuilder>()
            ).Execute();

            Assert.That(_sender.RestSnapshots, Is.Empty);
        }

        private GameEntity CreateMob()
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.AddNetworkId(MOB_ID);
            mob.isMob = true;
            mob.AddPosition(_position);
            mob.AddRotation(quaternion.identity);
            mob.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);

            return mob;
        }

        private GameEntity CreatePlayer()
        {
            GameEntity player = _contexts.game.CreateEntity();
            player.AddNetworkId(PLAYER_ID);
            player.isPlayer = true;

            return player;
        }

        private void CreatePlayerAction()
        {
            GameEntity player = CreatePlayer();
            player.AddInput(new InputCommand(
                LOCAL_TICK,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                0,
                FIRST_TICK
            ));
            player.AddCombatActionState(new CombatActionState
            {
                ActionId = ACTION_ID,
                DefinitionId = ACTION_ID,
                ActionInstanceId = ACTION_INSTANCE_ID,
                ActionStartedAtTick = FIRST_TICK - 1u,
                PhaseIndex = (byte)CombatActionPhase.Active,
                PhaseStartedAtTick = FIRST_TICK,
                PhaseEndsAtTick = FIRST_TICK + 1u,
                ClaimedTick = FIRST_TICK - 1u
            });
        }

        private GameEntity CreateProjectile(uint sourceNetworkId, uint predictionKey)
        {
            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(_position);
            projectile.AddVelocity(_velocity);
            projectile.AddProjectile(
                PROJECTILE_ID, sourceNetworkId, predictionKey, FIRST_TICK, EXPIRES_AT_TICK, FULL_POTENCY, LAUNCH_SPEED
            );

            return projectile;
        }

        private GameEntity CreateZone(uint ownerNetworkId)
        {
            GameEntity zone = _contexts.game.CreateEntity();
            zone.AddPosition(_position);
            zone.AddZone(ZONE_ID, ownerNetworkId, EXPIRES_AT_TICK, FIRST_TICK, default);

            return zone;
        }

        private sealed class RecordingSender : ICombatVisualSender
        {
            public readonly List<ProjectileVisualMessage> Projectiles = new();
            public readonly List<ProjectileCancelMessage> Cancellations = new();
            public readonly List<ProjectileRestMessage> Rests = new();
            public readonly List<string> ProjectileEvents = new();
            public readonly List<ZoneVisualMessage> Zones = new();
            public readonly List<ZoneRemovedMessage> RemovedZones = new();
            public readonly List<ZoneVisualMessage> Snapshots = new();
            public readonly List<uint> SnapshotPlayers = new();
            public readonly HashSet<uint> Players = new();
            public readonly List<ProjectileRestMessage> RestSnapshots = new();
            public readonly List<uint> RestSnapshotPlayers = new();
            public readonly List<string> SnapshotEvents = new();
            public bool CanSendSnapshot = true;
            public bool CanSendRestSnapshot = true;

            public void BroadcastProjectile(ProjectileVisualMessage message)
            {
                Projectiles.Add(message);
                ProjectileEvents.Add("Spawn");
            }

            public void CancelProjectile(ProjectileCancelMessage message)
            {
                Cancellations.Add(message);
                ProjectileEvents.Add("Cancel");
            }

            public void RestProjectile(ProjectileRestMessage message)
            {
                Rests.Add(message);
                ProjectileEvents.Add("Rest");
            }

            public void BroadcastZone(ZoneVisualMessage message)
            {
                Zones.Add(message);
            }

            public void RemoveZone(ZoneRemovedMessage message)
            {
                RemovedZones.Add(message);
            }

            public bool CanSendToPlayer(uint networkId)
            {
                return Players.Contains(networkId);
            }

            public bool TrySendZoneSnapshot(uint networkId, ZoneVisualMessage message)
            {
                bool canSend = CanSendSnapshot && CanSendToPlayer(networkId);

                if (canSend == false)
                    return false;

                SnapshotPlayers.Add(networkId);
                Snapshots.Add(message);

                return true;
            }

            public bool TrySendProjectileRestSnapshot(uint networkId, ProjectileRestMessage message)
            {
                bool canSend = CanSendSnapshot && CanSendRestSnapshot && CanSendToPlayer(networkId);

                if (canSend == false)
                    return false;

                RestSnapshotPlayers.Add(networkId);
                RestSnapshots.Add(message);
                SnapshotEvents.Add("Rest");

                return true;
            }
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
