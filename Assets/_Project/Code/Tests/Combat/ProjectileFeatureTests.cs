using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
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

        /// <summary>Снаряд без скорости вылета бьёт полной силой: урон от скорости здесь не проверяется.</summary>
        private const float NO_LAUNCH_SPEED = 0f;
        private const uint SHOOTER_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint RELEASE_TICK = 6u;
        private const float VELOCITY_TOLERANCE = 0.0001f;
        private const float POINT_TOLERANCE = 0.0001f;

        /// <summary>Камера у правого плеча и чуть выше глаз — как в боевом режиме.</summary>
        private static readonly float3 _shoulderCamera = new float3(0.75f, 1.48f, -2f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private ProjectileDefinition _arrow;
        private BowWeaponDefinition _bow;
        private ChargedShotCombatEffectData _arrowShot;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _arrow = _catalog.Definitions.ProjectileById(1).WithRestTicks(0);
            _bow = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            _arrowShot = ArrowShotOf(_bow.Shot);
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

            bool hit = ProjectileMotion.MoveThroughVoxels(world, _arrow, isFalling: true, ref position, ref velocity, out float3 impact);

            Assert.That(hit, Is.True);
            Assert.That(impact.z, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(velocity.y, Is.EqualTo(_arrow.Gravity * SimulationTime.TICK_DELTA).Within(0.0001f));
        }

        [Test]
        public void Advance_UsesTheLowestNetworkIdWhenTwoTargetsOverlap()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog));
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, _catalog));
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
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, _catalog));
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
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            systems.Add(new LaunchChargedShotsSystem(_contexts, new TestWorld(), _catalog, null));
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
                6u
            ));
            source.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Bow,
                    DefinitionId = _bow.Shot.Id,
                    PhaseIndex = (byte)CombatActionPhase.Release,
                    PhaseStartedAtTick = 6u,
                    PhaseEndsAtTick = 9u,
                    ReleasedAtTick = 6u,
                    ActionInstanceId = 1u,
                    RequestId = 1
                }
            );
            SetTick(9u);

            systems.Execute();

            GameEntity projectile = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            InputCommand input = source.input.Value;
            float maximumDistance = _arrowShot.MinSpeed * _arrow.LifetimeTicks * SimulationTime.TICK_DELTA;
            float3 aimPoint = ProjectileAim.PointOf(
                new TestWorld(),
                _catalog.Aim,
                float3.zero,
                input,
                maximumDistance
            );
            ProjectileLaunch launch = ProjectileLaunch.FromBody(
                new TestWorld(),
                _arrow,
                float3.zero,
                TARGET_HEIGHT,
                aimPoint,
                LookDirection.Of(input.Yaw, input.Pitch),
                _arrowShot.MinSpeed
            );
            float3 expectedPosition = launch.Position;
            float3 expectedVelocity = launch.Velocity;

            int straightTicks = ProjectileFall.StraightTicksOf(_arrow, math.length(launch.Velocity));

            for (int tick = 0; tick < 3; tick++)
                ProjectileMotion.MoveThroughVoxels(new TestWorld(), _arrow, tick >= straightTicks, ref expectedPosition, ref expectedVelocity, out _);

            Assert.That(projectile.position.Value, Is.EqualTo(expectedPosition));
            Assert.That(projectile.velocity.Value, Is.EqualTo(expectedVelocity));
            systems.TearDown();
        }

        /// <summary>
        /// Серверная стрела летит в точку, которую стрелок видел под перекрестием, а не туда,
        /// где цель стоит у сервера.
        /// </summary>
        /// <remarks>
        /// Это и был скачок стрелы у стрелка: его предсказанная стрела целилась в одно место,
        /// серверная — в коробку противника по серверной позиции, и сообщение сервера
        /// переставляло показанную стрелу на другую дугу. Противник здесь у сервера стоит
        /// на метр дальше, чем на экране стрелка.
        /// </remarks>
        [Test]
        public void ServerArrow_FliesAtThePointTheShooterSawUnderTheCrosshair()
        {
            Systems systems = BowReleaseSystems(null);
            float3 seenTarget = new float3(_shoulderCamera.x, _shoulderCamera.y, 4f);
            CreateReleasingShooter(float3.zero, ReleaseCommand(seenTarget));
            CreateTarget(TARGET_ID, new float3(_shoulderCamera.x, 0f, 5f));
            SetTick(RELEASE_TICK);

            systems.Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            float3 expected = math.normalize(seenTarget - arrow.position.Value) * _arrowShot.MinSpeed;

            AssertClose(arrow.velocity.Value, expected, VELOCITY_TOLERANCE);
            systems.TearDown();
        }

        /// <summary>Стрела владельца и серверная из одной команды выходят одинаково.</summary>
        /// <remarks>
        /// Владелец показывает стрелу сразу, а сервер потом присылает свою и выравнивает показанную.
        /// Совпадают они потому, что обе считает <see cref="ProjectileLaunch"/> из одной команды.
        /// </remarks>
        [Test]
        public void OwnerArrow_LeavesAlongTheServerArrow_FromTheSameCommand()
        {
            Systems systems = BowReleaseSystems(null);
            InputCommand command = ReleaseCommand(new float3(_shoulderCamera.x, _shoulderCamera.y, 4f));
            CreateReleasingShooter(float3.zero, command);
            CreateTarget(TARGET_ID, new float3(_shoulderCamera.x, 0f, 5f));
            SetTick(RELEASE_TICK);

            systems.Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            GameEntity shooter = _contexts.game.GetEntityWithNetworkId(SHOOTER_ID);
            float charge = ChargedShots.ChargeAtRelease(_bow.Shot, shooter.combatActionState.Value);
            ProjectileLaunch owner = ProjectileLaunch.OfChargedShot(
                new TestWorld(),
                _catalog.Aim,
                _arrowShot,
                charge,
                float3.zero,
                TARGET_HEIGHT,
                command
            );

            Assert.That(arrow.position.Value, Is.EqualTo(owner.Position));
            Assert.That(arrow.velocity.Value, Is.EqualTo(owner.Velocity));
            systems.TearDown();
        }

        /// <summary>
        /// Стрела вылетает оттуда, куда стрелка привёл шаг команды выпуска, а не из его позы в истории.
        /// </summary>
        /// <remarks>
        /// История на тике выпуска снята по более ранней команде клиента, и у идущего лучника
        /// точка вылета уезжала назад от той, из которой владелец уже показал стрелу.
        /// </remarks>
        [Test]
        public void ServerArrow_LeavesFromWhereTheReleaseCommandLeftTheShooter()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(RELEASE_TICK);
            history.Record(new CombatHistoryPose
            {
                NetworkId = SHOOTER_ID,
                Position = new float3(3f, 0f, 0f),
                Rotation = quaternion.identity,
                Hitbox = BodyHitbox.Standing(TARGET_RADIUS, TARGET_HEIGHT),
                IsAlive = true
            });
            Systems systems = BowReleaseSystems(history);
            CreateReleasingShooter(float3.zero, ReleaseCommand(float3.zero));
            SetTick(RELEASE_TICK);

            systems.Execute();

            GameEntity arrow = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            GameEntity shooter = _contexts.game.GetEntityWithNetworkId(SHOOTER_ID);
            float charge = ChargedShots.ChargeAtRelease(_bow.Shot, shooter.combatActionState.Value);
            ProjectileLaunch fromCommandFeet = ProjectileLaunch.OfChargedShot(
                new TestWorld(),
                _catalog.Aim,
                _arrowShot,
                charge,
                float3.zero,
                TARGET_HEIGHT,
                shooter.input.Value
            );

            Assert.That(arrow.position.Value, Is.EqualTo(fromCommandFeet.Position));
            Assert.That(arrow.position.Value.x, Is.LessThan(1f), "вылет не из позы истории в x = 3");
            systems.TearDown();
        }

        /// <summary>Точку сбоку от луча прицела сервер не берёт и целится сам, по блокам.</summary>
        [Test]
        public void ClaimedAimPoint_OffTheCrosshairRay_GivesWayToTheFirstBlock()
        {
            float3 point = ClaimedAimPoint.Resolve(new TestWorld(new int3(0, 1, 6)), ForwardRay(), 10f, new float3(1.5f, 1.5f, 3f));

            AssertClose(point, new float3(0.5f, 1.5f, 6f), POINT_TOLERANCE);
        }

        /// <summary>Точку на луче сервер берёт как есть, даже если за ней стена.</summary>
        [Test]
        public void ClaimedAimPoint_OnTheCrosshairRay_IsTaken()
        {
            float3 point = ClaimedAimPoint.Resolve(new TestWorld(new int3(0, 1, 6)), ForwardRay(), 10f, new float3(0.5f, 1.5f, 3f));

            AssertClose(point, new float3(0.5f, 1.5f, 3f), POINT_TOLERANCE);
        }

        /// <summary>Клиент щупает дальше любого выстрела, и точку дальше предела сервер подтягивает к пределу.</summary>
        [Test]
        public void ClaimedAimPoint_BeyondTheRange_StopsAtTheRange()
        {
            float3 point = ClaimedAimPoint.Resolve(new TestWorld(), ForwardRay(), 10f, new float3(0.5f, 1.5f, 50f));

            AssertClose(point, new float3(0.5f, 1.5f, 10f), POINT_TOLERANCE);
        }

        /// <summary>Без присланной точки и с точкой за камерой сервер целится по первому блоку.</summary>
        [TestCase(0f, 0f, 0f)]
        [TestCase(0.5f, 1.5f, -3f)]
        public void ClaimedAimPoint_MissingOrBehind_AimsAtTheFirstBlock(float x, float y, float z)
        {
            float3 point = ClaimedAimPoint.Resolve(new TestWorld(new int3(0, 1, 6)), ForwardRay(), 10f, new float3(x, y, z));

            AssertClose(point, new float3(0.5f, 1.5f, 6f), POINT_TOLERANCE);
        }

        /// <summary>Стрела, воткнувшаяся в блок во время догона, выпускает эффекты попадания, как в живом полёте.</summary>
        /// <remarks>
        /// Раньше догон гасил её молча, и снаряд лука с зоной в эффектах её бы не поставил.
        /// Лук здесь стреляет снарядом, который ставит зону: по ней видно, что эффекты вышли.
        /// </remarks>
        [Test]
        public void CatchUpArrow_StuckInABlock_EmitsImpactEffects()
        {
            ZoneDefinition zone = _catalog.Definitions.ZoneById(1);
            ProjectileDefinition zoneArrow = ArrowWithImpact(true, new SpawnZoneCombatEffectData(zone));
            CombatCatalog catalog = CatalogWithBowShooting(zoneArrow);
            Systems systems = BowReleaseSystems(catalog, new TestWorld(new int3(0, 1, 1)), null);
            CreateReleasingShooter(float3.zero, ReleaseCommand(float3.zero));
            SetTick(RELEASE_TICK + 3u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).count, Is.EqualTo(1));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
            Object.DestroyImmediate(catalog);
        }

        /// <summary>Снаряд, не замечающий персонажей, пролетает сквозь них и в догоне.</summary>
        /// <remarks>Раньше догон проверял попадание всегда, не спрашивая <c>HitsCharacters</c>.</remarks>
        [Test]
        public void CatchUpArrow_RespectsHitsCharacters()
        {
            ZoneDefinition zone = _catalog.Definitions.ZoneById(1);
            ProjectileDefinition ghostArrow = ArrowWithImpact(false, new SpawnZoneCombatEffectData(zone));
            CombatCatalog catalog = CatalogWithBowShooting(ghostArrow);
            Systems systems = BowReleaseSystems(catalog, new TestWorld(), null);
            float3 standingInTheWay = new float3(_shoulderCamera.x, 0f, 1.2f);
            CreateReleasingShooter(float3.zero, ReleaseCommand(new float3(_shoulderCamera.x, _shoulderCamera.y, 1.2f)));
            CreateTarget(TARGET_ID, standingInTheWay);
            SetTick(RELEASE_TICK + 3u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).count, Is.EqualTo(0));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1));
            systems.TearDown();
            Object.DestroyImmediate(catalog);
        }

        /// <summary>Неуязвимую цель стрела пролетает насквозь и в живом полёте — так же, как в догоне.</summary>
        /// <remarks>
        /// Раньше живой полёт останавливал стрелу о неуязвимого и отдавал урон фильтру, а догон
        /// пролетал насквозь. «Неуязвима ли» теперь отвечает один <c>CombatInvulnerability</c>.
        /// </remarks>
        [Test]
        public void LiveArrow_FliesThroughAnInvulnerableTarget()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog));
            systems.Initialize();

            GameEntity target = CreateTarget(TARGET_ID, new float3(0.5f, 0f, 1f));
            StatusApplier.Apply(target, _catalog.Definitions.Health.SpawnProtectionStatus, TARGET_ID, 1f, 1u);
            CreateProjectile(new float3(0.5f, 1f, 0.2f), new float3(0f, 0f, _arrow.Speed));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1));
            systems.TearDown();
        }

        /// <remarks>
        /// Камера стоит у правого плеча, дальше стороны лука, поэтому стрела обязана уходить чуть вправо:
        /// иначе она летит параллельно лучу прицела и всегда мимо перекрестия влево. Положение
        /// камеры приходит в самой команде — считать его по формуле нельзя, пока камера
        /// едет к плечу.
        /// </remarks>
        [Test]
        public void PlayerArrow_CorrectsShoulderCameraOffset()
        {
            InputCommand input = new InputCommand(
                1u,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                1,
                0u,
                new float3(0.75f, 1.48f, -2f)
            );
            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(new TestWorld(), _catalog.Aim, _arrowShot, 0f, float3.zero, TARGET_HEIGHT, input);

            Assert.That(launch.Velocity.x, Is.GreaterThan(0f));
            Assert.That(launch.Velocity.z, Is.GreaterThan(0f));
        }

        /// <summary>
        /// В пределах прямого участка стрела приходит ровно в точку прицела — как у луков BotW.
        /// </summary>
        /// <remarks>
        /// Отзыв 2026-10-08: при прямом вылете и тяжести с первого тика стрела на 2 м уже шла ниже перекрестия,
        /// а дальше, пролетая под целью, уходила влево — она сходилась с лучом камеры со стороны лука.
        /// Проверка гоняет настоящий интегратор полёта тик за тиком.
        /// </remarks>
        [TestCase(2f, 0f)]
        [TestCase(10f, 0f)]
        [TestCase(19f, 0f)]
        [TestCase(12f, 5f)]
        [TestCase(12f, -4f)]
        public void ArrowWithinItsStraightDistance_ArrivesExactlyAtTheAimPoint(float distance, float height)
        {
            float3 aimPoint = new float3(0f, TARGET_HEIGHT + height, distance);
            ProjectileLaunch launch = ProjectileLaunch.FromBody(new TestWorld(), _arrow, float3.zero, TARGET_HEIGHT, aimPoint, math.forward(), _arrow.Speed);

            float closest = ClosestApproachOf(_arrow, launch, aimPoint);

            Assert.That(_arrow.StraightDistance, Is.GreaterThanOrEqualTo(distance), "тест рассчитан на дальность в пределах прямого участка");
            Assert.That(closest, Is.LessThan(0.01f), "стрела обязана прийти в перекрестие, а не под него");
        }

        /// <summary>
        /// За прямым участком стрела падает, и прицел существа поднимает точку так, что дуга проходит через цель.
        /// </summary>
        /// <remarks>Навес — ум стрелка, а не физика снаряда: вылет у существа тот же прямой, что у игрока.</remarks>
        [TestCase(6f, 0f)]
        [TestCase(30f, 0f)]
        [TestCase(45f, 3f)]
        [TestCase(35f, -6f)]
        public void CreatureArcAim_LiftsThePointSoTheArcPassesThroughTheTarget(float distance, float height)
        {
            float3 target = new float3(0f, TARGET_HEIGHT + height, distance);
            float3 aimPoint = ProjectileArcAim.PointFor(new TestWorld(), _arrow, float3.zero, TARGET_HEIGHT, target);
            float3 chest = ProjectileLaunchPoint.AtChestOf(float3.zero, TARGET_HEIGHT);
            ProjectileLaunch launch = ProjectileLaunch.FromBody(new TestWorld(), _arrow, float3.zero, TARGET_HEIGHT, aimPoint, aimPoint - chest, _arrow.Speed);

            float closest = ClosestApproachOf(_arrow, launch, target);

            Assert.That(closest, Is.LessThan(0.15f), "дуга обязана пройти через цель");
        }

        [Test]
        public void StraightTicks_CoverTheStraightDistanceAtLaunchSpeed()
        {
            ProjectileDefinition straight = ProjectileDefinition.Create(97, 30f, -9.8f, 0.05f).WithStraightDistance(20f);

            try
            {
                Assert.That(ProjectileFall.StraightTicksOf(straight, 30f), Is.EqualTo(20));
                Assert.That(ProjectileFall.StraightTicksOf(straight, 16f), Is.EqualTo(37));
                Assert.That(ProjectileFall.StraightTicksOf(straight, 0f), Is.EqualTo(0));
                Assert.That(ProjectileFall.VerticalShiftAfter(straight, 30f, 0.5f), Is.EqualTo(0f));
                Assert.That(ProjectileFall.VerticalShiftAfter(straight, 30f, 1f), Is.LessThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(straight);
            }
        }

        /// <summary>Отражённая парированием стрела падает с первого тика: медленная прямая выглядела плывущей.</summary>
        [Test]
        public void ReflectedArrow_FallsFromItsFirstTick()
        {
            const uint SPAWN_TICK = 10u;
            ProjectileDefinition straight = ProjectileDefinition.Create(97, 30f, -9.8f, 0.05f).WithStraightDistance(20f);
            GameEntity arrow = new Contexts().game.CreateEntity();
            arrow.AddProjectile(straight.Id, 1u, 1u, SPAWN_TICK, SPAWN_TICK + 90u, 1f, 30f);

            try
            {
                uint flownStart = ProjectileFall.StartTickOf(straight, arrow);
                arrow.isProjectileReflected = true;
                uint reflectedStart = ProjectileFall.StartTickOf(straight, arrow);

                Assert.That(flownStart, Is.EqualTo(SPAWN_TICK + 20u));
                Assert.That(reflectedStart, Is.EqualTo(SPAWN_TICK));
            }
            finally
            {
                Object.DestroyImmediate(straight);
            }
        }

        /// <summary>Ближе всего к точке, куда подходит полёт снаряда за срок жизни, с прямым участком как у сервера.</summary>
        private static float ClosestApproachOf(ProjectileDefinition projectile, ProjectileLaunch launch, float3 point)
        {
            float3 position = launch.Position;
            float3 velocity = launch.Velocity;
            int straightTicks = ProjectileFall.StraightTicksOf(projectile, math.length(velocity));
            float closest = float.MaxValue;
            TestWorld world = new TestWorld();

            for (int tick = 0; tick < projectile.LifetimeTicks; tick++)
            {
                float3 previous = position;
                ProjectileMotion.MoveThroughVoxels(world, projectile, tick >= straightTicks, ref position, ref velocity, out _);
                closest = math.min(closest, DistanceToSegment(point, previous, position));
            }

            return closest;
        }

        /// <summary>
        /// Снаряд, ткнувшийся в блок, выпускает эффекты без цели — и на этом стоит ловушка.
        /// </summary>
        /// <remarks>
        /// Раньше попадание в стену просто уничтожало снаряд, и <c>SpawnZone</c> в его эффектах
        /// не срабатывал никогда. Зона обязана встать ровно в точке касания: смысл броска
        /// в том, что игрок видит, куда она легла.
        /// </remarks>
        [Test]
        public void Advance_ProjectileThatHitsABlock_FiresItsTargetlessEffects()
        {
            ProjectileDefinition trapDart = _catalog.Definitions.ProjectileById(3);
            ZoneDefinition trapZone = _catalog.Definitions.ZoneById(1);

            Assert.That(trapDart, Is.Not.Null, "в каталоге нет снаряда ловушки");
            Assert.That(trapZone, Is.Not.Null, "в каталоге нет зоны ловушки");

            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog));
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, _catalog));
            systems.Initialize();

            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(new float3(0.5f, 1.5f, 0.5f));
            projectile.AddVelocity(new float3(0f, 0f, trapDart.Speed));
            projectile.AddProjectile(trapDart.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER, NO_LAUNCH_SPEED);
            SetTick(1u);

            systems.Execute();

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].zoneSpawnRequest.DefinitionId, Is.EqualTo(trapZone.Id));
            Assert.That(requests[0].zoneSpawnRequest.Position.z, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(0));
            systems.TearDown();
        }

        /// <remarks>
        /// Урон и статусы цели требуют, а её у попадания в стену нет: стрела, воткнувшаяся
        /// в землю, не имеет права никого ранить.
        /// </remarks>
        [Test]
        public void Advance_ArrowThatHitsABlock_DoesNotDamageAnyone()
        {
            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog));
            systems.Initialize();

            CreateProjectile(new float3(0.5f, 1.5f, 0.5f), new float3(0f, 0f, _arrow.Speed));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
            systems.TearDown();
        }

        /// <summary>
        /// Ловушка пролетает сквозь персонажа и ставит зону на землю, а не на грудь.
        /// </summary>
        /// <remarks>
        /// Объём зоны растёт от точки постановки вверх: прилипнув к цели, ловушка накрывала бы
        /// воздух над её головой, а не пол. Поэтому снаряд ловушки персонажей не замечает
        /// вовсе — ни своих, ни чужих.
        /// </remarks>
        [Test]
        public void Advance_TrapDart_FliesThroughCharacters()
        {
            ProjectileDefinition trapDart = _catalog.Definitions.ProjectileById(3);

            Assert.That(trapDart, Is.Not.Null);
            Assert.That(trapDart.HitsCharacters, Is.False, "снаряд ловушки не должен замечать персонажей");

            Systems systems = new Systems();
            systems.Add(new AdvanceProjectilesSystem(_contexts, new TestWorld(), _catalog));
            systems.Initialize();

            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(new float3(0f, 1f, 0f));
            projectile.AddVelocity(new float3(0f, 0f, trapDart.Speed));
            projectile.AddProjectile(trapDart.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER, NO_LAUNCH_SPEED);
            CreateTarget(2u, new float3(0f, 0f, 0.4f));
            SetTick(1u);

            systems.Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest).count, Is.EqualTo(0), "зона не ставится на персонаже");
            Assert.That(_contexts.game.GetGroup(GameMatcher.Projectile).count, Is.EqualTo(1), "снаряд летит дальше");
            systems.TearDown();
        }

        /// <summary>Дым прячет надолго, а прикрывает коротко — и облако показывает второе.</summary>
        /// <remarks>
        /// Облако и есть индикатор окна: разъедутся эти два числа — и картинка начнёт врать
        /// про защиту, а именно из-за этого дым и нельзя было проверить глазами.
        /// </remarks>
        [Test]
        public void SmokeScreen_CloudLastsExactlyAsLongAsItsInvulnerability()
        {
            AbilityDefinition smokeScreen = _catalog.Definitions.AbilityById(7);

            Assert.That(smokeScreen, Is.Not.Null, "в каталоге нет дымовой завесы");

            int invulnerableTicks = 0;
            int invisibleTicks = 0;
            ZoneDefinition cloud = null;

            for (int index = 0; index < smokeScreen.Instructions[0].Effects.Count; index++)
            {
                if (smokeScreen.Instructions[0].Effects[index] is ApplyStatusCombatEffectData applyStatus)
                {
                    StatusDefinition status = applyStatus.Status;

                    if (status.Carries<InvulnerabilityLastingEffectData>())
                        invulnerableTicks = status.DurationTicks;

                    if (status.Carries<InvisibilityLastingEffectData>())
                        invisibleTicks = status.DurationTicks;
                }

                if (smokeScreen.Instructions[0].Effects[index] is SpawnZoneCombatEffectData zone)
                    cloud = zone.Zone;
            }

            Assert.That(invulnerableTicks, Is.GreaterThan(0));
            Assert.That(cloud, Is.Not.Null, "дымовая завеса не ставит облако");
            Assert.That(cloud.EnterEffects.Count, Is.EqualTo(0), "облако ничего не делает, оно показывает");
            Assert.That(cloud.StayEffects.Count, Is.EqualTo(0), "облако ничего не делает, оно показывает");
            Assert.That(cloud.LifetimeTicks, Is.EqualTo(invulnerableTicks));
            Assert.That(invisibleTicks, Is.GreaterThan(invulnerableTicks), "прятать дым обязан дольше, чем прикрывать");
        }

        /// <summary>
        /// Расстояние от точки до отрезка полёта за один тик.
        /// </summary>
        /// <remarks>
        /// Считать по точкам на границах тиков нельзя: стрела летит по метру за тик,
        /// и ближайшая к цели точка дуги почти всегда лежит внутри тика. Это дало бы
        /// полметра «промаха» там, где траектория проходит ровно через цель.
        /// </remarks>
        private static float DistanceToSegment(float3 point, float3 from, float3 to)
        {
            float3 segment = to - from;
            float lengthSquared = math.lengthsq(segment);

            if (lengthSquared <= math.EPSILON)
                return math.distance(point, from);

            float share = math.saturate(math.dot(point - from, segment) / lengthSquared);

            return math.distance(point, from + segment * share);
        }

        private GameEntity CreateProjectile(float3 position, float3 velocity)
        {
            GameEntity projectile = _contexts.game.CreateEntity();
            projectile.AddPosition(position);
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(_arrow.Id, 1u, 1u, 0u, 90u, PROJECTILE_DAMAGE_MULTIPLIER, NO_LAUNCH_SPEED);

            return projectile;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(networkId);
            target.AddPosition(position);
            target.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            target.AddHealth(100f, 100f);
            target.AddCombatStatuses(default(CombatStatusBuffer));

            return target;
        }

        private Systems BowReleaseSystems(ICombatHistory history)
        {
            return BowReleaseSystems(_catalog, new TestWorld(), history);
        }

        private Systems BowReleaseSystems(CombatCatalog catalog, IWorld world, ICombatHistory history)
        {
            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            systems.Add(new LaunchChargedShotsSystem(_contexts, world, catalog, history));
            systems.Add(new ExpireRestingProjectilesSystem(_contexts, catalog));
            systems.Initialize();

            return systems;
        }

        /// <summary>Стрела с числами настоящей, но со своими эффектами попадания.</summary>
        private ProjectileDefinition ArrowWithImpact(bool hitsCharacters, CombatEffectData impactEffect)
        {
            return ProjectileDefinition.Create(_arrow.Id, _arrow.Speed, _arrow.Gravity, _arrow.Radius, impactEffect)
                .WithLifetimeTicks(_arrow.LifetimeTicks)
                .WithMaxSubstep(_arrow.MaxSubstep)
                .WithHitsCharacters(hitsCharacters);
        }

        /// <summary>Каталог, где лук стреляет заданным снарядом: догон проверяется на любом снаряде.</summary>
        /// <remarks>Выстрел — копия настоящего: те же фазы, правила ввода и числа заряда, другой снаряд.</remarks>
        private CombatCatalog CatalogWithBowShooting(ProjectileDefinition projectile)
        {
            CombatActionDefinition realShot = _bow.Shot;
            ActionInstructionData arrowInstruction = realShot.Instructions[0];
            CombatActionDefinition shot = CombatActionDefinition.Create(
                realShot.Id,
                new ActionInstructionData(
                    arrowInstruction.Trigger,
                    arrowInstruction.Targeting,
                    new ChargedShotCombatEffectData(
                        projectile,
                        _arrowShot.MinSpeed,
                        _arrowShot.MaxSpeed,
                        _arrowShot.MinDamageMultiplier,
                        _arrowShot.MaxDamageMultiplier
                    )
                )
            )
                .WithWindupTicks(realShot.WindupTicks)
                .WithActiveTicks(realShot.ActiveTicks)
                .WithRecoveryTicks(realShot.RecoveryTicks)
                .WithHoldRules(ActionInputRules.ChargeOf(realShot))
                .WithReleaseRules(new List<ActionReleaseRuleData>(realShot.ReleaseRules).ToArray());
            BowWeaponDefinition bow = BowWeaponDefinition.Create(_bow.Id, shot);
            CombatCatalogData definitions = new CombatCatalogData(
                new AbilityDefinition[0],
                new StatusDefinition[0],
                new StatDefinition[0],
                new DamageTypeDefinition[0],
                new WeaponDefinition[] { bow },
                new[] { projectile },
                _catalog.Definitions.Zones,
                _catalog.Definitions.Dodge
            )
                .WithActions(shot);
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            catalog.ApplyDefinitionsForAuthoring(definitions);

            return catalog;
        }

        private static ChargedShotCombatEffectData ArrowShotOf(CombatActionDefinition shot)
        {
            foreach (ActionInstructionData instruction in shot.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData arrowShot)
                        return arrowShot;
                }
            }

            return null;
        }

        /// <summary>Стрелок, чья команда в этом тике отпустила тетиву после минимального натяжения.</summary>
        private GameEntity CreateReleasingShooter(float3 feet, InputCommand command)
        {
            GameEntity shooter = _contexts.game.CreateEntity();
            shooter.AddNetworkId(SHOOTER_ID);
            shooter.AddPosition(feet);
            shooter.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            shooter.AddInput(command);
            shooter.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Bow,
                    DefinitionId = _bow.Shot.Id,
                    PhaseIndex = (byte)CombatActionPhase.Release,
                    PhaseStartedAtTick = RELEASE_TICK,
                    PhaseEndsAtTick = RELEASE_TICK + 1u,
                    ReleasedAtTick = RELEASE_TICK,
                    ActionInstanceId = 1u,
                    RequestId = 1
                }
            );

            return shooter;
        }

        private static InputCommand ReleaseCommand(float3 aimPoint)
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
                _shoulderCamera,
                aimPoint
            );
        }

        private static CombatAimRay ForwardRay()
        {
            return new CombatAimRay(new float3(0.5f, 1.5f, 0f), new float3(0f, 0f, 1f));
        }

        private static void AssertClose(float3 actual, float3 expected, float tolerance)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(tolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(tolerance));
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(tolerance));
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
