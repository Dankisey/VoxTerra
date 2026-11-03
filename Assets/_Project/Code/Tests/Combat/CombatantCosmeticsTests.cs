using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatantCosmeticsTests
    {
        private const string MARKED_STATUS_NAME = "Marked";
        private const string WOLF_BITE_NAME = "WolfBite";
        private const ushort SPECIES_ID = 1;
        private const float FACING_FORWARD = 0f;
        private const uint START_TICK = 100u;
        private const float POTENCY = 1f;
        private const float PLAYER_HEALTH = 100f;
        private const float BITE = 20f;
        private const byte PLAYER_TEAM = 0;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;

        private Contexts _server;
        private GameContext _client;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _species;
        private NetworkIdAllocator _networkIds;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _health;
        private readonly CombatantOutlinePicker _combatantOutlinePicker;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly HealthBarRules _healthBarRules;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly ReplicatedChangeApplier _replicatedChangeApplier;
        private readonly ReplicatedComponentCatalog _replicatedComponentCatalog;
        private readonly SpawnProtectionGiver _spawnProtectionGiver;
        private readonly StatusApplier _statusApplier;
        private readonly CombatModeRules _combatModeRules = new CombatModeRules();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatantCosmeticsTests()
        {
            _combatantOutlinePicker = _testComposition.Get<CombatantOutlinePicker>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _healthBarRules = _testComposition.Get<HealthBarRules>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
            _replicatedChangeApplier = _testComposition.Get<ReplicatedChangeApplier>();
            _replicatedComponentCatalog = _testComposition.Get<ReplicatedComponentCatalog>();
            _spawnProtectionGiver = _testComposition.Get<SpawnProtectionGiver>();
            _statusApplier = _testComposition.Get<StatusApplier>();
        }

        [SetUp]
        public void SetUp()
        {
            _server = new Contexts();
            _client = new Contexts().game;
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, FindBaselineAction(WOLF_BITE_NAME));
            _networkIds = new NetworkIdAllocator(_server);
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_server, _networkIds, _catalog, _mobSettings);

            _health = new Systems();
            _health.Add(new ValidateDamageRequestsSystem(_server, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            _health.Add(new FilterDamageByPvPSystem(_server, playerInteractionDependency: _testComposition.Get<PlayerInteraction>()));
            _health.Add(new FilterInvulnerableDamageSystem(_server, _catalog, combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>()));
            _health.Add(new ApplyDamageSystem(_server, _catalog,
                    combatDamageDependency: _testComposition.Get<CombatDamage>(),
                    combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(),
                    combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                    livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                    combatModeRules: _combatModeRules
                ));
            _health.Add(new CleanupDamageRequestsSystem(_server));
            _health.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _health.TearDown();
            Object.DestroyImmediate(_mobSettings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void MarkedMob_ShowsTheMarkOutline_OnTheClientMirror()
        {
            GameEntity player = CreatePlayer();
            GameEntity mob = _mobs.Create(_species, new MobSpawn(float3.zero, FACING_FORWARD));
            _statusApplier.Apply(mob, MarkedStatus(), player.networkId.Value, POTENCY, START_TICK);

            GameEntity mirror = MirrorOf(mob);
            CombatantOutline outline = _combatantOutlinePicker.Pick(mirror, _catalog.Definitions, START_TICK + 1u);

            Assert.That(outline, Is.EqualTo(CombatantOutline.Marked));
        }

        [Test]
        public void UnmarkedMob_HasNoOutline()
        {
            GameEntity mob = _mobs.Create(_species, new MobSpawn(float3.zero, FACING_FORWARD));

            CombatantOutline outline = _combatantOutlinePicker.Pick(MirrorOf(mob), _catalog.Definitions, START_TICK);

            Assert.That(outline, Is.EqualTo(CombatantOutline.None));
        }

        [Test]
        public void InvulnerableMarkedMob_ShowsInvulnerability()
        {
            GameEntity player = CreatePlayer();
            GameEntity mob = _mobs.Create(_species, new MobSpawn(float3.zero, FACING_FORWARD));
            _statusApplier.Apply(mob, MarkedStatus(), player.networkId.Value, POTENCY, START_TICK);
            _spawnProtectionGiver.Give(mob, _catalog.Definitions.Health, START_TICK);

            CombatantOutline outline = _combatantOutlinePicker.Pick(MirrorOf(mob), _catalog.Definitions, START_TICK + 1u);

            Assert.That(outline, Is.EqualTo(CombatantOutline.Invulnerable));
        }

        [Test]
        public void HitPlayer_ShowsTheHealthBar_AndItFadesAfterItsTime()
        {
            int shownTicks = new HealthBarSettings().ShownTicks;
            GameEntity player = CreatePlayer();
            GameEntity mob = _mobs.Create(_species, new MobSpawn(float3.zero, FACING_FORWARD));
            bool isShownBeforeHit = _healthBarRules.IsShownAt(MirrorOf(player), START_TICK, shownTicks);

            RequestDamage(player, mob, BITE);
            RunHealthTick(START_TICK);
            GameEntity mirror = MirrorOf(player);

            Assert.That(isShownBeforeHit, Is.False, "Unhurt target has no health bar");
            Assert.That(_healthBarRules.IsShownAt(mirror, START_TICK + 1u, shownTicks), Is.True, "Health bar appears after a hit");
            Assert.That(_healthBarRules.ShareOf(mirror), Is.LessThan(1f), "Health bar shows health lost");
            Assert.That(
                _healthBarRules.IsShownAt(mirror, START_TICK + (uint)shownTicks, shownTicks), Is.False, "Fades after its duration");
        }

        private GameEntity CreatePlayer()
        {
            GameEntity entity = _server.game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isPlayer = true;
            entity.AddPosition(new float3(0f, 0f, 1f));
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            entity.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(PLAYER_TEAM);
            entity.AddPvPEnabled(false);
            entity.AddCombatActionState(default(CombatActionState));
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        private GameEntity MirrorOf(GameEntity server)
        {
            ReplicatedComponentCatalog replicated = _replicatedComponentCatalog;
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = _client.CreateEntity();
            mirror.isClientMirror = true;

            tracker.Track(server);
            tracker.WriteEverything(packet);
            tracker.Stop();
            _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, replicated, _replicatedChangeApplier.NothingSkipped);

            return mirror;
        }

        private void RequestDamage(GameEntity target, GameEntity source, float amount)
        {
            _server.game.CreateEntity().AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                amount,
                CombatSourceKind.Action,
                (ushort)CombatActionId.Katana,
                0,
                0,
                START_TICK,
                0u,
                false
            );
        }

        private void RunHealthTick(uint tick)
        {
            if (_server.game.hasSimulationTick)
                _server.game.ReplaceSimulationTick((int)tick);
            else
                _server.game.SetSimulationTick((int)tick);

            _health.Execute();
            _health.Cleanup();
        }

        private StatusDefinition MarkedStatus()
        {
            foreach (StatusDefinition status in _catalog.Definitions.Statuses)
            {
                if (status != null && status.name == MARKED_STATUS_NAME)
                    return status;
            }

            Assert.Fail("Starter catalog lacks status " + MARKED_STATUS_NAME);

            return null;
        }

        private CombatActionDefinition FindBaselineAction(string actionName)
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == actionName)
                    return action;
            }

            Assert.Fail("Starter catalog lacks action " + actionName);

            return null;
        }
    }
}
