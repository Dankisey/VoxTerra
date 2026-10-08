using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Одно правило вылета для всех стрелков: со стороны лука, прямо в точку прицела, дальше обычная тяжесть.</summary>
    /// <remarks>
    /// Решение пользователя 2026-10-07: автоматической поправки на дальность у вылета нет ни у кого.
    /// Упреждение и навес существа — забота его прицела (<c>AimMobRangedAttacksSystem</c>), а не физики снаряда.
    /// </remarks>
    [TestFixture]
    public sealed class ProjectileLaunchRuleTests
    {
        private const ushort ARROW_ID = 1;
        private const ushort BOW_WEAPON_ID = 2;
        private const uint SHOOTER_ID = 7u;
        private const uint RELEASE_TICK = 20u;
        private const float FULL_CHARGE = 1f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float GOBLIN_HEIGHT = 1.32f;
        private const float SHOOTER_RADIUS = 0.3f;
        private const float CHEST_SHARE = 0.65f;
        private const float POSITION_TOLERANCE = 0.005f;
        private const float MAX_DIRECTION_ERROR_DEGREES = 0.05f;
        private const float FULL_POTENCY = 1f;
        private const ushort GOBLIN_SHOT_ID = 302;
        private const uint TARGET_ID = 8u;
        private const int WORLD_SEED = 4417;
        private const float FULL_HEALTH = 100f;
        private const int MAX_FLIGHT_TICKS = 90;

        /// <summary>Середина кистей на полном натяжении от точки груди, в осях прицела (вправо, вверх, вперёд), м.</summary>
        /// <remarks>Снято с позы лука 2026-10-07 (<c>BowLaunchOffsetMeasurementTests</c>).</remarks>
        private static readonly float3 _measuredBowSide = new float3(0.421f, -0.209f, 0.305f);

        private static readonly float3 _shoulderCamera = new float3(0.75f, 1.48f, -2f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private ChargedShotCombatEffectData _shot;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)RELEASE_TICK);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _arrow = _catalog.Definitions.ProjectileById(ARROW_ID);
            _shot = ShotOf(_catalog.Definitions.BowWeaponById(BOW_WEAPON_ID).Shot);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        /// <summary>Стрела игрока выходит со стороны лука и летит прямо в точку под перекрестием, без подъёма на дальность.</summary>
        [Test]
        public void PlayerArrow_LeavesFromTheBowSide_StraightAtTheAimPoint()
        {
            float3 feet = float3.zero;
            float3 camera = feet + _shoulderCamera;
            float3 aimPoint = camera + new float3(0f, 0f, 14f);
            InputCommand command = LevelCommand(camera, aimPoint);

            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(new SolidCellWorld(), _catalog.Aim, _shot, FULL_CHARGE, feet, PLAYER_HEIGHT, command);

            float3 expected = BowSideOf(feet, PLAYER_HEIGHT, aimPoint);
            AssertLaunch(launch.Position, launch.Velocity, expected, aimPoint, ChargedSpeed());
        }

        /// <summary>Сторона лука за блоком — стрела выходит из груди: из-за угла не стреляют.</summary>
        [Test]
        public void PlayerArrow_WithTheBowSideBehindABlock_LeavesFromTheChest()
        {
            float3 feet = new float3(0.8f, 0f, 0.3f);
            float3 camera = feet + _shoulderCamera;
            float3 aimPoint = camera + new float3(0f, 0f, 14f);
            SolidCellWorld world = new SolidCellWorld(new int3(1, 1, 0));
            float3 chest = ChestOf(feet, PLAYER_HEIGHT);
            float3 bowSide = BowSideOf(feet, PLAYER_HEIGHT, aimPoint);

            Assert.That(world.IsSolid((int3)math.floor(chest)), Is.False, "грудь свободна");
            Assert.That(world.IsSolid((int3)math.floor(bowSide)), Is.True, "сторона лука в блоке");

            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(world, _catalog.Aim, _shot, FULL_CHARGE, feet, PLAYER_HEIGHT, LevelCommand(camera, aimPoint));

            AssertLaunch(launch.Position, launch.Velocity, chest, aimPoint, ChargedSpeed());
        }

        /// <summary>Существо стреляет по тому же правилу: сторона лука, уменьшенная по его росту, и прямо в точку прицела.</summary>
        /// <remarks>Масштаб — рост формы к росту игрока, так же как арматура существ масштабируется от формы.</remarks>
        [Test]
        public void CreatureArrow_LeavesFromItsScaledBowSide_StraightAtTheAimPoint()
        {
            float3 feet = new float3(2f, 0f, 1f);
            float3 aimPoint = new float3(5f, 2.5f, 15f);
            GameEntity shooter = _contexts.game.CreateEntity();
            shooter.AddNetworkId(SHOOTER_ID);
            shooter.AddPosition(feet);
            shooter.AddCapsuleShape(SHOOTER_RADIUS, GOBLIN_HEIGHT);
            float3 direction = math.normalize(aimPoint - ChestOf(feet, GOBLIN_HEIGHT));
            _contexts.game.CreateEntity().AddProjectileSpawnRequest(ARROW_ID, SHOOTER_ID, aimPoint, direction, FULL_POTENCY, RELEASE_TICK);

            new SpawnRequestedProjectilesSystem(_contexts, new SolidCellWorld(), _catalog, null).Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            float3 expected = BowSideOf(feet, GOBLIN_HEIGHT, aimPoint);
            AssertLaunch(arrow.position.Value, arrow.velocity.Value, expected, aimPoint, _arrow.Speed);
        }

        /// <summary>Гоблин попадает тем же прямым вылетом: навес и упреждение заложены в его точку прицела.</summary>
        /// <remarks>
        /// Весь серверный путь: прицел (<c>AimMobRangedAttacksSystem</c>), выпуск инструкции, рождение снаряда
        /// и живой полёт по отрезкам. Разброс по телу настоящий (голова/торс, 0.7 полуразмера), цель стоит
        /// или идёт равномерно.
        /// </remarks>
        [TestCase(14f, 0f, 0f)]
        [TestCase(14f, 5f, 0f)]
        [TestCase(20f, -4f, 3f)]
        [TestCase(8f, 0f, -5f)]
        public void GoblinArrow_ThroughTheServerPath_HitsAStillOrSteadilyMovingTarget(float distance, float sideways, float away)
        {
            SolidCellWorld world = new SolidCellWorld();
            GameEntity goblin = CreateGoblin();
            float3 targetVelocity = new float3(sideways, 0f, away);
            GameEntity target = CreateWalkingTarget(new float3(0f, 0f, distance), targetVelocity);
            WorldSeed seed = new WorldSeed();
            seed.Assign(WORLD_SEED, default);

            new AimMobRangedAttacksSystem(_contexts, world, _catalog, seed).Execute();
            new FireActionInstructionsSystem(_contexts, world, _catalog).Execute();
            new SpawnRequestedProjectilesSystem(_contexts, world, _catalog, null).Execute();

            Assert.That(goblin.hasMobAimPoint, Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1), "гоблин выпустил стрелу");

            AdvanceProjectilesSystem flight = new AdvanceProjectilesSystem(_contexts, world, _catalog);
            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();

            for (int tick = 1; tick <= MAX_FLIGHT_TICKS && arrow.hasProjectileResting == false; tick++)
            {
                _contexts.game.ReplaceSimulationTick((int)RELEASE_TICK + tick);
                target.ReplacePosition(target.position.Value + targetVelocity * SimulationTime.TICK_DELTA);
                flight.Execute();
            }

            Assert.That(arrow.hasProjectileResting, Is.True, "стрела так и не остановилась");
            Assert.That(arrow.projectileResting.SurfaceNetworkId, Is.EqualTo(TARGET_ID), "стрела прошла мимо, остановилась в " + arrow.position.Value);
        }

        private float ChargedSpeed()
        {
            return ChargedShots.SpeedOf(_shot, FULL_CHARGE);
        }

        /// <summary>Ожидаемая точка вылета: грудь плюс замеренная сторона лука в осях направления «грудь → точка прицела».</summary>
        private static float3 BowSideOf(float3 feet, float height, float3 aimPoint)
        {
            float3 chest = ChestOf(feet, height);
            float3 forward = math.normalize(aimPoint - chest);
            float3 right = math.normalize(math.cross(math.up(), forward));
            float3 up = math.cross(forward, right);
            float3 offset = _measuredBowSide * (height / PLAYER_HEIGHT);

            return chest + right * offset.x + up * offset.y + forward * offset.z;
        }

        private static float3 ChestOf(float3 feet, float height)
        {
            return feet + new float3(0f, height * CHEST_SHARE, 0f);
        }

        private static void AssertLaunch(float3 position, float3 velocity, float3 expectedPosition, float3 aimPoint, float speed)
        {
            float positionError = math.distance(position, expectedPosition);
            float3 straight = math.normalize(aimPoint - position);
            float3 actual = math.normalize(velocity);
            float directionError = math.degrees(math.acos(math.clamp(math.dot(straight, actual), -1f, 1f)));

            Assert.That(
                positionError,
                Is.LessThan(POSITION_TOLERANCE),
                "вылет из " + position + ", ожидалось " + expectedPosition + " (ошибка " + positionError + " м)"
            );
            Assert.That(
                directionError,
                Is.LessThan(MAX_DIRECTION_ERROR_DEGREES),
                "направление отходит от прямой в точку прицела на " + directionError + "°"
            );
            Assert.That(math.length(velocity), Is.EqualTo(speed).Within(0.001f));
        }

        private GameEntity CreateGoblin()
        {
            uint drawTicks = (uint)_catalog.Definitions.ActionById(GOBLIN_SHOT_ID).WindupTicks;
            GameEntity goblin = _contexts.game.CreateEntity();
            goblin.isMob = true;
            goblin.isCanPerformCombatActions = true;
            goblin.AddNetworkId(SHOOTER_ID);
            goblin.AddPosition(float3.zero);
            goblin.AddCapsuleShape(SHOOTER_RADIUS, GOBLIN_HEIGHT);
            goblin.AddHealth(FULL_HEALTH, FULL_HEALTH);
            goblin.AddCombatActionTarget(TARGET_ID);
            goblin.AddCombatActionState(new CombatActionState
            {
                ActionId = (ushort)CombatActionId.CreatureAttack,
                DefinitionId = GOBLIN_SHOT_ID,
                PhaseIndex = (byte)CombatActionPhase.Active,
                ActionStartedAtTick = RELEASE_TICK - drawTicks,
                PhaseStartedAtTick = RELEASE_TICK,
                PhaseEndsAtTick = RELEASE_TICK + 3u,
                ActionInstanceId = 1u,
                ClaimedTick = RELEASE_TICK - drawTicks
            });

            return goblin;
        }

        /// <remarks>Коробки примерно как у игрока: торс и голова, чтобы разброс гоблина по телу был настоящим.</remarks>
        private GameEntity CreateWalkingTarget(float3 feet, float3 velocity)
        {
            BodyHitbox hitbox = new BodyHitbox(
                new BodyBox(new float3(0f, 0.9f, 0f), new float3(0.5f, 0.75f, 0.3f)),
                new BodyBox(new float3(0f, 1.55f, 0f), new float3(0.4f, 0.4f, 0.4f))
            );
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(feet);
            target.AddVelocity(velocity);
            target.AddCapsuleShape(SHOOTER_RADIUS, PLAYER_HEIGHT);
            target.AddBodyHitbox(hitbox);
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);
            target.AddCombatStatuses(default(CombatStatusBuffer));

            return target;
        }

        private static InputCommand LevelCommand(float3 camera, float3 aimPoint)
        {
            return new InputCommand(
                RELEASE_TICK,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1,
                RELEASE_TICK,
                camera,
                aimPoint
            );
        }

        private static ChargedShotCombatEffectData ShotOf(CombatActionDefinition shot)
        {
            foreach (ActionInstructionData instruction in shot.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData charged)
                        return charged;
                }
            }

            return null;
        }

        private sealed class SolidCellWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public SolidCellWorld()
            {
                _hasSolid = false;
            }

            public SolidCellWorld(int3 solid)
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
