using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Упреждение проверяется реальным полётом 30 Гц рядом с равномерно движущимся телом.</summary>
    /// <remarks>
    /// Выстрел собирается так же, как у гоблина: точка упреждения, поднятая прицелом на дугу
    /// (<see cref="ProjectileArcAim"/>), и общий прямой вылет со стороны лука (<see cref="ProjectileLaunch.FromBody"/>).
    /// </remarks>
    [TestFixture]
    public sealed class ProjectileLeadFlightTests
    {
        private const float SHOOTER_HEIGHT = 1.32f;
        private const float BODY_HEIGHT = 1.8f;
        private const float BODY_RADIUS = 0.3f;
        private const float SHOOTER_RADIUS = 0.28f;
        private const float MAX_MISS_DISTANCE = 0.08f;
        private const float MIN_SEGMENT_SQUARED = 0.000001f;
        private const ushort GOBLIN_SHOT_ID = 302;
        private readonly EmptyWorld _world = new();

        private CombatCatalogData _definitions;
        private TrackedProjectileCombatTargetingData _targeting;

        [SetUp]
        public void SetUp()
        {
            _definitions = CombatCatalogDefaults.CreateM5Baseline();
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
            target.AddBodyHitbox(BodyHitbox.Standing(BODY_RADIUS, BODY_HEIGHT));
            float3 targetVelocity = new(sideways, vertical, away);
            target.AddVelocity(targetVelocity);
            float3 point = ProjectileLeadAim.PointOf(_world, shooter, target, _targeting);
            ProjectileDefinition arrow = _targeting.Projectile;
            float3 aimPoint = ProjectileArcAim.PointFor(_world, arrow, shooter.position.Value, SHOOTER_HEIGHT, point);
            float3 chest = ProjectileLaunchPoint.AtChestOf(shooter.position.Value, SHOOTER_HEIGHT);
            ProjectileLaunch launch = ProjectileLaunch.FromBody(_world, arrow, shooter.position.Value, SHOOTER_HEIGHT, aimPoint, aimPoint - chest, arrow.Speed);
            float3 position = launch.Position;
            float3 velocity = launch.Velocity;
            float3 center = target.position.Value + new float3(0f, BODY_HEIGHT * 0.5f, 0f);
            float closest = float.MaxValue;
            float3 previousOffset = position - center;

            int straightTicks = ProjectileFall.StraightTicksOf(arrow, math.length(velocity));

            for (int tick = 1; tick <= arrow.LifetimeTicks; tick++)
            {
                bool isFalling = tick - 1 >= straightTicks;
                ProjectileMotion.MoveThroughVoxels(_world, arrow, isFalling, ref position, ref velocity, out _);
                float3 currentCenter = center + targetVelocity * (tick * SimulationTime.TICK_DELTA);
                float3 offset = position - currentCenter;
                float3 segment = offset - previousOffset;
                float fraction = math.saturate(-math.dot(previousOffset, segment) / math.max(math.lengthsq(segment), MIN_SEGMENT_SQUARED));
                closest = math.min(closest, math.length(previousOffset + segment * fraction));
                previousOffset = offset;
            }

            Assert.That(closest, Is.LessThan(MAX_MISS_DISTANCE), "Uniform motion must not guarantee a dodge; aim spread is tested separately.");
        }

        private static void DestroyAll(IEnumerable<CombatDefinition> definitions)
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
