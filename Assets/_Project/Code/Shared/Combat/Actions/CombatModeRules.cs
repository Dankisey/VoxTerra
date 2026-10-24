using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Actions
{
    public sealed class CombatModeRules
    {
        public const uint ACTION_DURATION_TICKS = 90u;
        public const float DAMAGE_RUN_AWAY_DOT_THRESHOLD = 0.5f;

        public bool IsActive(uint untilTick, uint currentTick)
        {
            return currentTick < untilTick;
        }

        public uint ExtendedUntil(uint currentUntilTick, uint currentTick, uint durationTicks)
        {
            uint requestedUntilTick = currentTick + durationTicks;

            return currentUntilTick > requestedUntilTick ? currentUntilTick : requestedUntilTick;
        }

        public bool ShouldExtendFromDamage(
            float3 victimPosition,
            float3 sourcePosition,
            float3 movementVelocity,
            float runningAwayDotThreshold = DAMAGE_RUN_AWAY_DOT_THRESHOLD
        )
        {
            float3 away = victimPosition - sourcePosition;
            away.y = 0f;
            movementVelocity.y = 0f;

            float awayLength = math.length(away);
            float movementLength = math.length(movementVelocity);
            bool isDirectionUnknown = awayLength <= math.EPSILON || movementLength <= math.EPSILON;

            if (isDirectionUnknown)
                return true;

            float awayAlignment = math.dot(away / awayLength, movementVelocity / movementLength);
            bool isNotRunningAway = awayAlignment <= runningAwayDotThreshold;

            return isNotRunningAway;
        }
    }
}
