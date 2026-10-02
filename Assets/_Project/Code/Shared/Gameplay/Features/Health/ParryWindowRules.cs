using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Открыто ли окно парирования, до какого тика и на каком тике судить пришедший удар.</summary>
    /// <remarks>
    /// Окно — статус с длящимся эффектом парирования, полуинтервал <c>[тик наложения, конец)</c>.
    /// Удар катаны судится на своём тике, как и неуязвимость: владелец видит искры по тому же тику,
    /// и сервер обязан решить так же. Остальной урон — снаряд, зона, статус — на тике, в котором пришёл.
    /// </remarks>
    public static class ParryWindowRules
    {
        public const int NO_WINDOW = LastingEffectFinder.NOT_FOUND;
        public const uint NEVER_CAUGHT = 0u;

        /// <summary>Слот статуса, чьё окно открыто в данный тик; <see cref="NO_WINDOW"/> — такого нет.</summary>
        public static int OpenWindowAt(GameEntity target, CombatCatalogData definitions, uint tick)
        {
            if (LastingEffectFinder.CanCarryStatuses(target) == false)
                return NO_WINDOW;

            return LastingEffectFinder.IndexOfOpenAt<ParryWindowLastingEffectData>(
                target.combatStatuses.Value,
                definitions,
                tick
            );
        }

        /// <remarks>Срок едет зрителям полем моста: по нему атакующий предсказывает отбитый удар.</remarks>
        public static uint UntilTick(GameEntity target, CombatCatalogData definitions)
        {
            return LastingEffectFinder.LatestEndOf<ParryWindowLastingEffectData>(target, definitions);
        }

        public static uint CaughtAtTick(GameEntity target)
        {
            return target.hasParryCaughtAtTick ? target.parryCaughtAtTick.Value : NEVER_CAUGHT;
        }

        /// <remarks>Срок едет полем моста, а начала окна зритель не знает: судится только конец.</remarks>
        public static bool IsOpenAt(uint untilTick, uint tick)
        {
            return tick < untilTick;
        }

        /// <remarks>
        /// Пойманный удар закрывает окно тем же тиком, а предсказание на хосте судит его уже после:
        /// по одному сроку окна оно рисовало попадание рядом с искрами. Удар на тике поимки поэтому
        /// остаётся отбитым, хотя окна уже нет.
        /// </remarks>
        public static bool IsStrikeParriedAt(uint untilTick, uint caughtAtTick, uint strikeTick)
        {
            bool wasCaughtOnStrikeTick = caughtAtTick != NEVER_CAUGHT && caughtAtTick == strikeTick;

            return IsOpenAt(untilTick, strikeTick) || wasCaughtOnStrikeTick;
        }

        /// <summary>Отбит ли удар этого тика по тому, что известно о цели, — вопрос предсказанной косметики.</summary>
        /// <remarks>У зеркала клиента статусы и тик поимки приезжают от сервера, и спрашивается то же правило.</remarks>
        public static bool IsStrikeParried(GameEntity target, CombatCatalogData definitions, uint strikeTick)
        {
            return IsStrikeParriedAt(UntilTick(target, definitions), CaughtAtTick(target), strikeTick);
        }

        public static uint JudgedTickOf(DamageRequestComponent request, GameEntity attacker, uint currentTick)
        {
            bool isStrike = request.SourceKind == CombatSourceKind.Action && attacker != null;

            return isStrike ? ActionStepTiming.JudgedTickOf(attacker, currentTick) : currentTick;
        }
    }
}
