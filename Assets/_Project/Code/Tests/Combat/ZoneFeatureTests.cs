using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Zone;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ZoneFeatureTests
    {
        private const ushort ZONE_ID = 1;
        private const ushort PHYSICAL_DAMAGE_TYPE_ID = 1;
        private const uint VISITOR_ID = 2u;
        private const uint NO_OWNER = 0u;
        private const float FULL_POTENCY = 1f;
        private const float ZONE_RADIUS = 2f;
        private const float ZONE_HEIGHT = 2f;
        private const int ZONE_LIFETIME_TICKS = 30;
        private const int STAY_PERIOD_TICKS = 5;
        private const uint STAY_PERIOD = STAY_PERIOD_TICKS;
        private const float ENTER_DAMAGE = 10f;
        private const float STAY_DAMAGE = 1f;
        private const float VISITOR_RADIUS = 0.4f;
        private const float VISITOR_HEIGHT = 1.6875f;
        private const float FULL_HEALTH = 100f;
        private const uint FIRST_TICK = 1u;
        private const uint LAST_CHECKED_TICK = FIRST_TICK + STAY_PERIOD * 2u;

        private readonly float3 _zonePosition = float3.zero;
        private readonly float3 _inside = new float3(0f, 0f, 1f);
        private readonly float3 _outside = new float3(0f, 0f, 6f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(TestCatalog());
            _systems = CreateSystems();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Enter_FiresOnceWhileTheTargetStaysInside()
        {
            GameEntity visitor = CreateVisitor(_inside);
            PlaceZone(FIRST_TICK);

            ZoneHits firstTick = RunTick(FIRST_TICK, visitor);
            int laterEnters = 0;

            for (uint tick = FIRST_TICK + 1u; tick <= LAST_CHECKED_TICK; tick++)
                laterEnters += RunTick(tick, visitor).Enters;

            Assert.That(firstTick.Enters, Is.EqualTo(1), "Target inside at zone creation did not enter");
            Assert.That(laterEnters, Is.EqualTo(0), "Entry repeated without the target leaving");
        }

        [Test]
        public void Enter_FiresAgainWhenTheTargetLeavesAndComesBack()
        {
            GameEntity visitor = CreateVisitor(_inside);
            PlaceZone(FIRST_TICK);

            ZoneHits entered = RunTick(FIRST_TICK, visitor);
            visitor.ReplacePosition(_outside);
            ZoneHits left = RunTick(FIRST_TICK + 1u, visitor);
            visitor.ReplacePosition(_inside);
            ZoneHits cameBack = RunTick(FIRST_TICK + 2u, visitor);

            Assert.That(entered.Enters, Is.EqualTo(1));
            Assert.That(left.Enters, Is.EqualTo(0), "Exit fired as entry");
            Assert.That(cameBack.Enters, Is.EqualTo(1), "Returning target did not enter again");
        }

        [Test]
        public void Enter_IsCheckedEveryTickNotOnlyOnTheStayPeriod()
        {
            GameEntity visitor = CreateVisitor(_outside);
            PlaceZone(FIRST_TICK);
            uint betweenStayPeriods = FIRST_TICK + 2u;

            RunTick(FIRST_TICK, visitor);
            RunTick(FIRST_TICK + 1u, visitor);
            visitor.ReplacePosition(_inside);
            ZoneHits steppedIn = RunTick(betweenStayPeriods, visitor);

            Assert.That(steppedIn.Enters, Is.EqualTo(1), "Entry waited for the stay period");
            Assert.That(steppedIn.Stays, Is.EqualTo(0), "Stay fired outside its period");
        }

        [Test]
        public void Stay_FiresOnItsPeriod()
        {
            GameEntity visitor = CreateVisitor(_inside);
            PlaceZone(FIRST_TICK);
            List<uint> stayTicks = new List<uint>();

            for (uint tick = FIRST_TICK; tick <= LAST_CHECKED_TICK; tick++)
            {
                if (RunTick(tick, visitor).Stays > 0)
                    stayTicks.Add(tick);
            }

            uint[] expectedStayTicks =
            {
                FIRST_TICK,
                FIRST_TICK + STAY_PERIOD,
                FIRST_TICK + STAY_PERIOD * 2u
            };

            Assert.That(stayTicks, Is.EqualTo(expectedStayTicks));
        }

        private GameEntity CreateVisitor(float3 position)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(VISITOR_ID);
            entity.AddPosition(position);
            entity.AddCapsuleShape(VISITOR_RADIUS, VISITOR_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);

            return entity;
        }

        private void PlaceZone(uint tick)
        {
            _contexts.game.CreateEntity().AddZoneSpawnRequest(ZONE_ID, NO_OWNER, _zonePosition, FULL_POTENCY, tick);
        }

        private ZoneHits RunTick(uint tick, GameEntity visitor)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
            ZoneHits hits = HitsOn(visitor.networkId.Value);
            _systems.Cleanup();

            return hits;
        }

        private ZoneHits HitsOn(uint targetNetworkId)
        {
            int enters = 0;
            int stays = 0;

            foreach (GameEntity request in _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities())
            {
                DamageRequestComponent damage = request.damageRequest;

                if (damage.TargetNetworkId != targetNetworkId)
                    continue;

                if (damage.Amount == ENTER_DAMAGE)
                    enters++;

                if (damage.Amount == STAY_DAMAGE)
                    stays++;
            }

            return new ZoneHits(enters, stays);
        }

        private Systems CreateSystems()
        {
            EmptyWorld world = new EmptyWorld();

            Systems systems = new Systems();
            systems.Add(new SpawnRequestedZonesSystem(_contexts, _catalog));
            systems.Add(new EmitZoneEnterEffectsSystem(_contexts, world, _catalog,
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                    combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>(),
                    zoneEffectEmitterDependency: _testComposition.Get<ZoneEffectEmitter>(),
                    zoneFiringOrderDependency: _testComposition.Get<ZoneFiringOrder>()
                ));
            systems.Add(new EmitZoneStayEffectsSystem(_contexts, world, _catalog,
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                    combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                    teamRelationDependency: _testComposition.Get<TeamRelation>(),
                    zoneEffectEmitterDependency: _testComposition.Get<ZoneEffectEmitter>(),
                    zoneFiringOrderDependency: _testComposition.Get<ZoneFiringOrder>()
                ));
            systems.Add(new DestroyExpiredZonesSystem(_contexts));
            systems.Add(new CleanupZoneSpawnRequestsSystem(_contexts));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private CombatCatalogData TestCatalog()
        {
            DamageTypeDefinition physical = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>().Create(PHYSICAL_DAMAGE_TYPE_ID);

            ZoneDefinition zone = _testComposition.Get<ZoneDefinition.ZoneDefinitionCreator>().Create(
                ZONE_ID,
                ZONE_RADIUS,
                ZONE_HEIGHT,
                ZONE_LIFETIME_TICKS,
                STAY_PERIOD_TICKS
            )
                .WithEnterEffects(new DamageCombatEffectData(ENTER_DAMAGE, physical))
                .WithStayEffects(new DamageCombatEffectData(STAY_DAMAGE, physical));

            return new CombatCatalogData(
                new AbilityDefinition[0],
                new StatusDefinition[0],
                new StatDefinition[0],
                new[] { physical },
                new WeaponDefinition[0],
                new ProjectileDefinition[0],
                new[] { zone }
            );
        }

        private readonly struct ZoneHits
        {
            public readonly int Enters;
            public readonly int Stays;

            public ZoneHits(int enters, int stays)
            {
                Enters = enters;
                Stays = stays;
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
