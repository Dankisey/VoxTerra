using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileSegmentHitTests
    {
        private const ushort ARROW_ID = 1;
        private const uint SOURCE_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint FLIGHT_TICK = 10u;
        private const float FULL_HEALTH = 100f;
        private const float MOVEMENT_RADIUS = 0.3f;
        private const float MOVEMENT_HEIGHT = 0.75f;
        private const float FULL_DAMAGE = 1f;
        private const float NO_LAUNCH_SPEED = 0f;
        private const float SURFACE_TOLERANCE = 0.002f;
        private const float ANCHOR_TOLERANCE = 0.002f;

        private const float CORNER_DEPTH = 0.02f;

        /// <summary>Ближняя грань стены-блока; стрела летит к ней вдоль +Z и достаёт её в первом же подшаге.</summary>
        private const float WALL_FACE_Z = 0f;
        private const float BODY_BEFORE_WALL_FACE_Z = -0.1f;
        private const float BODY_BEHIND_WALL_FACE_Z = 0.2f;

        private static readonly float3 _wallShotStart = new float3(0.5f, 1.3f, -0.3f);

        /// <summary>Самая тонкая коробка среди существ.</summary>
        private static readonly BodyBox _batTorso = new BodyBox(new float3(0f, 0.3125f, 0f), new float3(0.28125f, 0.25f, 0.5f));

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private EmptyWorld _world;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            CombatCatalogTestFactory.ApplyBaseline(_catalog);
            _arrow = _catalog.Definitions.ProjectileById(ARROW_ID);
            _world = new EmptyWorld();
            _contexts.game.SetSimulationTick((int)FLIGHT_TICK);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        /// <remarks>
        /// Путь заходит в угол коробки на <c>CORNER_DEPTH</c> под 45°, а концы подшага лежат по обе стороны угла дальше
        /// радиуса стрелы: проверка шаром в концах подшага промахивалась, отрезок попадает.
        /// </remarks>
        [Test]
        public void ArrowCuttingTheCornerOfAThinBatTorso_HitsIt()
        {
            float3 direction = math.normalize(new float3(1f, 0f, -1f));
            float3 start = new float3(0f, 5f, 0f);
            float3 velocity = direction * _arrow.Speed;
            List<float3> ends = SubstepEndsOf(start, velocity);
            float3 middle = (ends[1] + ends[2]) * 0.5f;
            float3 outward = math.normalize(new float3(1f, 0f, 1f));
            float3 corner = middle + outward * CORNER_DEPTH;
            float3 cornerLocal = _batTorso.Center + new float3(_batTorso.Size.x, 0f, _batTorso.Size.z) * 0.5f;
            float3 feet = corner - cornerLocal;
            GameEntity bat = CreateTarget(feet, quaternion.identity, BatHitbox());
            float firstEndDistance = DistanceToTorso(ends[1], feet);
            float secondEndDistance = DistanceToTorso(ends[2], feet);
            float middleDistance = DistanceToTorso(middle, feet);

            Assert.That(firstEndDistance, Is.GreaterThan(_arrow.Radius), "конец подшага не должен касаться торса");
            Assert.That(secondEndDistance, Is.GreaterThan(_arrow.Radius), "конец подшага не должен касаться торса");
            Assert.That(middleDistance, Is.EqualTo(0f), "середина подшага лежит внутри торса");

            GameEntity projectile = CreateProjectile(start, velocity);
            new ProjectileFlight(_contexts.game, _world, _catalog).TryFlyAtPresent(projectile, _arrow, Targets(bat), FLIGHT_TICK);

            Assert.That(
                projectile.hasProjectileResting,
                Is.True,
                "стрела пролетела насквозь: концы подшага в " + firstEndDistance + " и " + secondEndDistance
                + " м от торса при радиусе " + _arrow.Radius + ", середина внутри"
            );
            Assert.That(projectile.projectileResting.SurfaceNetworkId, Is.EqualTo(TARGET_ID));
            Assert.That(DistanceToTorso(projectile.position.Value, feet), Is.LessThan(SURFACE_TOLERANCE), "контакт — на поверхности торса");
            Assert.That(DistanceToPath(projectile.position.Value, start, direction), Is.LessThan(_arrow.Radius + SURFACE_TOLERANCE));
        }

        [Test]
        public void ArrowHittingABox_StopsAtTheEntryPointOnItsFace()
        {
            float3 feet = new float3(0f, 0f, 5f);
            GameEntity target = CreateTarget(feet, quaternion.identity, BatHitbox());
            float3 start = new float3(0f, feet.y + _batTorso.Center.y, 3.9f);
            GameEntity projectile = CreateProjectile(start, new float3(0f, 0f, _arrow.Speed));
            float faceZ = feet.z + _batTorso.Center.z - _batTorso.Size.z * 0.5f;

            new ProjectileFlight(_contexts.game, _world, _catalog).TryFlyAtPresent(projectile, _arrow, Targets(target), FLIGHT_TICK);

            Assert.That(projectile.hasProjectileResting, Is.True);
            Assert.That(projectile.position.Value.z, Is.EqualTo(faceZ).Within(SURFACE_TOLERANCE), "контакт на передней грани торса");
        }

        [Test]
        public void BodyBeforeAWallInOneSubstep_IsHitFirst()
        {
            GameEntity target = CreateTarget(FeetWithTorsoFaceAt(BODY_BEFORE_WALL_FACE_Z), quaternion.identity, BatHitbox());
            GameEntity projectile = CreateProjectile(_wallShotStart, new float3(0f, 0f, _arrow.Speed));

            new ProjectileFlight(_contexts.game, WalledWorld(), _catalog).TryFlyAtPresent(projectile, _arrow, Targets(target), FLIGHT_TICK);

            Assert.That(projectile.hasProjectileResting, Is.True);
            Assert.That(
                projectile.projectileResting.SurfaceNetworkId,
                Is.EqualTo(TARGET_ID),
                "стрела остановилась о стену в z = " + projectile.position.Value.z + ", хотя грань тела ближе, z = " + BODY_BEFORE_WALL_FACE_Z
            );
            Assert.That(projectile.position.Value.z, Is.EqualTo(BODY_BEFORE_WALL_FACE_Z).Within(SURFACE_TOLERANCE));
        }

        [Test]
        public void WallBeforeABodyInOneSubstep_StopsTheArrow()
        {
            GameEntity target = CreateTarget(FeetWithTorsoFaceAt(BODY_BEHIND_WALL_FACE_Z), quaternion.identity, BatHitbox());
            GameEntity projectile = CreateProjectile(_wallShotStart, new float3(0f, 0f, _arrow.Speed));

            new ProjectileFlight(_contexts.game, WalledWorld(), _catalog).TryFlyAtPresent(projectile, _arrow, Targets(target), FLIGHT_TICK);

            Assert.That(projectile.hasProjectileResting, Is.True);
            Assert.That(projectile.projectileResting.SurfaceNetworkId, Is.EqualTo(ProjectileImpactEmitter.NO_TARGET));
            Assert.That(projectile.position.Value.z, Is.EqualTo(WALL_FACE_Z).Within(SURFACE_TOLERANCE));
        }

        /// <remarks>В истории цель стоит в точке A лицом вперёд, сейчас — на метр выше, сбоку и развёрнута.</remarks>
        [Test]
        public void CatchUpHit_AnchorsTheArrowToTheHistoricalPose()
        {
            float3 historicalFeet = new float3(0f, 0f, 3f);
            quaternion historicalRotation = quaternion.identity;
            float3 currentFeet = new float3(1f, 1f, 3.5f);
            quaternion currentRotation = quaternion.RotateY(math.PI * 0.5f);
            BodyHitbox hitbox = BatHitbox();
            GameEntity target = CreateTarget(currentFeet, currentRotation, hitbox);
            CombatHistory history = new CombatHistory();
            uint spawnTick = FLIGHT_TICK - 3u;

            for (uint tick = spawnTick; tick < FLIGHT_TICK; tick++)
            {
                history.BeginTick(tick);
                history.Record(new CombatHistoryPose
                {
                    NetworkId = TARGET_ID,
                    Position = historicalFeet,
                    Rotation = historicalRotation,
                    Hitbox = hitbox,
                    IsAlive = true
                });
            }

            float3 start = new float3(0f, _batTorso.Center.y, 1f);
            GameEntity projectile = CreateProjectile(start, new float3(0f, 0f, _arrow.Speed));

            new ProjectileFlight(_contexts.game, _world, _catalog).CatchUp(projectile, _arrow, Targets(target), history, spawnTick, FLIGHT_TICK);

            Assert.That(projectile.hasProjectileResting, Is.True);
            float3 contact = projectile.position.Value;
            float3 expectedLocal = math.mul(math.inverse(historicalRotation), contact - historicalFeet);
            float3 actualLocal = projectile.projectileResting.LocalPosition;

            Assert.That(
                math.distance(actualLocal, expectedLocal),
                Is.LessThan(ANCHOR_TOLERANCE),
                "якорь " + actualLocal + " посчитан не от исторической позы, ожидалось " + expectedLocal
            );
            Assert.That(math.distance(projectile.projectileResting.LocalDirection, new float3(0f, 0f, 1f)), Is.LessThan(0.05f));
        }

        [TestCase(false, false, 1, false)]
        [TestCase(true, false, 1, false)]
        [TestCase(true, true, 15, true)]
        [TestCase(true, true, 16, false)]
        public void CatchUp_UsesOnlyRecordedBodiesInsideTheRewindWindow(
            bool hasHistory, bool hasRecord, int age, bool expectedHit
        )
        {
            const uint SERVER_TICK = 40u;

            uint spawnTick = SERVER_TICK - (uint)age;
            float3 feet = new float3(0f, 0f, 5f);
            BodyHitbox body = BatHitbox();
            GameEntity target = CreateTarget(feet, quaternion.identity, body);
            CombatHistory history = hasHistory ? new CombatHistory() : null;

            if (hasHistory)
            {
                history.BeginTick(spawnTick);

                if (hasRecord)
                {
                    history.Record(new CombatHistoryPose
                    {
                        NetworkId = TARGET_ID,
                        Position = feet,
                        Rotation = quaternion.identity,
                        Hitbox = body,
                        IsAlive = true
                    });
                }
            }

            float3 start = new float3(0f, _batTorso.Center.y, 3.9f);
            GameEntity projectile = CreateProjectile(start, new float3(0f, 0f, _arrow.Speed));
            new ProjectileFlight(_contexts.game, _world, _catalog).CatchUp(projectile, _arrow, Targets(target), history, spawnTick, SERVER_TICK);

            Assert.That(projectile.hasProjectileResting, Is.EqualTo(expectedHit));

            if (expectedHit)
                Assert.That(projectile.projectileResting.SurfaceNetworkId, Is.EqualTo(TARGET_ID));
            else
                Assert.That(projectile.position.Value.z, Is.GreaterThan(feet.z), "полёт продолжается, нынешняя цель не подставляется");
        }

        private List<float3> SubstepEndsOf(float3 start, float3 velocity)
        {
            List<float3> ends = new List<float3> { start };
            float3 position = start;
            bool isInWater = ProjectileMotion.IsInWater(_world, position);
            int substeps = ProjectileMotion.BeginSubsteps(_arrow, isInWater, isFalling: true, ref velocity, out float substepTicks);

            for (int index = 0; index < substeps; index++)
            {
                position += ProjectileMotion.CalculateSubstep(_world, position, _arrow, ref velocity, substepTicks);
                ends.Add(position);
            }

            Assert.That(ends.Count, Is.GreaterThanOrEqualTo(3), "тест рассчитан на несколько подшагов за тик");

            return ends;
        }

        private static EmptyWorld WalledWorld()
        {
            return new EmptyWorld { HasSolid = true, Solid = new int3(0, 1, 0) };
        }

        private static float3 FeetWithTorsoFaceAt(float faceZ)
        {
            float centerZ = faceZ + _batTorso.Size.z * 0.5f;

            return new float3(_wallShotStart.x, _wallShotStart.y - _batTorso.Center.y, centerZ - _batTorso.Center.z);
        }

        private static BodyHitbox BatHitbox()
        {
            return new BodyHitbox(_batTorso, default(BodyBox));
        }

        private static float DistanceToTorso(float3 point, float3 feet)
        {
            float3 local = point - feet - _batTorso.Center;
            float3 half = _batTorso.Size * 0.5f;
            float3 outside = math.max(math.abs(local) - half, float3.zero);

            return math.length(outside);
        }

        private static float DistanceToPath(float3 point, float3 start, float3 direction)
        {
            float3 offset = point - start;

            return math.length(offset - direction * math.dot(offset, direction));
        }

        private GameEntity CreateProjectile(float3 position, float3 velocity)
        {
            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(position);
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(ARROW_ID, SOURCE_ID, 1u, 0u, FLIGHT_TICK + 90u, FULL_DAMAGE, NO_LAUNCH_SPEED);

            return projectile;
        }

        private GameEntity CreateTarget(float3 feet, quaternion rotation, BodyHitbox hitbox)
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(feet);
            target.AddRotation(rotation);
            target.AddCapsuleShape(MOVEMENT_RADIUS, MOVEMENT_HEIGHT);
            target.AddBodyHitbox(hitbox);
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);
            target.AddCombatStatuses(default(CombatStatusBuffer));

            return target;
        }

        private static List<GameEntity> Targets(GameEntity target)
        {
            return new List<GameEntity> { target };
        }

        private sealed class EmptyWorld : IWorld
        {
            public bool HasSolid;
            public int3 Solid;

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return HasSolid && math.all(worldPosition == Solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
