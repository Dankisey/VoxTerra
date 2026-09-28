using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Откуда и с какой скоростью уходит снаряд.</summary>
    /// <remarks>
    /// Одна формула на снаряд, который владелец видит сразу, и на серверный — у стрелы, ножа
    /// и дротика. Две формулы уже разводили траектории, и показанная стрела перескакивала
    /// на другую дугу. Отличаются виды снарядов только тем, откуда берутся скорость и точка
    /// прицела; сам вылет общий (<see cref="From"/>).
    /// </remarks>
    public readonly struct ProjectileLaunch
    {
        /// <summary>Ближе этого точка прицела считается несчитанной.</summary>
        private const float MIN_AIM_DISTANCE_SQUARED = 0.01f;

        /// <summary>Насколько точка обязана лежать впереди, чтобы считаться прицелом.</summary>
        private const float MIN_AIM_FORWARD_DOT = 0.1f;

        public readonly float3 Position;
        public readonly float3 Velocity;

        private ProjectileLaunch(float3 position, float3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        /// <summary>Снаряд из <paramref name="position"/> в точку прицела, а если она не годится — по направлению.</summary>
        /// <remarks>
        /// <b>Точка годится не всякая.</b> Targeting, который её не считал, кладёт в неё ступни
        /// самого исполнителя, то есть метр под рукой, — и снаряд, честно нацеленный туда,
        /// уходит в землю. Поэтому точка принимается, только если она лежит впереди
        /// по направлению; иначе остаётся само направление.
        /// </remarks>
        public static ProjectileLaunch From(float3 position, float3 aimPoint, float3 aimDirection, float speed, float gravity)
        {
            float3 direction = math.normalize(aimDirection);
            float3 offset = aimPoint - position;
            float length = math.length(offset);
            bool isAimPointTooClose = length * length <= MIN_AIM_DISTANCE_SQUARED;

            if (isAimPointTooClose)
                return new ProjectileLaunch(position, direction * speed);

            bool isAimPointBehind = math.dot(offset / length, direction) < MIN_AIM_FORWARD_DOT;

            if (isAimPointBehind)
                return new ProjectileLaunch(position, direction * speed);

            float3 velocity = ProjectileAim.VelocityToward(position, aimPoint, speed, gravity);

            return new ProjectileLaunch(position, velocity);
        }

        /// <param name="shooterFeet">Ступни стрелка сразу после шага команды выпуска.</param>
        /// <param name="drawStartedAtTick">Тик, с которого тянули тетиву.</param>
        /// <param name="releaseInput">Команда, которая отпустила тетиву.</param>
        public static ProjectileLaunch OfArrow(
            IWorld world,
            CombatAimParams aim,
            BowWeaponDefinition bow,
            ProjectileDefinition arrow,
            float3 shooterFeet,
            float shooterHeight,
            uint drawStartedAtTick,
            InputCommand releaseInput
        )
        {
            float speed = BowMath.Speed(bow, drawStartedAtTick, releaseInput.ClaimedTick);
            float3 position = ProjectileLaunchPoint.AtChestOf(shooterFeet, shooterHeight);
            float lifetimeDistance = speed * arrow.LifetimeTicks * SimulationTime.TICK_DELTA;
            float sightDistance = ProjectileAim.SightDistance(speed, arrow.Gravity, lifetimeDistance);
            float3 aimPoint = ProjectileAim.PointOf(world, aim, shooterFeet, releaseInput, sightDistance);
            float3 aimDirection = BowMath.AimDirection(releaseInput.Yaw, releaseInput.Pitch);

            return From(position, aimPoint, aimDirection, speed, arrow.Gravity);
        }

        /// <summary>Снаряд способности так, как его выпустит сервер по запросу этой команды.</summary>
        /// <returns><c>false</c>, если точку прицела знает только сервер (<see cref="AbilityAimPointFinder.TryAimOf"/>).</returns>
        /// <param name="casterFeet">Ступни исполнителя сразу после шага команды, начавшей активную фазу.</param>
        /// <param name="lockedYaw">Курс, запомненный действием на старте.</param>
        public static bool TryOfAbility(
            IWorld world,
            CombatAimParams aim,
            AbilityDefinition ability,
            ProjectileDefinition projectile,
            float3 casterFeet,
            float casterHeight,
            float lockedYaw,
            InputCommand command,
            out ProjectileLaunch launch
        )
        {
            launch = default(ProjectileLaunch);

            bool hasAim = AbilityAimPointFinder.TryAimOf(world, aim, ability.Targeting, casterFeet, lockedYaw, command, out AbilityAim abilityAim);

            if (hasAim == false)
                return false;

            float3 position = ProjectileLaunchPoint.AtChestOf(casterFeet, casterHeight);
            launch = From(position, abilityAim.Point, abilityAim.Direction, projectile.Speed, projectile.Gravity);

            return true;
        }
    }
}
