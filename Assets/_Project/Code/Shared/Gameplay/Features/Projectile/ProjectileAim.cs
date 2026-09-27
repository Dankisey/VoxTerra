using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Куда игрок целится и с какой скоростью туда лететь.</summary>
    /// <remarks>
    /// <b>Правило одно на все снаряды: луч из середины камеры находит точку, а снаряд летит
    /// из руки в эту точку.</b> Так решил пользователь 2026-09-24, и это единственный способ
    /// свести перекрестие с попаданием: камера стоит у плеча и выше руки, поэтому «лететь
    /// туда же, куда смотрит камера» означает промах влево и вниз ровно на её смещение.
    ///
    /// <b>Тяжесть снаряда учитывается подъёмом ствола, а не игнорируется.</b> Прямая линия
    /// от руки к точке — это линия, по которой снаряд полетел бы без тяжести; с ней стрела
    /// падала ниже перекрестия тем сильнее, чем дальше цель. Здесь решается обычная
    /// баллистическая задача: при какой начальной скорости той же длины дуга проходит через
    /// точку. Из двух решений берётся пологое — оно быстрее и читается как выстрел, а не
    /// как навес.
    /// </remarks>
    public static class ProjectileAim
    {
        private const float MIN_DISTANCE = 0.0001f;
        private const uint NO_SELF = 0u;
        private const float HALF_TICK = 0.5f;

        /// <summary>Какую долю своей предельной дальности снаряд считает рабочим прицелом.</summary>
        /// <remarks>
        /// Ровно на пределе дальности дуга идёт под 45°, то есть выстрел превращается в навес.
        /// Две трети от предела оставляют пологую дугу, в которую ещё видно, куда целишься.
        /// </remarks>
        private const float SIGHT_RANGE_SHARE = 0.7f;

        /// <summary>Дальность, на которую имеет смысл целиться этим снарядом.</summary>
        /// <remarks>
        /// <b>Луч, не попавший ни во что, обязан дать точку, до которой снаряд долетает.</b>
        /// Иначе решения баллистической задачи нет вовсе, и выстрел сваливается в прямую линию
        /// без поправки — то есть ровно в то поведение, из-за которого перекрестие и не
        /// совпадало. У стрелы при 30 м/с и тяжести 25 предел — 36 м, а «сколько она пролетит
        /// за свой срок жизни» даёт 90: целиться туда нельзя.
        ///
        /// Дальность не бывает и слишком маленькой: точка в восьми метрах означает, что за ней
        /// снаряд уходит в сторону от луча прицела — он пересекает его и продолжает вбок.
        /// Поэтому предел берётся от самого снаряда, а не от того, как далеко бросает
        /// способность.
        /// </remarks>
        public static float SightDistance(float speed, float gravity, float maximumDistance)
        {
            float fall = FallAcceleration(gravity);
            bool isWeightless = fall <= MIN_DISTANCE;

            if (isWeightless)
                return maximumDistance;

            return math.min(maximumDistance, speed * speed / fall * SIGHT_RANGE_SHARE);
        }

        /// <summary>Точка, в которую смотрит перекрестие: первый твёрдый блок или предел дальности.</summary>
        /// <remarks>
        /// Персонажей луч не проверяет, и это осознанно: он ищет, где кончается видимый мир,
        /// а не кого задеть. Попадание в цель считается уже полётом самого снаряда.
        /// </remarks>
        public static float3 PointOf(
            IWorld world,
            CombatAimParams aim,
            float3 feet,
            InputCommand input,
            float maximumDistance
        )
        {
            return PointOf(world, aim, feet, input, maximumDistance, null, NO_SELF);
        }

        /// <summary>Та же точка, но луч видит и чужих персонажей.</summary>
        /// <remarks>
        /// Список целей есть только у симуляции. Клиент, рисующий предсказанную стрелу, зовёт
        /// перегрузку без него и потому целится в рельеф за спиной противника: расхождение
        /// с серверной стрелой исправляет её авторитетное сообщение, ради чего оно и есть.
        /// </remarks>
        public static float3 PointOf(
            IWorld world,
            CombatAimParams aim,
            float3 feet,
            InputCommand input,
            float maximumDistance,
            List<GameEntity> candidates,
            uint selfNetworkId
        )
        {
            float3 rayOrigin = CombatAimOrigin.Of(feet, aim, input);
            float3 rayDirection = BowMath.AimDirection(input.Yaw, input.Pitch);
            CombatAimRay ray = new CombatAimRay(rayOrigin, rayDirection);
            float rayLength = math.max(MIN_DISTANCE, maximumDistance);

            float distance = CombatAimRayCast.DistanceToFirstBlocker(
                world,
                ray,
                rayLength,
                candidates,
                selfNetworkId
            );

            return ray.Origin + ray.Direction * distance;
        }

        /// <summary>Начальная скорость снаряда, чья дуга проходит через точку прицела.</summary>
        /// <remarks>
        /// Без тяжести задача вырождается в прямую линию. С тяжестью решается уравнение
        /// на угол возвышения: <c>tan θ = (v² ± sqrt(v⁴ − g(g·d² + 2·h·v²))) / (g·d)</c>,
        /// где <c>d</c> — горизонтальное расстояние, <c>h</c> — превышение цели, <c>g</c> —
        /// величина тяжести. Берётся меньший корень: пологая дуга.
        ///
        /// Отрицательный дискриминант означает «не добивает» — цель дальше, чем снаряд может
        /// улететь в принципе. Тогда снаряд идёт по прямой на цель и падает, не долетев.
        /// Навес под 45° тут был бы дальше, но выглядел бы поломкой: игрок целится в горизонт
        /// и получает выстрел в небо. У стрелы при 30 м/с и тяжести 25 предел — 36 м,
        /// а точка прицела при промахе по миру уезжает на все 90.
        /// </remarks>
        public static float3 VelocityToward(float3 launch, float3 target, float speed, float gravity)
        {
            float3 offset = target - launch;
            float3 flat = new float3(offset.x, 0f, offset.z);
            float horizontal = math.length(flat);
            float fall = FallAcceleration(gravity);
            bool isStraightShot = fall <= MIN_DISTANCE || horizontal <= MIN_DISTANCE;

            if (isStraightShot)
                return StraightVelocity(offset, speed);

            float3 direction = flat / horizontal;
            float squared = speed * speed;
            float discriminant = squared * squared - fall * (fall * horizontal * horizontal + 2f * offset.y * squared);
            bool isOutOfReach = discriminant < 0f;

            if (isOutOfReach)
                return StraightVelocity(offset, speed);

            float tangent = (squared - math.sqrt(discriminant)) / (fall * horizontal);
            float3 aimed = direction + math.up() * tangent;
            float3 velocity = StraightVelocity(aimed, speed);

            return WithTickCompensation(velocity, gravity);
        }

        /// <summary>Тяжесть как положительная величина падения; тяжесть вверх считается нулём.</summary>
        private static float FallAcceleration(float gravity)
        {
            return -math.min(0f, gravity);
        }

        /// <summary>Поправка на то, что тик дискретный, а формула непрерывная.</summary>
        /// <remarks>
        /// Движение снаряда считается полушаговым методом Эйлера: скорость получает тяжесть
        /// целым тиком и только потом двигает снаряд. За <c>n</c> тиков он падает на
        /// <c>g·dt²·n(n+1)/2</c> вместо непрерывных <c>g·dt²·n²/2</c> — то есть ровно так,
        /// как если бы начальная вертикальная скорость была на <c>g·dt/2</c> меньше.
        /// Разница линейна по времени и на дальнем выстреле набирает десятки сантиметров,
        /// поэтому её проще вернуть обратно, чем объяснять игроку.
        ///
        /// Длина скорости от этого перестаёт быть ровно заданной, но отличается меньше чем
        /// на процент: при 30 м/с поправка равна 0.4 м/с.
        /// </remarks>
        private static float3 WithTickCompensation(float3 velocity, float gravity)
        {
            velocity.y -= gravity * SimulationTime.TICK_DELTA * HALF_TICK;

            return velocity;
        }

        private static float3 StraightVelocity(float3 offset, float speed)
        {
            float length = math.length(offset);
            bool hasDirection = length > MIN_DISTANCE;

            return hasDirection ? offset / length * speed : new float3(0f, 0f, speed);
        }
    }
}
