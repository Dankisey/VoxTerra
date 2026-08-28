using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Чистые правила временного боевого режима.</summary>
    public static class CombatMode
    {
        public const uint ACTION_DURATION_TICKS = 90u;
        public const float DAMAGE_RUN_AWAY_DOT_THRESHOLD = 0.5f;

        /// <summary>Активен ли режим в начале указанного тика.</summary>
        public static bool IsActive(uint untilTick, uint currentTick)
        {
            return currentTick < untilTick;
        }

        /// <summary>Продлевает режим, но никогда не сокращает уже выданное время.</summary>
        public static uint ExtendedUntil(uint currentUntilTick, uint currentTick, uint durationTicks)
        {
            uint requestedUntilTick = currentTick + durationTicks;

            return currentUntilTick > requestedUntilTick ? currentUntilTick : requestedUntilTick;
        }

        /// <summary>Запускает или продлевает режим от доступного боевого намерения.</summary>
        public static uint ExtendedByInput(uint currentUntilTick, uint currentTick, PlayerInputButtons pressedButtons)
        {
            const PlayerInputButtons modeStartingButtons =
                PlayerInputButtons.PrimaryAttack |
                PlayerInputButtons.AbilityOne |
                PlayerInputButtons.AbilityTwo |
                PlayerInputButtons.AbilityThree;

            return (pressedButtons & modeStartingButtons) == PlayerInputButtons.None
                ? currentUntilTick
                : ExtendedUntil(currentUntilTick, currentTick, ACTION_DURATION_TICKS);
        }

        /// <summary>
        /// Нужно ли включать режим от урона. Игрок, который уже уверенно бежит от источника,
        /// остаётся в свободном режиме: попадание сзади не должно отбирать камеру.
        /// </summary>
        public static bool ShouldExtendFromDamage(
            float3 victimPosition,
            float3 sourcePosition,
            float3 movementVelocity,
            float runningAwayDotThreshold = DAMAGE_RUN_AWAY_DOT_THRESHOLD)
        {
            float3 away = victimPosition - sourcePosition;
            away.y = 0f;
            movementVelocity.y = 0f;

            float awayLength = math.length(away);
            float movementLength = math.length(movementVelocity);

            if (awayLength <= math.EPSILON || movementLength <= math.EPSILON)
                return true;

            float dot = math.dot(away / awayLength, movementVelocity / movementLength);

            return dot <= runningAwayDotThreshold;
        }
    }
}
