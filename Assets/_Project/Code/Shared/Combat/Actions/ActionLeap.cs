using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Actions
{
    public static class ActionLeap
    {
        private const int MAX_AIR_TICKS = 300;

        public static float LaunchUpSpeedOf(float height, float gravity)
        {
            return math.sqrt(2f * math.abs(gravity) * math.max(0f, height));
        }

        public static int AirTicksOf(float height, float gravity)
        {
            float speed = LaunchUpSpeedOf(height, gravity);
            float lift = speed * SimulationTime.TICK_DELTA;
            int ticks = 1;

            while (lift > 0f && ticks < MAX_AIR_TICKS)
            {
                speed += gravity * SimulationTime.TICK_DELTA;
                lift += speed * SimulationTime.TICK_DELTA;
                ticks++;
            }

            return ticks;
        }

        public static float ForwardSpeedOf(float distance, float height, float gravity)
        {
            return distance / (AirTicksOf(height, gravity) * SimulationTime.TICK_DELTA);
        }

        public static uint LaunchTickOf(uint actionStartedAtTick, CombatActionDefinition definition, float gravity)
        {
            uint strikeTick = actionStartedAtTick + (uint)definition.WindupTicks;
            uint airTicks = (uint)AirTicksOf(definition.LeapHeight, gravity);

            return airTicks >= definition.WindupTicks ? actionStartedAtTick : strikeTick - airTicks;
        }

        public static float FlightShareAt(uint actionStartedAtTick, CombatActionDefinition definition, float gravity, uint tick)
        {
            uint launchTick = LaunchTickOf(actionStartedAtTick, definition, gravity);
            uint strikeTick = actionStartedAtTick + (uint)definition.WindupTicks;

            if (tick <= launchTick || strikeTick <= launchTick)
                return 0f;

            return math.saturate((tick - launchTick) / (float)(strikeTick - launchTick));
        }
    }
}
