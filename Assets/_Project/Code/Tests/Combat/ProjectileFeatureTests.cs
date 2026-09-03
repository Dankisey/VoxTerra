using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Авторитетная стрела: перемещение, первое попадание и опоздавший выпуск.</summary>
    [TestFixture]
    public sealed class ProjectileFeatureTests
    {
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;
        private const float PROJECTILE_DAMAGE_MULTIPLIER = 1f;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private BowWeaponDefinition _bow;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _arrow = _catalog.Definitions.ProjectileById(1);
            _bow = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void MoveThroughVoxels_AppliesGravityAndStopsAtTheFirstWall()
        {
            TestWorld world = new TestWorld(new int3(0, 1, 1));
            float3 position = new float3(0.5f, 1.5f, 0.5f);
            float3 velocity = new float3(0f, 0f, _arrow.Speed);

            bool hit = ProjectileMotion.MoveThroughVoxels(world, _arrow, ref position, ref velocity, out float3 impact);

            Assert.That(hit, Is.True);
            Assert.That(impact.z, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(velocity.y, Is.EqualTo(_arrow.Gravity * SimulationTime.TICK_DELTA).Within(0.0001f));
        }

        [Test]
        public void Advance_UsesTheLowestNetworkIdWhenTwoTargetsOverlap()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog));
            systems.Initialize();

            CreateProjectile(new float3(0f, 1f, 0f), float3.zero);
            CreateTarget(3u, new float3(0f, 0f, 0f));
            CreateTarget(2u, new float3(0f, 0f, 0f));
            SetTick(1u);

            systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(2u));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
        }

        [Test]
        public void Advance_ChecksTargetsAtEveryConfiguredSubstep()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog));
            systems.Initialize();

            CreateProjectile(new float3(0f, 1f, 0f), new float3(0f, 0f, 30f));
            CreateTarget(2u, new float3(0f, 0f, 0.4f));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
        }

        [Test]
        /// <remarks>
        /// Фаза начата в <b>заявленном</b> тике 6, а сервер стоит на тике 9: ровно так
        /// выглядит выстрел клиента, чьё намерение доехало с задержкой. Оси при этом одна —
        /// заявленный тик приходит уже переведённым в синхронную ось сети, — поэтому
        /// начало фазы и заявленный тик ввода обязаны совпадать, а разница с серверным
        /// тиком отрабатывается догоном на три шага.
        /// </remarks>
        public void SpawnRelease_FastForwardMatchesSteppingFromTheClaimedTick_WhenSimulationTickDiffers()
        {
            Systems systems = new Systems();
            systems.Add(new SpawnReleasedBowProjectilesSystem(_contexts, new TestWorld(), _catalog, null));
            systems.Initialize();

            GameEntity source = _contexts.game.CreateEntity();
            source.AddNetworkId(1u);
            source.AddPosition(float3.zero);
            source.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            source.AddInput(new InputCommand(
                8u,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1,
                6u));
            source.AddCombatActionState(
                (ushort)CombatActionId.Bow,
                (byte)CombatActionPhase.Release,
                6u,
                9u,
                0u,
                1u,
                0,
                0f,
                0u,
                1);
            SetTick(9u);

            systems.Execute();

            GameEntity projectile = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            float3 expectedPosition = new float3(0f, TARGET_HEIGHT * 0.65f, 0f);
            InputCommand input = source.input.Value;
            float maximumDistance = _bow.MinSpeed * _arrow.LifetimeTicks * SimulationTime.TICK_DELTA;
            float3 expectedDirection = BowMath.DirectionFromAimRay(
                new TestWorld(),
                _catalog.Aim,
                float3.zero,
                expectedPosition,
                input,
                maximumDistance);
            float3 expectedVelocity = expectedDirection * _bow.MinSpeed;

            ProjectileMotion.MoveThroughVoxels(new TestWorld(), _arrow, ref expectedPosition, ref expectedVelocity, out _);
            ProjectileMotion.MoveThroughVoxels(new TestWorld(), _arrow, ref expectedPosition, ref expectedVelocity, out _);
            ProjectileMotion.MoveThroughVoxels(new TestWorld(), _arrow, ref expectedPosition, ref expectedVelocity, out _);

            Assert.That(projectile.position.Value, Is.EqualTo(expectedPosition));
            Assert.That(projectile.velocity.Value, Is.EqualTo(expectedVelocity));
            systems.TearDown();
        }

        [Test]
        public void DirectionFromAimRay_CorrectsShoulderCameraOffset()
        {
            float3 launchPosition = new float3(0f, TARGET_HEIGHT * 0.65f, 0f);
            InputCommand input = new InputCommand(
                1u,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1);
            float3 direction = BowMath.DirectionFromAimRay(
                new TestWorld(),
                _catalog.Aim,
                float3.zero,
                launchPosition,
                input,
                _bow.MinSpeed * _arrow.LifetimeTicks * SimulationTime.TICK_DELTA);

            Assert.That(direction.x, Is.GreaterThan(0f));
            Assert.That(direction.z, Is.GreaterThan(0f));
        }

        private GameEntity CreateProjectile(float3 position, float3 velocity)
        {
            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(position);
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(_arrow.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER);

            return projectile;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(networkId);
            target.AddPosition(position);
            target.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            target.AddHealth(100f, 100f);

            return target;
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
        }

        private sealed class TestWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public TestWorld()
            {
                _hasSolid = false;
            }

            public TestWorld(int3 solid)
            {
                _hasSolid = true;
                _solid = solid;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _hasSolid && math.all(worldPosition == _solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
