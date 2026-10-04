using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Вода гасит снаряд: влетев, он теряет скорость, в ней падает круче и бьёт слабее.</summary>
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
        private const int MAX_TICKS = 30;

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
            _catalog.ApplyM5BaselineForAuthoring();
            _arrow = _catalog.Definitions.ProjectileById(ARROW_ID);
            _world = new WaterWorld();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void ArrowFlyingIntoWater_LosesItsWaterShareOfSpeedOnce()
        {
            float3 position = new float3(0f, 1f, 0f);
            float3 velocity = new float3(10f, -10f, 0f);
            int ticks = FlyUntilInWater(_arrow, ref position, ref velocity);

            Assert.That(ticks, Is.LessThan(MAX_TICKS), "стрела так и не влетела в воду");
            Assert.That(velocity.x, Is.EqualTo(10f * _arrow.WaterSpeedShare).Within(TOLERANCE));

            ProjectileMotion.MoveThroughVoxels(_world, _arrow, ref position, ref velocity, out _);

            Assert.That(velocity.x, Is.EqualTo(10f * _arrow.WaterSpeedShare).Within(TOLERANCE), "в воде скорость теряется один раз");
        }

        [Test]
        public void ArrowInWater_FallsWithStrongerGravity()
        {
            float3 position = new float3(0f, -5f, 0f);
            float3 velocity = new float3(5f, 0f, 0f);

            ProjectileMotion.MoveThroughVoxels(_world, _arrow, ref position, ref velocity, out _);

            float waterGravity = _arrow.Gravity * _arrow.WaterGravityScale;
            Assert.That(_arrow.WaterGravityScale, Is.GreaterThan(1f));
            Assert.That(velocity.y, Is.EqualTo(waterGravity * SimulationTime.TICK_DELTA).Within(TOLERANCE));
        }

        [Test]
        public void HitFromWater_DealsTheWaterShareOfDamage()
        {
            float damageInAir = DamageOfAHitAt(new float3(0f, 5f, 0f));
            float damageInWater = DamageOfAHitAt(new float3(0f, -5f, 0f));

            Assert.That(damageInAir, Is.GreaterThan(0f));
            Assert.That(damageInWater, Is.EqualTo(damageInAir * _arrow.WaterDamageShare).Within(TOLERANCE));
        }

        [Test]
        public void ProjectileWithoutWaterDrag_KeepsSpeedFallAndDamage()
        {
            ProjectileDefinition harpoon = ProjectileDefinition.Create(HARPOON_ID, 30f, _arrow.Gravity, _arrow.Radius).WithoutWaterDrag();
            float3 position = new float3(0f, 1f, 0f);
            float3 velocity = new float3(10f, -10f, 0f);

            FlyUntilInWater(harpoon, ref position, ref velocity);
            float verticalBefore = velocity.y;
            ProjectileMotion.MoveThroughVoxels(_world, harpoon, ref position, ref velocity, out _);

            Assert.That(velocity.x, Is.EqualTo(10f).Within(TOLERANCE));
            Assert.That(velocity.y - verticalBefore, Is.EqualTo(harpoon.Gravity * SimulationTime.TICK_DELTA).Within(TOLERANCE));
            Assert.That(ProjectileMotion.DamageShareAt(_world, harpoon, position), Is.EqualTo(1f));
            Object.DestroyImmediate(harpoon);
        }

        private int FlyUntilInWater(ProjectileDefinition projectile, ref float3 position, ref float3 velocity)
        {
            int ticks = 0;

            while (ProjectileMotion.IsInWater(_world, position) == false && ticks < MAX_TICKS)
            {
                ProjectileMotion.MoveThroughVoxels(_world, projectile, ref position, ref velocity, out _);
                ticks++;
            }

            return ticks;
        }

        /// <summary>Стрела без скорости прямо в цели: попадание в первый же тик.</summary>
        private float DamageOfAHitAt(float3 targetFeet)
        {
            _contexts = new Contexts();
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, _world, _catalog));
            systems.Initialize();

            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(targetFeet + new float3(0f, 1f, 0f));
            projectile.AddVelocity(float3.zero);
            projectile.AddProjectile(_arrow.Id, SHOOTER_ID, 1u, 0u, 90u, FULL_DAMAGE);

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
