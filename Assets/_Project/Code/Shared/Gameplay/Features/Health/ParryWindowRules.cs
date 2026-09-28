using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Melee;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Открыто ли окно парирования в данный тик и на каком тике судить пришедший удар.</summary>
    /// <remarks>
    /// Удар катаны судится на своём тике, как и неуязвимость: владелец видит искры по тому же тику, и сервер
    /// обязан решить так же. Остальной урон — снаряд, зона, статус — на тике, в котором пришёл.
    /// </remarks>
    public static class ParryWindowRules
    {
        public static bool IsOpenAt(ParryWindowComponent window, uint tick)
        {
            return window.OpenedAtTick <= tick && tick < window.UntilTick;
        }

        public static uint JudgedTickOf(DamageRequestComponent request, GameEntity attacker, uint currentTick)
        {
            bool isStrike = request.SourceKind == CombatSourceKind.Action && attacker != null;

            return isStrike ? KatanaStrikeTiming.JudgedTickOf(attacker, currentTick) : currentTick;
        }
    }
}
