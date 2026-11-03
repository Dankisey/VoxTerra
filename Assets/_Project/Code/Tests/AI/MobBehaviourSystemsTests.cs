using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobBehaviourSystemsTests
    {
        private const string WOLF_BITE_NAME = "WolfBite";
        private const ushort SPECIES_ID = 1;
        private const uint START_TICK = 100u;
        private const float FACING_PLUS_Z = 0f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const int TICKS_TO_REACT = 40;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private NetworkIdAllocator _networkIds;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly MobBehaviourDefaults _mobBehaviourDefaults;
        private readonly MobFactionRules _mobFactionRules;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly StatusApplier _statusApplier;
        private readonly TeamRelation _teamRelation;
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobBehaviourSystemsTests()
        {
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _mobBehaviourDefaults = _testComposition.Get<MobBehaviourDefaults>();
            _mobFactionRules = _testComposition.Get<MobFactionRules>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _behaviour = _mobBehaviourDefaults.CreateWolf(_mobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions));
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, FindBaselineAction(WOLF_BITE_NAME));
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _networkIds = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog, _settings);

            MobBrain brain = new MobBrain();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    windupTrackingDependency: _testComposition.Get<WindupTracking>()
                ));
            _systems.Add(new NoticeMobAttackersSystem(_world.Contexts,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    teamRelationDependency: _teamRelation
                ));
            _systems.Add(new SenseMobTargetsSystem(_world.Contexts, _world, _settings, brain, _catalog,
                    combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                    mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    teamRelationDependency: _teamRelation,
                    voxelRaycastDependency: _testComposition.Get<VoxelRaycast>()
                ));
            _systems.Add(new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, new WorldSeed(),
                    bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobAttackerHistoryDependency: _testComposition.Get<MobAttackerHistory>(),
                    mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                    mobChaseRangeDependency: _testComposition.Get<MobChaseRange>(),
                    mobTargetMemoryDependency: _testComposition.Get<MobTargetMemory>(),
                    packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                    teamRelationDependency: _teamRelation,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    grabActionFinderDependency: new GrabActionFinder(),
                    strikeVolumeFinderDependency: _testComposition.Get<StrikeVolumeFinder>(),
                    movementStepDependency: _movementStep
                ));
            _systems.Add(new StartRequestedMobAttacksSystem(_world.Contexts, _settings,
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                    packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                    teamRelationDependency: _teamRelation
                ));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void WolfNextToAnEnemy_StartsItsBiteThroughTheRequest()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, 1.7f);

            int ticksToBite = RunUntil(() => wolf.combatActionState.Value.ActionId == (ushort)CombatActionId.CreatureAttack);

            Assert.That(ticksToBite, Is.LessThan(TICKS_TO_REACT), "The werewolf never bit");
            Assert.That(wolf.hasMobAttackSelfRequest, Is.False, "The request must be removed in the same tick");
        }

        [Test]
        public void EnemyInFrontInTheOpen_IsSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, 8.5f);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.True);
            Assert.That(wolf.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
        }

        [Test]
        public void EnemyBehindAWall_IsNotSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, 8.5f);
            PlaceWallAcrossZ(4, -3, 1);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.False);
        }

        [Test]
        public void EnemyStepsOutFromBehindTheCorner_IsSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(5.5f, 8.5f);
            PlaceWallAcrossZ(4, -3, 1);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.True);
        }

        [Test]
        public void EnemyBehindTheBack_IsNotSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, -6.5f);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.False);
        }

        [Test]
        public void EnemyWithOnlyFeetShowingUnderABeam_IsSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, 8.5f);
            int beamHeight = MovementTestWorld.FLAT_SURFACE_HEIGHT + 2;
            _world.PlaceBlocksInBox(new int3(-3, beamHeight, 4), new int3(3, beamHeight, 4), BlockType.Stone);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.True, "Feet are visible under the beam, so the enemy is visible");
        }

        [Test]
        public void InvisibleEnemy_IsNotPicked()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, 4.5f);
            MakeInvisible(player);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.False);
        }

        [Test]
        public void EnemyHittingFromBehind_BecomesTheTarget()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);
            RunTicks(1);
            Assert.That(wolf.hasMobSight, Is.False, "The werewolf cannot see behind itself");

            GameEntity hit = Hit(wolf, player, isIndirect: false);
            RunTicks(1, START_TICK + 1u);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 2u);

            Assert.That(wolf.hasMobTarget, Is.True, "The attacker must be remembered");
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.CHASE));
        }

        [Test]
        public void DamageFromAFriendlyFaction_DoesNotBecomeAnEnemy()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);
            wolf.ReplaceMobFaction(MobFaction.Creatures, _mobFactionRules.BitOf(MobFaction.Players), 0UL);
            GameEntity hit = Hit(wolf, player, isIndirect: false);
            RunTicks(1);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 1u);

            Assert.That(wolf.hasMobAttackedBy, Is.False);
            Assert.That(wolf.hasMobTarget, Is.False);
        }

        [Test]
        public void DamageFromANeutralFaction_ProvokesTheVictim()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);
            wolf.ReplaceMobFaction(MobFaction.Creatures, 0UL, 0UL);
            Assert.That(_teamRelation.AreEnemies(wolf, player), Is.False);
            GameEntity hit = Hit(wolf, player, isIndirect: false);
            RunTicks(1);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 1u);

            Assert.That(wolf.mobAttackedBy.IsProvoked, Is.True);
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(wolf.mobTarget.IsProvoked, Is.True);
            Assert.That(_teamRelation.AreEnemies(wolf, player), Is.True);
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.CHASE));
        }

        [Test]
        public void IndirectDamage_DoesNotRevealAnyone()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);

            GameEntity hit = Hit(wolf, player, isIndirect: true);
            RunTicks(1);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 1u);

            Assert.That(wolf.hasMobTarget, Is.False);
        }

        [Test]
        public void VisibleAttacker_IsPreferredToACloserEnemyWhoNeverAttacked()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, 10.5f);
            CreatePlayer(0.5f, 4.5f);
            GameEntity hit = Hit(wolf, attacker, false);

            RunTicks(1);
            hit.Destroy();

            Assert.That(wolf.mobSight.NetworkId, Is.EqualTo(attacker.networkId.Value));
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(attacker.networkId.Value));
        }

        [Test]
        public void SeveralVisibleAttackers_ChooseTheNearestRegardlessOfHitOrder()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity farther = CreatePlayer(0.5f, 12.5f);
            GameEntity nearer = CreatePlayer(0.5f, 8.5f);
            GameEntity firstHit = Hit(wolf, nearer, false);
            GameEntity secondHit = Hit(wolf, farther, false);

            RunTicks(1);
            firstHit.Destroy();
            secondHit.Destroy();

            Assert.That(wolf.mobAttackers.Value.Length, Is.EqualTo(2));
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(nearer.networkId.Value));
        }

        [Test]
        public void KnownUnseenAttacker_IsPreferredToAVisibleEnemyWhoNeverAttacked()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, -6.5f);
            GameEntity visible = CreatePlayer(0.5f, 4.5f);
            GameEntity hit = Hit(wolf, attacker, false);

            RunTicks(1);
            hit.Destroy();

            Assert.That(wolf.mobSight.NetworkId, Is.EqualTo(visible.networkId.Value));
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(attacker.networkId.Value));
        }

        [Test]
        public void KnownUnseenAttackers_ChooseTheNearestSavedPointBeforeTheNewestHit()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity nearer = CreatePlayer(0.5f, -5.5f);
            GameEntity farther = CreatePlayer(0.5f, -12.5f);
            GameEntity nearHit = Hit(wolf, nearer, false);
            RunTicks(1);
            nearHit.Destroy();
            PlaceWallAcrossZ(-3, -3, 1);
            GameEntity farHit = Hit(wolf, farther, false);

            DecideNow(wolf, START_TICK + 10u);
            farHit.Destroy();

            Assert.That(wolf.hasMobSight, Is.False);
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(nearer.networkId.Value));
        }

        [Test]
        public void ForgettingAnAttacker_KeepsItsPriorityWhenSeenAgain()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, -6.5f);
            GameEntity hit = Hit(wolf, attacker, false);
            RunTicks(1);
            hit.Destroy();
            PlaceWallAcrossZ(-3, -3, 1);
            uint forgottenTick = START_TICK + (uint)_behaviour.ForgetTargetAfterTicks + 10u;
            DecideNow(wolf, forgottenTick);
            Assert.That(wolf.hasMobTarget, Is.False);
            Assert.That(wolf.mobAttackers.Value.Length, Is.EqualTo(1), "The hit record survives forgetting the target");
            attacker.ReplacePosition(new GroundPositionFinder().At(0.5f, 10.5f));
            CreatePlayer(0.5f, 4.5f);

            DecideNow(wolf, forgottenTick + 10u);

            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(attacker.networkId.Value));
        }

        [Test]
        public void FullHeal_ClearsAttackerPriorityAndPersonalNeutralProvocation()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, 10.5f);
            wolf.ReplaceMobFaction(MobFaction.Creatures, 0UL, 0UL);
            GameEntity hit = Hit(wolf, attacker, false);
            RunTicks(1);
            hit.Destroy();
            Assert.That(_teamRelation.AreEnemies(wolf, attacker), Is.True);
            wolf.ReplaceHealth(wolf.health.Max, wolf.health.Max);

            DecideNow(wolf, START_TICK + 10u);

            Assert.That(wolf.mobAttackers.Value, Is.Empty);
            Assert.That(wolf.mobAttackers.ClearedAtTick, Is.EqualTo(START_TICK + 10u));
            Assert.That(wolf.hasMobAttackedBy, Is.False);
            Assert.That(wolf.hasMobTarget, Is.False);
            Assert.That(_teamRelation.AreEnemies(wolf, attacker), Is.False);
        }

        [Test]
        public void PartialHeal_KeepsTheAttackerHistory()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, 10.5f);
            GameEntity firstHit = Hit(wolf, attacker, false);
            GameEntity secondHit = Hit(wolf, attacker, false);
            RunTicks(1);
            firstHit.Destroy();
            secondHit.Destroy();
            wolf.ReplaceHealth(wolf.health.Current + 1f, wolf.health.Max);

            DecideNow(wolf, START_TICK + 10u);

            Assert.That(wolf.mobAttackers.Value.Length, Is.EqualTo(1));
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(attacker.networkId.Value));
        }

        [Test]
        public void TwoNeutralAttackers_RemainHostileAfterTheTargetChanges()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            wolf.ReplaceMobFaction(MobFaction.Creatures, 0UL, 0UL);
            GameEntity first = CreatePlayer(0.5f, 10.5f);
            GameEntity second = CreatePlayer(0.5f, 8.5f);
            GameEntity firstHit = Hit(wolf, first, false);
            GameEntity secondHit = Hit(wolf, second, false);
            RunTicks(1);
            firstHit.Destroy();
            secondHit.Destroy();
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(second.networkId.Value));
            first.ReplacePosition(new GroundPositionFinder().At(0.5f, 4.5f));

            DecideNow(wolf, START_TICK + 10u);

            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(first.networkId.Value));
            Assert.That(_teamRelation.AreEnemies(wolf, second), Is.True, "Changing the current target does not erase the second attacker");
        }

        [Test]
        public void DeadAttackerLosesItsMark_AndRespawnDoesNotRestoreIt()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, 10.5f);
            GameEntity closer = CreatePlayer(0.5f, 4.5f);
            GameEntity hit = Hit(wolf, attacker, false);
            RunTicks(1);
            hit.Destroy();
            attacker.isDead = true;
            attacker.ReplaceDeathTick(START_TICK + 1u);
            DecideNow(wolf, START_TICK + 10u);
            attacker.isDead = false;

            DecideNow(wolf, START_TICK + 20u);

            Assert.That(wolf.mobAttackers.Value, Is.Empty);
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(closer.networkId.Value));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EquallyDistantAttackers_ChooseTheLowerNetworkId(bool areVisible)
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            float z = areVisible ? 8.5f : -7.5f;
            GameEntity lowerId = CreatePlayer(-1.5f, z);
            GameEntity higherId = CreatePlayer(2.5f, z);
            GameEntity higherHit = Hit(wolf, higherId, false);
            GameEntity lowerHit = Hit(wolf, lowerId, false);

            RunTicks(1);
            higherHit.Destroy();
            lowerHit.Destroy();

            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(lowerId.networkId.Value));
        }

        [Test]
        public void IgnoredAttacker_RemainsIgnoredUntilItHitsAgain()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity attacker = CreatePlayer(0.5f, -6.5f);
            GameEntity firstHit = Hit(wolf, attacker, false);
            RunTicks(1);
            firstHit.Destroy();
            wolf.RemoveMobTarget();
            wolf.ReplaceMobIgnoredTarget(attacker.networkId.Value, uint.MaxValue);
            wolf.ReplaceMobBehaviourState(wolf.mobBehaviourState.StateIndex, START_TICK + 5u, START_TICK + 10u);
            DecideNow(wolf, START_TICK + 10u);
            Assert.That(wolf.hasMobTarget, Is.False, "An old hit record does not override rejecting an unreachable target");
            GameEntity secondHit = Hit(wolf, attacker, false);

            DecideNow(wolf, START_TICK + 20u);
            secondHit.Destroy();

            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(attacker.networkId.Value));
            Assert.That(wolf.hasMobIgnoredTarget, Is.False);
        }

        [Test]
        public void LostEnemy_IsSoughtAtItsLastPlace_ThenForgotten()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, 6.5f);
            RunTicks(TICKS_TO_REACT);
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.CHASE));
            float3 lastSeen = player.position.Value;

            PlaceWallAcrossZ(4, -3, 1);
            float3 hidden = new GroundPositionFinder().At(0.5f, 9.5f);
            player.ReplacePosition(hidden);
            uint lostAt = START_TICK + TICKS_TO_REACT;
            int trackTicks = _behaviour.TrackLostTargetTicks;
            RunTicks(trackTicks / 2, lostAt);

            Assert.That(wolf.hasMobSight, Is.False);
            Assert.That(wolf.mobMoveGoal.Point, Is.EqualTo(hidden), "The recently lost enemy is still sensed");

            uint trackOver = lostAt + (uint)trackTicks;
            RunTicks(1, trackOver);
            player.ReplacePosition(new GroundPositionFinder().At(0.5f, 12.5f));
            RunTicks(TICKS_TO_REACT, trackOver + 1u);

            Assert.That(wolf.hasMobTarget, Is.True, "Search continues after sensing ends");
            Assert.That(wolf.mobMoveGoal.Point, Is.EqualTo(hidden), "After sensing ends, search at the last known point");
            Assert.That(lastSeen, Is.Not.EqualTo(hidden));

            RunTicks(_behaviour.ForgetTargetAfterTicks, trackOver + 1u + TICKS_TO_REACT);

            Assert.That(wolf.hasMobTarget, Is.False, "A long-lost enemy is forgotten");
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.IDLE).Or.EqualTo(MobBehaviourDefaults.WANDER), "Calm down after forgetting");
        }

        [Test]
        public void SelfRequests_BecomeTheShieldAndAFullHealNextTick()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            StatusDefinition shield = _mobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions);
            wolf.ReplaceHealth(10f, wolf.health.Max);
            Systems effects = new Systems()
                .Add(new RequestMobStatusesAndHealsSystem(_world.Contexts))
                .Add(new ApplyStatusRequestsSystem(_world.Contexts, _catalog,
                    statusApplierDependency: _statusApplier,
                    statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
                ))
                .Add(new DispelStatusesSystem(_world.Contexts,
                    combatStatusWriterDependency: _testComposition.Get<CombatStatusWriter>(),
                    statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()
                ))
                .Add(new ApplyHealSystem(_world.Contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));

            wolf.ReplaceMobStatusSelfRequest(shield.Id, 0);
            SetTick(START_TICK);
            effects.Execute();

            Assert.That(
                _combatInvulnerability.IsInvulnerable(wolf, _catalog.Definitions, START_TICK + 1u), Is.True, "The shield was not applied");
            Assert.That(wolf.hasMobStatusSelfRequest, Is.False);

            wolf.ReplaceMobStatusSelfRequest(0, shield.Id);
            wolf.isMobFullHealSelfRequest = true;
            SetTick(START_TICK + 2u);
            effects.Execute();

            Assert.That(
                _combatInvulnerability.IsInvulnerable(wolf, _catalog.Definitions, START_TICK + 3u), Is.False, "The shield was not removed");
            Assert.That(wolf.health.Current, Is.EqualTo(wolf.health.Max), "Health was not fully restored");
            Assert.That(wolf.isMobFullHealSelfRequest, Is.False);
        }

        private GameEntity Hit(GameEntity target, GameEntity source, bool isIndirect)
        {
            target.ReplaceHealth(target.health.Current - 1f, target.health.Max);
            GameEntity hit = _world.Game.CreateEntity();
            hit.AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                1f,
                CombatSourceKind.Action,
                (ushort)CombatActionId.Katana,
                0,
                0,
                START_TICK,
                0u,
                isIndirect
            );
            hit.AddDamageApplied(1f, 1f);

            return hit;
        }

        private void DecideNow(GameEntity wolf, uint tick)
        {
            wolf.ReplaceMobBehaviourState(wolf.mobBehaviourState.StateIndex, wolf.mobBehaviourState.EnteredAtTick, tick);
            RunTicks(1, tick);
        }

        private string StateNameOf(GameEntity mob)
        {
            return _behaviour.StateAt(mob.mobBehaviourState.StateIndex).Name;
        }

        private GameEntity CreateWolf(float x, float z)
        {
            return _mobs.Create(_species, new MobSpawn(new GroundPositionFinder().At(x, z), FACING_PLUS_Z).WithHome());
        }

        private GameEntity CreatePlayer(float x, float z)
        {
            GameEntity entity = _world.Game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isPlayer = true;
            entity.AddPosition(new GroundPositionFinder().At(x, z));
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            entity.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(PLAYER_TEAM);
            entity.AddPvPEnabled(false);
            entity.AddCombatActionState(_combatActionStateMachine.Idle);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private void PlaceWallAcrossZ(int z, int fromX, int toX)
        {
            int floor = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;

            _world.PlaceBlocksInBox(new int3(fromX, floor, z), new int3(toX, floor + 2, z), BlockType.Stone);
        }

        private void MakeInvisible(GameEntity player)
        {
            foreach (StatusDefinition status in _catalog.Definitions.Statuses)
            {
                bool hidesCarrier = false;

                foreach (LastingEffectData effect in status.LastingEffects)
                    hidesCarrier |= effect is InvisibilityLastingEffectData;

                if (hidesCarrier == false)
                    continue;

                _statusApplier.Apply(player, status, player.networkId.Value, 1f, START_TICK);

                return;
            }

            Assert.Fail("The starter catalog has no invisibility status");
        }

        private int RunUntil(System.Func<bool> isDone)
        {
            for (int ticks = 0; ticks < TICKS_TO_REACT; ticks++)
            {
                Tick(START_TICK + (uint)ticks);

                if (isDone())
                    return ticks;
            }

            return TICKS_TO_REACT;
        }

        private void RunTicks(int count, uint firstTick = START_TICK)
        {
            for (int ticks = 0; ticks < count; ticks++)
                Tick(firstTick + (uint)ticks);
        }

        private void Tick(uint tick)
        {
            SetTick(tick);
            _systems.Execute();
            _systems.Cleanup();
        }

        private void SetTick(uint tick)
        {
            GameContext game = _world.Game;

            if (game.hasSimulationTick)
                game.ReplaceSimulationTick((int)tick);
            else
                game.SetSimulationTick((int)tick);
        }

        private CombatActionDefinition FindBaselineAction(string actionName)
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == actionName)
                    return action;
            }

            Assert.Fail("The starter catalog has no action " + actionName);

            return null;
        }
    }
}
