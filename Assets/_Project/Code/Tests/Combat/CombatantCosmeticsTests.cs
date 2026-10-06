using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net.Replication;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Косметика бойца — обводка и полоска здоровья — решается по компонентам и одинакова для игрока и существа.</summary>
    /// <remarks>
    /// Проверяется на зеркале клиента, а не на серверной сущности: компоненты в него кладёт репликатор,
    /// и именно там раньше пропадала обводка метки у существа и полоска здоровья у игрока. Существо
    /// собирает та же фабрика, что у сервера, статусы и здоровье — из настоящего стартового каталога.
    /// </remarks>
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
        private const float PLAYER_HEIGHT = 1.9375f;

        private Contexts _server;
        private GameContext _client;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _species;
        private NetworkIdAllocator _networkIds;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _health;

        [SetUp]
        public void SetUp()
        {
            _server = new Contexts();
            _client = new Contexts().game;
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _species = MobSpeciesDefinition.Create(SPECIES_ID, FindBaselineAction(WOLF_BITE_NAME));
            _networkIds = new NetworkIdAllocator(_server);
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_server, _networkIds, _catalog, _mobSettings);

            _health = new Systems();
            _health.Add(new ValidateDamageRequestsSystem(_server));
            _health.Add(new FilterDamageByPvPSystem(_server));
            _health.Add(new FilterInvulnerableDamageSystem(_server, _catalog));
            _health.Add(new ApplyDamageSystem(_server, _catalog));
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

        /// <remarks>Так это и сломалось: метка на существе ставилась, а обводки не было.</remarks>
        [Test]
        public void MarkedMob_ShowsTheMarkOutline_OnTheClientMirror()
        {
            GameEntity player = CreatePlayer();
            GameEntity mob = _mobs.Create(_species, MobSpawn.At(float3.zero, FACING_FORWARD));
            StatusApplier.Apply(mob, MarkedStatus(), player.networkId.Value, POTENCY, START_TICK);

            GameEntity mirror = MirrorOf(mob);
            CombatantOutline outline = CombatantOutlinePicker.Pick(mirror, _catalog.Definitions, START_TICK + 1u);

            Assert.That(outline, Is.EqualTo(CombatantOutline.Marked));
        }

        [Test]
        public void UnmarkedMob_HasNoOutline()
        {
            GameEntity mob = _mobs.Create(_species, MobSpawn.At(float3.zero, FACING_FORWARD));

            CombatantOutline outline = CombatantOutlinePicker.Pick(MirrorOf(mob), _catalog.Definitions, START_TICK);

            Assert.That(outline, Is.EqualTo(CombatantOutline.None));
        }

        /// <remarks>Обводка одна, и неуязвимость для смотрящего важнее метки: по неуязвимому бить бесполезно.</remarks>
        [Test]
        public void InvulnerableMarkedMob_ShowsInvulnerability()
        {
            GameEntity player = CreatePlayer();
            GameEntity mob = _mobs.Create(_species, MobSpawn.At(float3.zero, FACING_FORWARD));
            StatusApplier.Apply(mob, MarkedStatus(), player.networkId.Value, POTENCY, START_TICK);
            SpawnProtectionGiver.Give(mob, _catalog.Definitions.Health, START_TICK);

            CombatantOutline outline = CombatantOutlinePicker.Pick(MirrorOf(mob), _catalog.Definitions, START_TICK + 1u);

            Assert.That(outline, Is.EqualTo(CombatantOutline.Invulnerable));
        }

        /// <remarks>Так это и сломалось: полоска здоровья была только у существ.</remarks>
        [Test]
        public void HitPlayer_ShowsTheHealthBar_AndItFadesAfterItsTime()
        {
            int shownTicks = new HealthBarSettings().ShownTicks;
            GameEntity player = CreatePlayer();
            GameEntity mob = _mobs.Create(_species, MobSpawn.At(float3.zero, FACING_FORWARD));
            bool isShownBeforeHit = HealthBarRules.IsShownAt(MirrorOf(player), START_TICK, shownTicks);

            RequestDamage(player, mob, BITE);
            RunHealthTick(START_TICK);
            GameEntity mirror = MirrorOf(player);

            Assert.That(isShownBeforeHit, Is.False, "по нетронутому полоски нет");
            Assert.That(HealthBarRules.IsShownAt(mirror, START_TICK + 1u, shownTicks), Is.True, "после попадания полоска есть");
            Assert.That(HealthBarRules.ShareOf(mirror), Is.LessThan(1f), "полоска показывает потерю");
            Assert.That(HealthBarRules.IsShownAt(mirror, START_TICK + (uint)shownTicks, shownTicks), Is.False, "через своё время гаснет");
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

        /// <summary>Зеркало клиента, получившее всё, что знает о сущности сервер.</summary>
        private GameEntity MirrorOf(GameEntity server)
        {
            ReplicatedComponentCatalog replicated = ReplicatedComponentCatalog.Game;
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
            ReplicationWriter packet = new ReplicationWriter();
            GameEntity mirror = _client.CreateEntity();
            mirror.isClientMirror = true;

            tracker.Track(server);
            tracker.WriteEverything(packet);
            tracker.Stop();
            ReplicatedChangeApplier.Apply(packet.Written, mirror, replicated, ReplicatedChangeApplier.NothingSkipped);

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

            Assert.Fail("в стартовом каталоге нет статуса " + MARKED_STATUS_NAME);

            return null;
        }

        private CombatActionDefinition FindBaselineAction(string actionName)
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == actionName)
                    return action;
            }

            Assert.Fail("в стартовом каталоге нет действия " + actionName);

            return null;
        }
    }
}
