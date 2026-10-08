using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Когда снаряд начинает падать и насколько он опустится за время полёта.</summary>
    /// <remarks>
    /// <b>Как у луков BotW</b> (пользователь, 2026-10-08): первые <see cref="ProjectileDefinition.StraightDistance"/>
    /// метров снаряд летит прямо, дальше действует тяжесть. Прямой вылет в точку прицела тогда приходит точно
    /// в перекрестие, а не ниже него; дальнюю цель игрок берёт выше сам. Дальность переводится в целые тики
    /// по скорости вылета, поэтому одинакова у сервера, догона, владельца и зрителя. В воде снаряд падает всегда:
    /// иначе стрела, погашенная водой, висела бы в ней до конца прямого участка. Отражённая стрела прямого участка не имеет.
    ///
    /// Чистая формула без состояния, общая для полёта, клиентской дуги и прицела существа, — поэтому статика.
    /// </remarks>
    public static class ProjectileFall
    {
        private const float MIN_TICK_DISTANCE = 0.0001f;
        private const float HALF = 0.5f;

        /// <summary>Сколько первых тиков полёта снаряд с этой скоростью летит без тяжести.</summary>
        public static int StraightTicksOf(ProjectileDefinition definition, float speed)
        {
            float tickDistance = speed * SimulationTime.TICK_DELTA;
            bool hasStraightPart = definition.StraightDistance > 0f && tickDistance > MIN_TICK_DISTANCE;

            if (hasStraightPart == false)
                return 0;

            return (int)math.floor(definition.StraightDistance / tickDistance);
        }

        /// <summary>Первый тик, на котором летящий снаряд уже падает.</summary>
        /// <remarks>
        /// Считается от тика рождения и скорости вылета, отдельного поля у снаряда нет. Отражённый парированием
        /// снаряд падает сразу (пользователь, 2026-10-08): медленная стрела, летящая прямо, выглядела плывущей.
        /// </remarks>
        public static uint StartTickOf(ProjectileDefinition definition, GameEntity projectile)
        {
            ProjectileComponent state = projectile.projectile;

            if (projectile.isProjectileReflected)
                return state.SpawnTick;

            return state.SpawnTick + (uint)StraightTicksOf(definition, state.LaunchSpeed);
        }

        /// <summary>Действует ли на снаряд тяжесть в этом тике.</summary>
        public static bool IsFallingAt(ProjectileDefinition definition, GameEntity projectile, uint tick, bool isInWater)
        {
            return isInWater || tick >= StartTickOf(definition, projectile);
        }

        /// <summary>На сколько тяжесть сдвинет снаряд по вертикали за <paramref name="seconds"/> полёта; падение отрицательно.</summary>
        /// <remarks>
        /// Скорость получает тяжесть целым тиком и только потом двигает снаряд, поэтому за <c>m</c> тиков падения
        /// сдвиг равен <c>g·dt²·m(m+1)/2</c>, а не непрерывным <c>g·t²/2</c>. Вода и поток здесь не учитываются:
        /// это оценка для прицела, а не полёт.
        /// </remarks>
        public static float VerticalShiftAfter(ProjectileDefinition definition, float speed, float seconds)
        {
            float flightTicks = seconds / SimulationTime.TICK_DELTA;
            float fallingTicks = math.max(0f, flightTicks - StraightTicksOf(definition, speed));
            float tickSquared = SimulationTime.TICK_DELTA * SimulationTime.TICK_DELTA;

            return definition.Gravity * tickSquared * fallingTicks * (fallingTicks + 1f) * HALF;
        }
    }
}
