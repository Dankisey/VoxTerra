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
    /// <b>Правило одно на всех стрелков</b> (пользователь, 2026-10-07): снаряд выходит со стороны оружия
    /// (<see cref="ProjectileLaunchPoint.Of"/>) и летит прямо в точку прицела, дальше его ведёт обычная
    /// тяжесть. Поправки на дальность у вылета нет ни у игрока, ни у существа: игрок сам берёт выше,
    /// а навес и упреждение существа считает его прицел (<see cref="ProjectileArcAim"/>).
    ///
    /// Одна формула на снаряд, который владелец видит сразу, на серверный и на позу лука: две формулы
    /// уже разводили траектории, и показанная стрела перескакивала на другую дугу.
    /// </remarks>
    public readonly struct ProjectileLaunch
    {
        /// <summary>Ближе этого точка прицела считается несчитанной.</summary>
        private const float MIN_AIM_DISTANCE_SQUARED = 0.01f;

        /// <summary>Насколько точка обязана лежать впереди, чтобы считаться прицелом.</summary>
        private const float MIN_AIM_FORWARD_DOT = 0.1f;

        private static readonly float3 _forward = new float3(0f, 0f, 1f);

        public readonly float3 Position;
        public readonly float3 Velocity;

        private ProjectileLaunch(float3 position, float3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        /// <summary>Снаряд стрелка с телом: со стороны оружия прямо в точку прицела, а если она не годится — по направлению.</summary>
        /// <param name="feet">Ступни стрелка.</param>
        /// <param name="bodyHeight">Рост его формы: от него грудь и масштаб стороны оружия.</param>
        /// <param name="aimDirection">Куда стрелок целится, если точки нет или она не годится.</param>
        /// <remarks>
        /// Оси стороны оружия берутся по направлению «грудь → точка прицела»: так их одинаково получают
        /// сервер, владелец, поза и прицел существа, которому нужно заранее знать, откуда уйдёт его стрела.
        /// </remarks>
        public static ProjectileLaunch FromBody(
            IWorld world,
            ProjectileDefinition projectile,
            float3 feet,
            float bodyHeight,
            float3 aimPoint,
            float3 aimDirection,
            float speed
        )
        {
            float3 chest = ProjectileLaunchPoint.AtChestOf(feet, bodyHeight);
            float3 forward = AimForwardOf(chest, aimPoint, aimDirection);
            float3 position = ProjectileLaunchPoint.Of(world, projectile, feet, bodyHeight, forward);

            return Toward(position, aimPoint, forward, speed);
        }

        /// <summary>Снаряд из готовой точки прямо в точку прицела, а если она не годится — по направлению.</summary>
        /// <remarks>
        /// <b>Точка годится не всякая.</b> Targeting, который её не считал, кладёт в неё ступни
        /// самого исполнителя, то есть метр под рукой, — и снаряд, честно нацеленный туда,
        /// уходит в землю. Поэтому точка принимается, только если она лежит впереди
        /// по направлению; иначе остаётся само направление.
        /// </remarks>
        public static ProjectileLaunch Toward(float3 position, float3 aimPoint, float3 aimDirection, float speed)
        {
            float3 direction = math.normalizesafe(aimDirection, _forward);
            bool isAimPointUsable = IsAimPointUsable(position, aimPoint, direction);
            float3 flight = isAimPointUsable ? math.normalize(aimPoint - position) : direction;

            return new ProjectileLaunch(position, flight * speed);
        }

        /// <summary>Выстрел из заряда: скорость из заряда, точка — под перекрестием в пределах полёта стрелы.</summary>
        /// <param name="charge">Сила заряда, с которым отпустили, от 0 до 1.</param>
        /// <param name="shooterFeet">Ступни стрелка сразу после шага команды выпуска.</param>
        /// <param name="releaseInput">Команда, которая отпустила кнопку.</param>
        /// <remarks>
        /// Луч прицела ограничен тем, сколько стрела пролетит за срок жизни: дальше точка только меняла бы
        /// направление ради цели, до которой стрела не доживёт.
        /// </remarks>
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
            float lifetimeDistance = speed * projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            float3 aimPoint = ProjectileAim.PointOf(world, aim, shooterFeet, releaseInput, lifetimeDistance);
            float3 aimDirection = LookDirection.Of(releaseInput.Yaw, releaseInput.Pitch);

            return FromBody(world, projectile, shooterFeet, shooterHeight, aimPoint, aimDirection, speed);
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

            launch = FromBody(world, projectile, casterFeet, casterHeight, abilityAim.Point, abilityAim.Direction, projectile.Speed);

            return true;
        }

        /// <summary>Направление осей стороны оружия: на точку прицела от груди, а если точка не годится — прицел.</summary>
        public static float3 AimForwardOf(float3 chest, float3 aimPoint, float3 aimDirection)
        {
            float3 direction = math.normalizesafe(aimDirection, _forward);
            bool isAimPointUsable = IsAimPointUsable(chest, aimPoint, direction);

            return isAimPointUsable ? math.normalize(aimPoint - chest) : direction;
        }

        private static bool IsAimPointUsable(float3 from, float3 aimPoint, float3 direction)
        {
            float3 offset = aimPoint - from;
            float length = math.length(offset);
            bool isAimPointTooClose = length * length <= MIN_AIM_DISTANCE_SQUARED;

            if (isAimPointTooClose)
                return false;

            bool isAimPointAhead = math.dot(offset / length, direction) >= MIN_AIM_FORWARD_DOT;

            return isAimPointAhead;
        }
    }
}
