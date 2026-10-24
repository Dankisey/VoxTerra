using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class ParryWindowRules
    {
        public const int NO_WINDOW = LastingEffectFinder.NOT_FOUND;
        public const uint NEVER_CAUGHT = 0u;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly LastingEffectFinder _lastingEffectFinder;

        public ParryWindowRules(ActionStepTiming actionStepTimingDependency, LastingEffectFinder lastingEffectFinderDependency)
        {
            _actionStepTiming = actionStepTimingDependency;
            _lastingEffectFinder = lastingEffectFinderDependency;
        }

        public int IndexOfOpenWindowAt(GameEntity target, CombatCatalogData definitions, uint tick)
        {
            if (_lastingEffectFinder.CanCarryStatuses(target) == false)
                return NO_WINDOW;

            return _lastingEffectFinder.IndexOfOpenAt<ParryWindowLastingEffectData>(
                target.combatStatuses.Value,
                definitions,
                tick
            );
        }

        public uint UntilTick(GameEntity target, CombatCatalogData definitions)
        {
            return _lastingEffectFinder.LatestEndOf<ParryWindowLastingEffectData>(target, definitions);
        }

        public uint CaughtAtTick(GameEntity target)
        {
            return target.hasParryCaughtAtTick ? target.parryCaughtAtTick.Value : NEVER_CAUGHT;
        }

        public bool IsOpenAt(uint untilTick, uint tick)
        {
            return tick < untilTick;
        }

        public bool IsStrikeParriedAt(uint untilTick, uint caughtAtTick, uint strikeTick)
        {
            bool wasCaughtOnStrikeTick = caughtAtTick != NEVER_CAUGHT && caughtAtTick == strikeTick;

            return IsOpenAt(untilTick, strikeTick) || wasCaughtOnStrikeTick;
        }

        public bool IsStrikeParried(GameEntity target, CombatCatalogData definitions, uint strikeTick)
        {
            return IsStrikeParriedAt(UntilTick(target, definitions), CaughtAtTick(target), strikeTick);
        }

        public uint JudgedTickOf(DamageRequestComponent request, GameEntity attacker, uint currentTick)
        {
            bool isStrike = request.SourceKind == CombatSourceKind.Action && attacker != null;

            return isStrike ? _actionStepTiming.JudgedTickOf(attacker, currentTick) : currentTick;
        }
    }
}
