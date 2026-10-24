using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class MobSwimmingHitboxTests
    {
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const uint SWIMMING_TICK = 10u;
        private const uint ACTION_TICK = 11u;
        private const uint IDLE_TICK = 12u;
        private const uint LAND_TICK = 13u;
        private const float GOBLIN_PIVOT_HEIGHT = 1.1f;
        private const float POINT_RADIUS = 0.01f;
        private const float FULL_DAMAGE = 1f;
        private readonly float3 _feet = new float3(10f, 3f, -5f);
        private readonly float3 _lyingTorsoCenter = new float3(0f, 1.1f, -0.47f);
        private readonly float3 _lyingHeadCenter = new float3(0f, 1.055f, -0.02f);

        private Contexts _contexts;
        private MobSettings _settings;
        private CombatCatalog _catalog;
        private MobSpeciesDefinition _goblin;
        private MobEntityFactory _factory;
        private ResolveMobHitboxesSystem _resolve;
        private RecordCombatHistorySystem _record;
        private CombatHistory _history;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly ReplicatedChangeApplier _replicatedChangeApplier;
        private readonly ReplicatedComponentCatalog _replicatedComponentCatalog;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSwimmingHitboxTests()
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _replicatedChangeApplier = _testComposition.Get<ReplicatedChangeApplier>();
            _replicatedComponentCatalog = _testComposition.Get<ReplicatedComponentCatalog>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _goblin = Load(GOBLIN_PATH);
            _settings.AddSpeciesForAuthoring(_goblin);
            _settings.AddSpeciesForAuthoring(Load(WOLF_PATH));
            _settings.AddSpeciesForAuthoring(Load(BAT_PATH));
            _factory = new MobEntityFactory(_contexts, new NetworkIdAllocator(_contexts), _catalog, _settings);
            _resolve = new ResolveMobHitboxesSystem(_contexts, _settings, _catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>()
            );
            _history = new CombatHistory();
            _record = new RecordCombatHistorySystem(_contexts, _history, _catalog, combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_settings);
        }

        [TestCase(0f)]
        [TestCase(90f)]
        public void SwimmingGoblin_IsHitAtTheLyingTorsoAndHead_AndMissedAtTheStandingTorso(float yawDegrees)
        {
            Assert.That(_goblin.SwimmingHitboxPivotHeight, Is.EqualTo(GOBLIN_PIVOT_HEIGHT), "Height matches CharacterSwimPose");
            GameEntity goblin = Create(_goblin, yawDegrees);
            BodyHitbox standing = goblin.bodyHitbox.Value;
            goblin.isSwimming = true;
            _resolve.Execute();
            BodyHitbox lying = goblin.bodyHitbox.Value;
            CombatHitShape atTorso = At(goblin, _lyingTorsoCenter);
            CombatHitShape atHead = At(goblin, _lyingHeadCenter);
            CombatHitShape atOldTorso = At(goblin, standing.Torso.Center);

            Assert.That(lying.Torso.Center.x, Is.EqualTo(_lyingTorsoCenter.x).Within(0.0001f));
            Assert.That(lying.Torso.Center.y, Is.EqualTo(_lyingTorsoCenter.y).Within(0.0001f));
            Assert.That(lying.Torso.Center.z, Is.EqualTo(_lyingTorsoCenter.z).Within(0.0001f));
            Assert.That(lying.Torso.Size, Is.EqualTo(new float3(0.36f, 0.36f, 0.54f)));
            Assert.That(IsHit(atTorso, standing, goblin), Is.False, "Before the fix the hit passed through the lying torso");
            Assert.That(IsHit(atTorso, lying, goblin), Is.True);
            Assert.That(IsHit(atOldTorso, standing, goblin), Is.True);
            Assert.That(IsHit(atOldTorso, lying, goblin), Is.False, "Original standing box no longer catches empty space below the body");
            Assert.That(ZoneOf(atHead, lying, goblin), Is.EqualTo(BodyHitbox.HEAD_ZONE));
            Assert.That(goblin.capsuleShape.Height, Is.EqualTo(_goblin.Height), "Hits do not change movement shape");
        }

        [Test]
        public void SwimmingActionAndLand_KeepTheSameHitboxInHistoryAndReplication()
        {
            GameEntity goblin = Create(_goblin, 90f);
            GameEntity mirror = new Contexts().game.CreateEntity();
            ReplicatedComponentCatalog replicated = _replicatedComponentCatalog;
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
            ReplicationWriter packet = new ReplicationWriter();
            tracker.Track(goblin);
            tracker.WriteEverything(packet);
            _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, replicated, _replicatedChangeApplier.NothingSkipped);
            Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(_goblin.Hitbox));

            goblin.isSwimming = true;
            RecordAndReplicate(SWIMMING_TICK, goblin, mirror, tracker, packet);
            BodyHitbox lying = goblin.bodyHitbox.Value;
            Assert.That(lying.Equals(_goblin.Hitbox), Is.False);

            goblin.ReplaceCombatActionState(new CombatActionState { ActionId = (ushort)CombatActionId.CreatureAttack });
            RecordAndReplicate(ACTION_TICK, goblin, mirror, tracker, packet);
            Assert.That(goblin.bodyHitbox.Value, Is.EqualTo(_goblin.Hitbox), "Goblin stands upright while drawing");

            goblin.ReplaceCombatActionState(default);
            RecordAndReplicate(IDLE_TICK, goblin, mirror, tracker, packet);
            Assert.That(goblin.bodyHitbox.Value, Is.EqualTo(lying), "Lies down again after ending an action in water");

            goblin.isSwimming = false;
            RecordAndReplicate(LAND_TICK, goblin, mirror, tracker, packet);
            Assert.That(goblin.bodyHitbox.Value, Is.EqualTo(_goblin.Hitbox), "Original boxes return on land");
            Assert.That(_history.TryGetPose(SWIMMING_TICK, goblin.networkId.Value, out CombatHistoryPose past), Is.True);
            Assert.That(past.Hitbox, Is.EqualTo(lying), "Standing upright does not overwrite the past shape");
            List<CombatHitShape> zones = new List<CombatHitShape>();
            past.Hitbox.AddZonesTo(zones, past.Position, past.Rotation, BodyHitbox.TORSO_ZONE, FULL_DAMAGE);
            Assert.That(
                _combatHitQuery.TryHit(At(goblin, _lyingTorsoCenter), new HitboxPose(past.NetworkId, zones), out _), Is.True,
                "Rewinding to a swimming tick hits the lying torso");

            packet.Clear();
            _resolve.Execute();
            Assert.That(tracker.TryWriteChanges(packet), Is.False, "Unchanged shape does not create network changes every tick");
            tracker.Stop();
        }

        [TestCase(WOLF_PATH)]
        [TestCase(BAT_PATH)]
        public void SwimmingSpeciesWithoutPivot_KeepsTheRestHitbox(string path)
        {
            MobSpeciesDefinition species = Load(path);
            Assert.That(species.SwimmingHitboxPivotHeight, Is.Zero);
            GameEntity mob = Create(species, 0f);
            mob.isSwimming = true;
            _resolve.Execute();

            Assert.That(mob.bodyHitbox.Value, Is.EqualTo(species.Hitbox));
        }

        [Test]
        public void ClientMirror_KeepsTheReplicatedShapeWithoutResolvingItLocally()
        {
            GameEntity mirror = Create(_goblin, 0f);
            mirror.isClientMirror = true;
            mirror.isSwimming = false;
            BodyHitbox replicated = _goblin.Hitbox.TippedForward(GOBLIN_PIVOT_HEIGHT);
            mirror.ReplaceBodyHitbox(replicated);
            _resolve.Execute();

            Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(replicated));
        }

        private void RecordAndReplicate(uint tick, GameEntity goblin, GameEntity mirror, ReplicatedEntityTracker tracker, ReplicationWriter packet)
        {
            _contexts.game.ReplaceSimulationTick((int)tick);
            _resolve.Execute();
            _record.Execute();
            packet.Clear();
            Assert.That(tracker.TryWriteChanges(packet), Is.True);
            _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, _replicatedComponentCatalog, _replicatedChangeApplier.NothingSkipped);
            Assert.That(_history.TryGetPose(tick, goblin.networkId.Value, out CombatHistoryPose pose), Is.True);
            Assert.That(pose.Hitbox, Is.EqualTo(goblin.bodyHitbox.Value));
            Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(pose.Hitbox));
        }

        private GameEntity Create(MobSpeciesDefinition species, float yawDegrees)
        {
            return _factory.Create(species, new MobSpawn(_feet, math.radians(yawDegrees)));
        }

        private MobSpeciesDefinition Load(string path)
        {
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(path);
            Assert.That(species, Is.Not.Null, path);

            return species;
        }

        private CombatHitShape At(GameEntity mob, float3 localPoint)
        {
            float3 center = mob.position.Value + math.mul(mob.rotation.Value, localPoint);

            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, POINT_RADIUS, 0f, 0f, BodyHitbox.TORSO_ZONE, FULL_DAMAGE);
        }

        private bool IsHit(CombatHitShape attack, BodyHitbox hitbox, GameEntity mob)
        {
            List<CombatHitShape> zones = new List<CombatHitShape>();
            hitbox.AddZonesTo(zones, mob.position.Value, mob.rotation.Value, BodyHitbox.TORSO_ZONE, FULL_DAMAGE);

            return _testComposition.Get<CombatHitQuery>().TryHit(attack, new HitboxPose(mob.networkId.Value, zones), out _);
        }

        private byte ZoneOf(CombatHitShape attack, BodyHitbox hitbox, GameEntity mob)
        {
            List<CombatHitShape> zones = new List<CombatHitShape>();
            hitbox.AddZonesTo(zones, mob.position.Value, mob.rotation.Value, BodyHitbox.TORSO_ZONE, FULL_DAMAGE);
            Assert.That(
                _testComposition.Get<CombatHitQuery>().TryHit(attack, new HitboxPose(mob.networkId.Value, zones), out CombatHitResult result), Is.True);

            return result.ZoneIndex;
        }
    }
}
