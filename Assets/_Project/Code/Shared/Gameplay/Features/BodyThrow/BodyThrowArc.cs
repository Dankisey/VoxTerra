using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    /// <summary>Скорость вылета брошенного тела: дуга под заданным углом по курсу броска приходит в точку.</summary>
    /// <remarks>
    /// Тело летит обычным шагом движения: тяжесть прибавляется к скорости до перемещения каждого тика. Поэтому время полёта
    /// решается для этого дискретного шага, а не для непрерывной параболы — иначе дуга на дальнем броске недолетала бы.
    /// Статически: чистая формула без состояния, общая для системы броска и тестов.
    /// </remarks>
    public static class BodyThrowArc
    {
        private const float MIN_DISTANCE = 0.5f;

        /// <param name="course">Горизонтальное направление броска единичной длины.</param>
        /// <param name="gravity">Ускорение тяжести тела, м/с², отрицательное.</param>
        public static float3 LaunchVelocityOf(float3 from, float3 to, float3 course, float angleDegrees, float maxSpeed, float gravity)
        {
            float angle = math.radians(angleDegrees);
            float cosine = math.cos(angle);
            float sine = math.sin(angle);
            float speed = math.min(SpeedToReach(from, to, course, angle, gravity), maxSpeed);

            return course * (speed * cosine) + new float3(0f, speed * sine, 0f);
        }

        /// <summary>Сколько секунд тело летит до точки по такой дуге; без решения — сколько летит на предельной скорости до той же высоты.</summary>
        public static float FlightSecondsTo(float3 from, float3 to, float3 course, float angleDegrees, float maxSpeed, float gravity)
        {
            float3 velocity = LaunchVelocityOf(from, to, course, angleDegrees, maxSpeed, gravity);
            float horizontalSpeed = math.length(velocity.xz);
            float distance = DistanceAlong(from, to, course);

            return horizontalSpeed > 0f ? distance / horizontalSpeed : 0f;
        }

        /// <returns>Бесконечность, если под этим углом точку не достать: она выше прямой броска.</returns>
        private static float SpeedToReach(float3 from, float3 to, float3 course, float angle, float gravity)
        {
            float distance = DistanceAlong(from, to, course);
            float rise = to.y - from.y;
            float climbLeft = distance * math.tan(angle) - rise;
            float fall = -gravity;

            if (climbLeft <= 0f || fall <= 0f)
                return float.PositiveInfinity;

            // Высота через T секунд: T·vy − g·T·(T + dt)/2, а vy·T = d·tg(угла); остаётся квадратное уравнение на T.
            float tick = SimulationTime.TICK_DELTA;
            float discriminant = fall * fall * tick * tick + 8f * fall * climbLeft;
            float flightSeconds = (-fall * tick + math.sqrt(discriminant)) / (2f * fall);
            float horizontalSpeed = distance / flightSeconds;

            return horizontalSpeed / math.cos(angle);
        }

        private static float DistanceAlong(float3 from, float3 to, float3 course)
        {
            float3 offset = to - from;

            return math.max(MIN_DISTANCE, offset.x * course.x + offset.z * course.z);
        }
    }
}
