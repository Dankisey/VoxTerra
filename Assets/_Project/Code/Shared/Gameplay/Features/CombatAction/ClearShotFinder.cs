using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Выстрел существа: куда целиться, мешает ли свой и куда от него шагнуть.</summary>
    public readonly struct MobShot
    {
        public readonly float3 AimPoint;

        /// <summary>Ко всем точкам на теле цели линию огня закрывает не-враг, а не только блоки.</summary>
        public readonly bool IsBlockedByFriend;

        /// <summary>Единичное направление по земле прочь от мешающего; ноль, если мешают только блоки.</summary>
        public readonly float3 StepAside;

        public MobShot(float3 aimPoint, bool isBlockedByFriend, float3 stepAside)
        {
            AimPoint = aimPoint;
            IsBlockedByFriend = isBlockedByFriend;
            StepAside = stepAside;
        }
    }

    /// <summary>Ищет точку на теле цели, до которой линию огня не закрывает свой или блок.</summary>
    /// <remarks>
    /// Через своих не стреляют (пользователь 2026-10-08). Первая — случайная точка выстрела: голова или торс
    /// со сдвигом, ключ — стрелок и начало действия; за ней середины и края обеих коробок. Линия — прямой
    /// отрезок от стороны лука до точки прицела после упреждения и подъёма на дугу: в полосе стрельбы стрела
    /// летит прямо. Мешают блок и тело не-врага; врага задеть можно, неуязвимого стрела пролетает. Закрыто
    /// всё — остаётся случайная точка: если стрела всё же попадёт в своего, она ранит его и провоцирует.
    /// Тело своего расширяется на путь, который он пройдёт за время полёта (не больше 1 м): в свалку у цели,
    /// где свои мечутся, не стреляют — иначе за доли секунды полёта волк шагал на линию.
    /// Упреждение и подъём считаются один раз, для случайной точки; запасные сдвигаются на тот же вектор:
    /// точки одного тела отличаются временем полёта на миллисекунды, а полный расчёт на каждую утраивал тик.
    /// </remarks>
    public sealed class ClearShotFinder
    {
        private const float FRACTION_SPAN = 2f;
        private const float FRACTION_CENTER = 1f;
        private const int ZONE_ROLL = 0;
        private const int HORIZONTAL_ROLL = 1;
        private const int VERTICAL_ROLL = 2;
        private const float SPARE_OFFSET_SHARE = 0.7f;
        private const byte BODY_ZONE = 0;
        private const float FULL_DAMAGE = 1f;
        private const int ZONES_PER_BODY = 2;
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float MIN_SIDE_OFFSET = 0.0001f;

        /// <summary>Сколько метров своего пути за время полёта стрелы добавляется к его телу, не больше.</summary>
        private const float MAX_MOVE_MARGIN = 1f;

        /// <summary>Запасные точки в долях полуразмера коробки: середина, левый и правый край, верх и низ.</summary>
        private static readonly float2[] SpareOffsets =
        {
            float2.zero,
            new float2(-SPARE_OFFSET_SHARE, 0f),
            new float2(SPARE_OFFSET_SHARE, 0f),
            new float2(0f, SPARE_OFFSET_SHARE),
            new float2(0f, -SPARE_OFFSET_SHARE)
        };

        private readonly List<GameEntity> _characterBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(ZONES_PER_BODY);
        private readonly byte[] _zoneOrder = new byte[ZONES_PER_BODY];
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalogData _definitions;
        private readonly WorldSeed _seed;
        private readonly IGroup<GameEntity> _characters;

        private struct ShotLine
        {
            public bool IsClear;
            public GameEntity Blocker;
            public float3 Launch;
        }

        public ClearShotFinder(Contexts contexts, IWorld world, CombatCatalog catalog, WorldSeed seed)
        {
            _game = contexts.game;
            _world = world;
            _definitions = catalog.Definitions;
            _seed = seed;
            _characters = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position)
                .AnyOf(GameMatcher.BodyHitbox, GameMatcher.CapsuleShape)
                .NoneOf(GameMatcher.Dead)
            );
        }

        /// <summary>Прицел существа по живой цели, если у его действия он есть.</summary>
        /// <remarks>Чистый поиск по определению действия: его делят прицел и проверка линии огня.</remarks>
        public static TrackedProjectileCombatTargetingData TargetingOf(CombatActionDefinition definition)
        {
            if (definition == null)
                return null;

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                if (instruction?.Targeting is TrackedProjectileCombatTargetingData tracked)
                    return tracked;
            }

            return null;
        }

        /// <summary>Прицел в случайную точку выстрела без проверки линии: им натягивающий держит позу.</summary>
        public float3 RandomAimOf(GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting, uint shotTick)
        {
            float3 randomPoint = RandomBodyPointOf(shooter, target, targeting, shotTick, out _);

            return AimPointFor(shooter, target, targeting, randomPoint);
        }

        public MobShot Find(GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting, uint shotTick)
        {
            List<GameEntity> characters = _characters.GetEntities(_characterBuffer);
            float3 randomPoint = RandomBodyPointOf(shooter, target, targeting, shotTick, out byte randomZone);
            float3 randomAim = AimPointFor(shooter, target, targeting, randomPoint);
            float3 leadAndLift = randomAim - randomPoint;
            ShotLine randomLine = Check(shooter, target, targeting, randomAim, characters);

            if (randomLine.IsClear)
                return new MobShot(randomAim, false, float3.zero);

            ShotLine blockedLine = randomLine;
            float3 blockedAim = randomAim;
            _zoneOrder[0] = randomZone;
            _zoneOrder[1] = randomZone == BodyHitbox.HEAD_ZONE ? BodyHitbox.TORSO_ZONE : BodyHitbox.HEAD_ZONE;
            BodyHitbox hitbox = BodyHitboxFinder.Of(target);
            quaternion rotation = BodyHitboxFinder.RotationOf(target);

            foreach (byte zone in _zoneOrder)
            {
                foreach (float2 offset in SpareOffsets)
                {
                    float3 point = hitbox.PointIn(zone, target.position.Value, rotation, offset);
                    float3 aim = point + leadAndLift;
                    ShotLine line = Check(shooter, target, targeting, aim, characters);

                    if (line.IsClear)
                        return new MobShot(aim, false, float3.zero);

                    bool isFirstFriendInTheWay = blockedLine.Blocker == null && line.Blocker != null;

                    if (isFirstFriendInTheWay)
                    {
                        blockedLine = line;
                        blockedAim = aim;
                    }
                }
            }

            if (blockedLine.Blocker == null)
                return new MobShot(randomAim, false, float3.zero);

            float3 stepAside = StepAsideFrom(shooter, blockedLine, blockedAim);

            return new MobShot(randomAim, true, stepAside);
        }

        /// <remarks>
        /// Голова или торс и сдвиг в долях коробки выбираются один раз на выстрел: ключ — стрелок и начало действия,
        /// поэтому прицел не дрожит при натяжении, а точка едет вместе с телом цели.
        /// </remarks>
        private float3 RandomBodyPointOf(
            GameEntity shooter,
            GameEntity target,
            TrackedProjectileCombatTargetingData targeting,
            uint shotTick,
            out byte zone
        )
        {
            RandomKey key = RandomKey.Of(RandomStream.RangedAim, _seed.Value)
                .WithSubject(shooter.networkId.Value).WithTick(shotTick);
            bool isHeadShot = DeterministicRandom.Fraction(key.WithRoll(ZONE_ROLL)) < targeting.HeadAimChance;
            zone = isHeadShot ? BodyHitbox.HEAD_ZONE : BodyHitbox.TORSO_ZONE;
            float across = SignedFraction(key.WithRoll(HORIZONTAL_ROLL)) * targeting.AimOffsetShare;
            float up = SignedFraction(key.WithRoll(VERTICAL_ROLL)) * targeting.AimOffsetShare;
            BodyHitbox hitbox = BodyHitboxFinder.Of(target);
            quaternion rotation = target.hasRotation ? target.rotation.Value : quaternion.identity;

            return hitbox.PointIn(zone, target.position.Value, rotation, new float2(across, up));
        }

        private static float SignedFraction(RandomKey key)
        {
            return DeterministicRandom.Fraction(key) * FRACTION_SPAN - FRACTION_CENTER;
        }

        private float3 AimPointFor(GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting, float3 bodyPoint)
        {
            float3 lead = ProjectileLeadAim.PointFrom(_world, shooter, target, targeting, bodyPoint);

            return ProjectileArcAim.PointFor(_world, targeting.Projectile, shooter.position.Value, HeightOf(shooter), lead);
        }

        private ShotLine Check(
            GameEntity shooter,
            GameEntity target,
            TrackedProjectileCombatTargetingData targeting,
            float3 aimPoint,
            List<GameEntity> characters
        )
        {
            float3 feet = shooter.position.Value;
            float height = HeightOf(shooter);
            float3 chest = ProjectileLaunchPoint.AtChestOf(feet, height);
            float3 launch = ProjectileLaunchPoint.Of(_world, targeting.Projectile, feet, height, aimPoint - chest);
            float3 path = aimPoint - launch;
            float length = math.length(path);
            bool isBehindABlock = VoxelRaycast.TryFirstSolid(_world, launch, path, length, out _);
            float flightSeconds = targeting.Projectile.Speed > 0f ? length / targeting.Projectile.Speed : 0f;
            GameEntity blocker = FindFriendInTheWay(shooter, target, launch, aimPoint, targeting.Projectile.Radius, flightSeconds, characters);

            return new ShotLine
            {
                IsClear = isBehindABlock == false && blocker == null,
                Blocker = blocker,
                Launch = launch
            };
        }

        /// <remarks>Ближайший к стрелку на отрезке; равное касание разводит меньший <c>NetworkId</c>, не порядок группы.</remarks>
        private GameEntity FindFriendInTheWay(
            GameEntity shooter,
            GameEntity target,
            float3 start,
            float3 end,
            float radius,
            float flightSeconds,
            List<GameEntity> characters
        )
        {
            uint tick = (uint)_game.simulationTick.Value;
            GameEntity nearest = null;
            float nearestFraction = float.MaxValue;

            foreach (GameEntity character in characters)
            {
                bool isOwnLine = character == shooter || character == target;

                if (isOwnLine || TeamRelation.AreEnemies(shooter, character))
                    continue;

                if (CombatInvulnerability.IsInvulnerable(character, _definitions, tick))
                    continue;

                float speed = character.hasVelocity ? math.length(character.velocity.Value) : 0f;
                float moveMargin = math.min(speed * flightSeconds, MAX_MOVE_MARGIN);

                if (TrySweep(start, end, radius + moveMargin, character, out float fraction) == false)
                    continue;

                bool isNearer = fraction < nearestFraction
                    || (fraction == nearestFraction && character.networkId.Value < nearest.networkId.Value);

                if (isNearer == false)
                    continue;

                nearest = character;
                nearestFraction = fraction;
            }

            return nearest;
        }

        private bool TrySweep(float3 start, float3 end, float radius, GameEntity character, out float fraction)
        {
            fraction = 0f;
            BodyHitbox hitbox = BodyHitboxFinder.Of(character);
            float3 feet = character.position.Value;
            quaternion rotation = BodyHitboxFinder.RotationOf(character);
            hitbox.BoundsOf(feet, rotation, out float3 minimum, out float3 maximum);

            // Дешёвый отсев: точная проверка зон дорогая, а почти все тела далеко от линии.
            if (SegmentTouchesBox(start, end, minimum - radius, maximum + radius) == false)
                return false;

            _zones.Clear();
            hitbox.AddZonesTo(_zones, feet, rotation, BODY_ZONE, FULL_DAMAGE);
            HitboxPose pose = new HitboxPose(character.networkId.Value, _zones);

            if (CombatHitQuery.TrySweepSphere(start, end, radius, pose, out CombatSweepHit hit) == false)
                return false;

            fraction = hit.Fraction;

            return true;
        }

        /// <summary>Касается ли отрезок коробки по осям мира: метод плит.</summary>
        private static bool SegmentTouchesBox(float3 start, float3 end, float3 minimum, float3 maximum)
        {
            float3 path = end - start;
            float enter = 0f;
            float exit = 1f;

            for (int axis = 0; axis < 3; axis++)
            {
                bool isParallel = math.abs(path[axis]) <= math.EPSILON;

                if (isParallel)
                {
                    bool isOutside = start[axis] < minimum[axis] || start[axis] > maximum[axis];

                    if (isOutside)
                        return false;

                    continue;
                }

                float near = (minimum[axis] - start[axis]) / path[axis];
                float far = (maximum[axis] - start[axis]) / path[axis];
                enter = math.max(enter, math.min(near, far));
                exit = math.min(exit, math.max(near, far));

                if (enter > exit)
                    return false;
            }

            return true;
        }

        /// <remarks>
        /// Прочь от мешающего — в сторону, противоположную его сдвигу от линии. Мешающий ровно на линии
        /// не подсказывает сторону; её даёт чётность номера стрелка, чтобы соседи не шагали одинаково.
        /// </remarks>
        private static float3 StepAsideFrom(GameEntity shooter, ShotLine line, float3 aimPoint)
        {
            float3 flatPath = aimPoint - line.Launch;
            flatPath.y = 0f;
            float3 forward = math.normalizesafe(flatPath, new float3(0f, 0f, 1f));
            float3 right = new float3(forward.z, 0f, -forward.x);
            float3 towardsBlocker = line.Blocker.position.Value - line.Launch;
            float side = math.dot(towardsBlocker, right);
            bool isOnTheLine = math.abs(side) <= MIN_SIDE_OFFSET;

            if (isOnTheLine)
                return shooter.networkId.Value % 2u == 0u ? right : -right;

            return side > 0f ? -right : right;
        }

        private static float HeightOf(GameEntity entity)
        {
            return entity.hasCapsuleShape ? entity.capsuleShape.Height : 0f;
        }
    }
}
