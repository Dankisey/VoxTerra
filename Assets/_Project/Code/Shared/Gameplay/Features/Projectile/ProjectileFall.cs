using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public static class ProjectileFall
    {
        private const float MIN_TICK_DISTANCE = 0.0001f;
        private const float HALF = 0.5f;

        public static int StraightTicksOf(ProjectileDefinition definition, float speed)
        {
            float tickDistance = speed * SimulationTime.TICK_DELTA;
            bool hasStraightPart = definition.StraightDistance > 0f && tickDistance > MIN_TICK_DISTANCE;

            if (hasStraightPart == false)
                return 0;

            return (int)math.floor(definition.StraightDistance / tickDistance);
        }

        public static uint StartTickOf(ProjectileDefinition definition, GameEntity projectile)
        {
            ProjectileComponent state = projectile.projectile;

            if (projectile.isProjectileReflected)
                return state.SpawnTick;

            return state.SpawnTick + (uint)StraightTicksOf(definition, state.LaunchSpeed);
        }

        public static bool IsFallingAt(ProjectileDefinition definition, GameEntity projectile, uint tick, bool isInWater)
        {
            return isInWater || tick >= StartTickOf(definition, projectile);
        }

        public static float VerticalShiftAfter(ProjectileDefinition definition, float speed, float seconds)
        {
            float flightTicks = seconds / SimulationTime.TICK_DELTA;
            float fallingTicks = math.max(0f, flightTicks - StraightTicksOf(definition, speed));
            float tickSquared = SimulationTime.TICK_DELTA * SimulationTime.TICK_DELTA;

            // Gravity changes velocity before each tick's move, so m falling ticks drop g·dt²·m(m+1)/2, not g·t²/2.
            return definition.Gravity * tickSquared * fallingTicks * (fallingTicks + 1f) * HALF;
        }
    }
}
