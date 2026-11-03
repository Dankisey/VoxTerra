using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileLeadFlightTests
    {
        private const float SHOOTER_HEIGHT = 1.53f;
        private const float BODY_HEIGHT = 1.8f;
        private const float BODY_RADIUS = 0.3f;
        private const float SHOOTER_RADIUS = 0.28f;
        private const float MAX_MISS_DISTANCE = 0.08f;
        private const float MIN_SEGMENT_SQUARED = 0.000001f;
        private const ushort GOBLIN_SHOT_ID = 302;
        private readonly EmptyWorld _world = new();

        private CombatCatalogData _definitions;
        private TrackedProjectileCombatTargetingData _targeting;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly ProjectileArcAim _projectileArcAim;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly ProjectileLeadAim _projectileLeadAim;
        private readonly ProjectileMotion _projectileMotion;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ProjectileLeadFlightTests()
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _projectileArcAim = _testComposition.Get<ProjectileArcAim>();
            _projectileFall = _testComposition.Get<ProjectileFall>();
            _projectileLaunchCreator = _testComposition.Get<ProjectileLaunchCreator>();
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
            _projectileLeadAim = _testComposition.Get<ProjectileLeadAim>();
            _projectileMotion = _testComposition.Get<ProjectileMotion>();
        }

        [SetUp]
        public void SetUp()
        {
            _definitions = _combatCatalogDefaults.CreateBaseline();
            _targeting = (TrackedProjectileCombatTargetingData)_definitions.ActionById(GOBLIN_SHOT_ID).Instructions[0].Targeting;
        }

        [TearDown]
        public void TearDown()
        {
            DestroyAll(_definitions.Abilities);
            DestroyAll(_definitions.Actions);
            DestroyAll(_definitions.Statuses);
            DestroyAll(_definitions.Stats);
            DestroyAll(_definitions.DamageTypes);
            DestroyAll(_definitions.Weapons);
            DestroyAll(_definitions.Projectiles);
            DestroyAll(_definitions.Zones);
            DestroyAll(_definitions.EffectSets);
        }

        [TestCase(6f, 3f, 0f, 0f)]
        [TestCase(10f, 6f, 0f, 0f)]
        [TestCase(16f, 3f, 0f, 0f)]
        [TestCase(16f, -6f, 0f, 0f)]
        [TestCase(16f, 6f, 3f, 0f)]
        [TestCase(16f, 6f, -3f, 0f)]
        [TestCase(16f, 6f, 0f, 2f)]
        [TestCase(16f, 0f, 6f, 0f)]
        [TestCase(16f, 6f, 0f, 0f, 8f)]
        [TestCase(16f, -3f, 0f, 0f, 12f)]
        [TestCase(10f, 3f, 3f, 0f, -8f)]
        public void GoblinShot_InterceptsConstantVelocityUsingTheActualProjectileMotion(float distance, float sideways, float vertical, float away, float initialHeight = 0f)
        {
            GameContext game = new();
            GameEntity shooter = game.CreateEntity();
            shooter.AddPosition(float3.zero);
            shooter.AddCapsuleShape(SHOOTER_RADIUS, SHOOTER_HEIGHT);
            GameEntity target = game.CreateEntity();
            target.AddPosition(new float3(0f, initialHeight, distance));
            target.AddBodyHitbox(new BodyHitbox(BODY_RADIUS, BODY_HEIGHT));
            float3 targetVelocity = new(sideways, vertical, away);
            target.AddVelocity(targetVelocity);
            float3 point = _projectileLeadAim.PointOf(_world, shooter, target, _targeting);
            ProjectileDefinition arrow = _targeting.Projectile;
            float3 aimPoint = _projectileArcAim.PointFor(_world, arrow, shooter.position.Value, SHOOTER_HEIGHT, point);
            float3 chest = _projectileLaunchPoint.AtChestOf(shooter.position.Value, SHOOTER_HEIGHT);
            ProjectileLaunch launch = _projectileLaunchCreator.FromBody(_world, arrow, shooter.position.Value, SHOOTER_HEIGHT, aimPoint, aimPoint - chest, arrow.Speed);
            float3 position = launch.Position;
            float3 velocity = launch.Velocity;
            float3 center = target.position.Value + new float3(0f, BODY_HEIGHT * 0.5f, 0f);
            float closest = float.MaxValue;
            float3 previousOffset = position - center;

            int straightTicks = _projectileFall.StraightTicksOf(arrow, math.length(velocity));

            for (int tick = 1; tick <= arrow.LifetimeTicks; tick++)
            {
                bool isFalling = tick - 1 >= straightTicks;
                _projectileMotion.MoveThroughVoxels(_world, arrow, isFalling, ref position, ref velocity, out _);
                float3 currentCenter = center + targetVelocity * (tick * SimulationTime.TICK_DELTA);
                float3 offset = position - currentCenter;
                float3 segment = offset - previousOffset;
                float fraction = math.saturate(-math.dot(previousOffset, segment) / math.max(math.lengthsq(segment), MIN_SEGMENT_SQUARED));
                closest = math.min(closest, math.length(previousOffset + segment * fraction));
                previousOffset = offset;
            }

            Assert.That(closest, Is.LessThan(MAX_MISS_DISTANCE), "Uniform motion must not guarantee a dodge; aim spread is tested separately.");
        }

        private void DestroyAll(IEnumerable<CombatDefinition> definitions)
        {
            foreach (CombatDefinition definition in definitions)
                Object.DestroyImmediate(definition);
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition) => BlockType.Air;
            public bool IsSolid(int3 worldPosition) => false;
            public bool IsResident(int3 chunkCoordinate) => true;
        }
    }
}
