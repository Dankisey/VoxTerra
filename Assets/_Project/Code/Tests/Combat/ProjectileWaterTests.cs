using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileWaterTests
    {
        private const ushort ARROW_ID = 1;
        private const ushort HARPOON_ID = 99;
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;
        private const float FULL_DAMAGE = 1f;
        private const uint SHOOTER_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const float TOLERANCE = 0.0001f;
        private const float ARROW_SPEED = 30f;

        /// <summary>Медленнее блока за тик: стрела, стартующая в цели, не вылетает из неё за первый подшаг.</summary>
        private const float HIT_SPEED = 6f;

        /// <summary>Треть секунды: за столько стрела Minecraft в воде почти останавливается.</summary>
        private const int TICKS_TO_ALMOST_STOP = 10;

        private const float ALMOST_STOPPED_SHARE = 0.05f;

        /// <summary>Вода — всё ниже нуля, воздух — выше; твёрдых блоков нет.</summary>
        private const int WATER_TOP_Y = 0;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private WaterWorld _world;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            CombatCatalogTestFactory.ApplyBaseline(_catalog);
            _arrow = _catalog.Definitions.ProjectileById(ARROW_ID).WithRestTicks(0);
            _world = new WaterWorld();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void ArrowInWater_LosesSpeedEveryTickAndAlmostStopsInAThirdOfASecond()
        {
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(ARROW_SPEED, 0f, 0f);

            ProjectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);
            float afterOneTick = velocity.x;

            for (int tick = 1; tick < TICKS_TO_ALMOST_STOP; tick++)
                ProjectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);

            Assert.That(afterOneTick, Is.EqualTo(ARROW_SPEED * _arrow.WaterSpeedKeptPerTick).Within(TOLERANCE));
            Assert.That(velocity.x, Is.LessThan(ARROW_SPEED * ALMOST_STOPPED_SHARE), "как в Minecraft: стрела в воде почти останавливается");
            Assert.That(velocity.y, Is.LessThan(0f), "и тонет");
        }

        [Test]
        public void GravityInWater_IsTheSameAsInAir()
        {
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(5f, 0f, 0f);

            ProjectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);

            Assert.That(velocity.y, Is.EqualTo(_arrow.Gravity * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void ArrowAboveWater_FliesUntouched()
        {
            float3 position = new float3(0f, 5f, 0f);
            float3 velocity = new float3(ARROW_SPEED, 0f, 0f);

            ProjectileMotion.MoveThroughVoxels(_world, _arrow, isFalling: true, ref position, ref velocity, out _);

            Assert.That(velocity.x, Is.EqualTo(ARROW_SPEED).Within(TOLERANCE));
        }

        [Test]
        public void Hit_DealsDamageInShareOfItsSpeedToTheLaunchSpeed()
        {
            float3 flight = new float3(HIT_SPEED, 0f, 0f);
            float impactSpeed = math.length(SpeedAfterTickInAir(flight));

            float fullDamage = DamageOfAHitAt(new float3(0f, 5f, 0f), flight, impactSpeed);
            float halfDamage = DamageOfAHitAt(new float3(0f, 5f, 0f), flight, impactSpeed * 2f);

            Assert.That(fullDamage, Is.GreaterThan(0f));
            Assert.That(halfDamage, Is.EqualTo(fullDamage * 0.5f).Within(TOLERANCE), "как в Minecraft: урон — от скорости");
        }

        [Test]
        public void HitFromWater_IsWeakerBecauseTheWaterSlowedTheArrow()
        {
            float3 flight = new float3(HIT_SPEED, 0f, 0f);
            float launchSpeed = math.length(SpeedAfterTickInAir(flight));
            float3 slowed = flight * _arrow.WaterSpeedKeptPerTick + new float3(0f, _arrow.Gravity * SimulationTime.TICK_DELTA, 0f);

            float damageInAir = DamageOfAHitAt(new float3(0f, 5f, 0f), flight, launchSpeed);
            float damageInWater = DamageOfAHitAt(new float3(0f, -5f, 0f), flight, launchSpeed);

            // В воздухе первый тик — прямой участок (ProjectileFall): скорость не меняется. В воде стрела падает всегда.
            Assert.That(damageInWater, Is.EqualTo(damageInAir * math.length(slowed) / math.length(flight)).Within(TOLERANCE));
            Assert.That(damageInWater, Is.LessThan(damageInAir));
        }

        [Test]
        public void ProjectileWithoutWaterDrag_KeepsSpeedAndDamage()
        {
            ProjectileDefinition harpoon = ProjectileDefinition.Create(HARPOON_ID, ARROW_SPEED, _arrow.Gravity, _arrow.Radius).WithoutWaterDrag();
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(10f, 0f, 0f);

            ProjectileMotion.MoveThroughVoxels(_world, harpoon, isFalling: true, ref position, ref velocity, out _);

            Assert.That(velocity.x, Is.EqualTo(10f).Within(TOLERANCE));
            Object.DestroyImmediate(harpoon);
        }

        private float3 SpeedAfterTickInAir(float3 velocity)
        {
            return velocity + new float3(0f, _arrow.Gravity * SimulationTime.TICK_DELTA, 0f);
        }

        /// <summary>Стрела прямо в цели: попадание на первом же подшаге, со скоростью этого тика.</summary>
        private float DamageOfAHitAt(float3 targetFeet, float3 velocity, float launchSpeed)
        {
            _contexts = new Contexts();
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, _world, _catalog));
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, _catalog));
            systems.Initialize();

            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(targetFeet + new float3(0f, 1f, 0f));
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(_arrow.Id, SHOOTER_ID, 1u, 0u, 90u, FULL_DAMAGE, launchSpeed);

            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(targetFeet);
            target.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            target.AddHealth(100f, 100f);
            target.AddCombatStatuses(default(CombatStatusBuffer));
            _contexts.game.ReplaceSimulationTick(1);

            systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();
            systems.TearDown();

            Assert.That(requests.Length, Is.EqualTo(1), "стрела не попала");

            return requests[0].damageRequest.Amount;
        }

        private sealed class WaterWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return worldPosition.y < WATER_TOP_Y ? BlockType.Water : BlockType.Air;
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
