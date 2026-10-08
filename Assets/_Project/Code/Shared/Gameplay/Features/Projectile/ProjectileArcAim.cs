using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Точка прицела, прямой выстрел в которую дугой приходит в нужную точку на цели.</summary>
    /// <remarks>
    /// <b>Навес — забота прицела стрелка, а не физики снаряда</b> (пользователь, 2026-10-07). Снаряд всегда
    /// вылетает прямо в точку прицела (<see cref="ProjectileLaunch"/>), поэтому существо, которое хочет
    /// попасть, само поднимает точку над целью на то, на сколько стрела к ней опустится.
    /// Отдельной формулы вылета для существ нет, и поза лука, читающая ту же точку, совпадает со стрелой.
    /// Прямой участок полёта (<see cref="ProjectileFall"/>) учтён: ближнюю цель существо берёт без навеса.
    ///
    /// Сторона лука зависит от направления на точку, а точка — от стороны лука; несколько уточнений
    /// сводят их без поиска по миру. Чистая формула, общая для системы прицела и тестов, — поэтому статика.
    /// </remarks>
    public static class ProjectileArcAim
    {
        private const int LAUNCH_ITERATIONS = 4;
        private const int LIFT_ITERATIONS = 8;
        private const float MIN_DISTANCE = 0.0001f;

        /// <summary>Самый крутой подъём точки над целью — доля горизонтального расстояния (1 — 45°).</summary>
        private const float MAX_LIFT_SHARE = 1f;

        /// <param name="feet">Ступни стрелка.</param>
        /// <param name="bodyHeight">Рост его формы: от него грудь и сторона оружия.</param>
        /// <param name="hitPoint">Куда должна прийти дуга — точка на теле цели с упреждением.</param>
        public static float3 PointFor(IWorld world, ProjectileDefinition projectile, float3 feet, float bodyHeight, float3 hitPoint)
        {
            float3 chest = ProjectileLaunchPoint.AtChestOf(feet, bodyHeight);
            float3 aimPoint = hitPoint;

            for (int iteration = 0; iteration < LAUNCH_ITERATIONS; iteration++)
            {
                float3 forward = math.normalizesafe(aimPoint - chest, math.forward());
                float3 launch = ProjectileLaunchPoint.Of(world, projectile, feet, bodyHeight, forward);
                aimPoint = TangentPointOf(launch, hitPoint, projectile);
            }

            return aimPoint;
        }

        /// <summary>Сколько секунд снаряд, выпущенный прямо в поднятую точку, летит до цели.</summary>
        /// <remarks>Нужна упреждению: время полёта той самой дуги, которую выберет прицел.</remarks>
        public static float FlightSecondsTo(float3 launch, float3 hitPoint, ProjectileDefinition projectile)
        {
            LiftedAim aim = LiftedAimOf(launch, hitPoint, projectile);

            return aim.FlightSeconds;
        }

        /// <summary>Точка, прямой выстрел в которую из <paramref name="launch"/> с тяжестью приходит в цель.</summary>
        private static float3 TangentPointOf(float3 launch, float3 hitPoint, ProjectileDefinition projectile)
        {
            LiftedAim aim = LiftedAimOf(launch, hitPoint, projectile);

            return aim.Point;
        }

        /// <remarks>
        /// <b>Поднимает точку на столько, на сколько снаряд опустится к цели</b> (<see cref="ProjectileFall.VerticalShiftAfter"/>).
        /// Горизонтальная скорость прямого вылета постоянна, поэтому снаряд, нацеленный в поднятую точку, проходит над
        /// целью через время своего полёта и к этому моменту опускается на неё. Время зависит от подъёма, подъём —
        /// от времени: несколько уточнений сводят их. Пока цель в пределах прямого участка, подъёма нет вовсе.
        /// Подъём не круче <see cref="MAX_LIFT_SHARE"/> горизонтали: недостижимую цель существо берёт под этим углом,
        /// а не уводит стрелу в небо.
        /// </remarks>
        private static LiftedAim LiftedAimOf(float3 launch, float3 hitPoint, ProjectileDefinition projectile)
        {
            float speed = math.max(projectile.Speed, MIN_DISTANCE);
            float horizontal = math.distance(launch.xz, hitPoint.xz);
            float seconds = math.distance(launch, hitPoint) / speed;
            float3 aimPoint = hitPoint;

            for (int iteration = 0; iteration < LIFT_ITERATIONS; iteration++)
            {
                float fall = -ProjectileFall.VerticalShiftAfter(projectile, speed, seconds);
                float lift = math.min(math.max(fall, 0f), horizontal * MAX_LIFT_SHARE);
                aimPoint = hitPoint + math.up() * lift;
                seconds = SecondsAlong(launch, aimPoint, horizontal, speed);
            }

            return new LiftedAim(aimPoint, seconds);
        }

        /// <summary>Время прямого полёта к точке над целью: горизонталь делится на горизонтальную скорость.</summary>
        private static float SecondsAlong(float3 launch, float3 aimPoint, float horizontal, float speed)
        {
            float3 direction = math.normalizesafe(aimPoint - launch);
            float horizontalSpeed = speed * math.length(direction.xz);
            bool hasHorizontalFlight = horizontal > MIN_DISTANCE && horizontalSpeed > MIN_DISTANCE;

            return hasHorizontalFlight ? horizontal / horizontalSpeed : math.distance(launch, aimPoint) / speed;
        }

        private readonly struct LiftedAim
        {
            public readonly float3 Point;
            public readonly float FlightSeconds;

            public LiftedAim(float3 point, float flightSeconds)
            {
                Point = point;
                FlightSeconds = flightSeconds;
            }
        }
    }
}
