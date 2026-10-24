using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    public sealed class ApplyStaggerRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;

        public ApplyStaggerRequestsSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.StaggerRequest)
        {
            _game = contexts.game;
            _definitions = catalog.Definitions;
        }

        protected override void Execute(GameEntity entity)
        {
            StaggerRequestComponent request = entity.staggerRequest;

            if (request.DurationTicks <= 0 || request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            uint tick = (uint)_game.simulationTick.Value;
            int durationTicks = request.DurationTicks;
            bool isOwnStagger = request.SourceNetworkId == request.TargetNetworkId;
            bool isStaggeredOnlyInWindows = target != null && target.hasStaggeredOnlyInWindows && isOwnStagger == false;

            if (isStaggeredOnlyInWindows)
            {
                if (IsInInterruptWindow(target, tick) == false)
                    return;

                durationTicks = target.staggeredOnlyInWindows.StaggerTicks;
            }

            StaggerRules.StaggerIfAlive(target, durationTicks, tick);
        }

        private bool IsInInterruptWindow(GameEntity target, uint tick)
        {
            if (target.hasCombatActionState == false)
                return false;

            CombatActionState action = target.combatActionState.Value;
            CombatActionDefinition definition = action.ActionId == (ushort)CombatActionId.None ? null : _definitions.ActionById(action.DefinitionId);
            bool hasStartedPhase = tick >= action.PhaseStartedAtTick;

            return definition != null && hasStartedPhase && definition.IsInterruptibleIn((CombatActionPhase)action.PhaseIndex);
        }
    }
}
