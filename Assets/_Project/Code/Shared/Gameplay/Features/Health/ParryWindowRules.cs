using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <remarks>
    /// Окно — полуинтервал <c>[тик наложения, конец)</c>. Удар катаны судится на своём тике: владелец видит
    /// искры по тому же тику, и сервер обязан решить так же.
    /// </remarks>
    public static class ParryWindowRules
    {
        public const int NO_WINDOW = LastingEffectFinder.NOT_FOUND;
        public const uint NEVER_CAUGHT = 0u;

        public static int IndexOfOpenWindowAt(GameEntity target, CombatCatalogData definitions, uint tick)
        {
            if (LastingEffectFinder.CanCarryStatuses(target) == false)
                return NO_WINDOW;

            return LastingEffectFinder.IndexOfOpenAt<ParryWindowLastingEffectData>(
                target.combatStatuses.Value,
                definitions,
                tick
            );
        }

        public static uint UntilTick(GameEntity target, CombatCatalogData definitions)
        {
            return LastingEffectFinder.LatestEndOf<ParryWindowLastingEffectData>(target, definitions);
        }

        public static uint CaughtAtTick(GameEntity target)
        {
            return target.hasParryCaughtAtTick ? target.parryCaughtAtTick.Value : NEVER_CAUGHT;
        }

        public static bool IsOpenAt(uint untilTick, uint tick)
        {
            return tick < untilTick;
        }

        /// <remarks>
        /// Пойманный удар закрывает окно тем же тиком, а предсказание на хосте судит его уже после:
        /// удар на тике поимки поэтому остаётся отбитым, хотя окна уже нет.
        /// </remarks>
        public static bool IsStrikeParriedAt(uint untilTick, uint caughtAtTick, uint strikeTick)
        {
            bool wasCaughtOnStrikeTick = caughtAtTick != NEVER_CAUGHT && caughtAtTick == strikeTick;

            return IsOpenAt(untilTick, strikeTick) || wasCaughtOnStrikeTick;
        }

        /// <remarks>Вопрос предсказанной косметики: у зеркала статусы и тик поимки приезжают от сервера.</remarks>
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
