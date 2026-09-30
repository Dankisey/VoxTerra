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

        /// <summary>Выстрел из заряда: скорость из заряда, точка — под перекрестием на дальности, которую он долетает.</summary>
        /// <param name="charge">Сила заряда, с которым отпустили, от 0 до 1.</param>
        /// <param name="shooterFeet">Ступни стрелка сразу после шага команды выпуска.</param>
        /// <param name="releaseInput">Команда, которая отпустила кнопку.</param>
        public static ProjectileLaunch OfChargedShot(
            IWorld world,
            CombatAimParams aim,
            ChargedShotCombatEffectData shot,
            float charge,
            float3 shooterFeet,
            float shooterHeight,
            InputCommand releaseInput
        )
        {
            ProjectileDefinition projectile = shot.Projectile;
            float speed = ChargedShots.SpeedOf(shot, charge);
            float3 position = ProjectileLaunchPoint.AtChestOf(shooterFeet, shooterHeight);
            float lifetimeDistance = speed * projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            float sightDistance = ProjectileAim.SightDistance(speed, projectile.Gravity, lifetimeDistance);
            float3 aimPoint = ProjectileAim.PointOf(world, aim, shooterFeet, releaseInput, sightDistance);
            float3 aimDirection = LookDirection.Of(releaseInput.Yaw, releaseInput.Pitch);

            return From(position, aimPoint, aimDirection, speed, projectile.Gravity);
        }

        /// <summary>Снаряд инструкции боевого действия так, как его выпустит сервер по этой команде.</summary>
        /// <returns><c>false</c>, если точку прицела знает только сервер (<see cref="AbilityAimPointFinder.TryAimOf"/>).</returns>
        /// <param name="targeting">Выбор целей той инструкции, эффектом которой вылетает снаряд.</param>
        /// <param name="casterFeet">Ступни исполнителя сразу после шага команды, в которой сработала инструкция.</param>
        /// <param name="lockedYaw">Курс, запомненный действием на старте.</param>
        public static bool TryOfAction(
            IWorld world,
            CombatAimParams aim,
            CombatTargetingData targeting,
            ProjectileDefinition projectile,
            float3 casterFeet,
            float casterHeight,
            float lockedYaw,
            InputCommand command,
            out ProjectileLaunch launch
        )
        {
            launch = default(ProjectileLaunch);

            bool hasAim = AbilityAimPointFinder.TryAimOf(world, aim, targeting, casterFeet, lockedYaw, command, out AbilityAim abilityAim);

            if (hasAim == false)
                return false;

            float3 position = ProjectileLaunchPoint.AtChestOf(casterFeet, casterHeight);
            launch = From(position, abilityAim.Point, abilityAim.Direction, projectile.Speed, projectile.Gravity);

            return true;
        }
    }
}
