using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class ParryGuard
    {
        private readonly CombatCatalogData _definitions;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly StatusRemover _statusRemover;
        private readonly CombatActionStateMachine _combatActionStateMachine;

        public ParryGuard(CombatCatalogData definitions,
            ParryWindowRules parryWindowRulesDependency,
            StatusRemover statusRemoverDependency,
            CombatActionStateMachine combatActionStateMachine
        )
        {
            _combatActionStateMachine = combatActionStateMachine;
            _parryWindowRules = parryWindowRulesDependency;
            _statusRemover = statusRemoverDependency;
            _definitions = definitions;
        }

        public bool TryCatch(GameEntity target, uint judgedTick, uint currentTick, out ushort replyId)
        {
            replyId = 0;
            int windowIndex = _parryWindowRules.IndexOfOpenWindowAt(target, _definitions, judgedTick);

            if (windowIndex == ParryWindowRules.NO_WINDOW)
                return false;

            CombatStatusEntry window = target.combatStatuses.Value.EntryAt(windowIndex);
            StatusDefinition definition = _definitions.StatusById(window.StatusId);

            if (definition != null && definition.TryGetLastingEffect(out ParryWindowLastingEffectData parry))
                replyId = default(CombatDefinitionIdReader).IdOf(parry.Reply);
            _statusRemover.RemoveAt(target, windowIndex);
            target.ReplaceParryCaughtAtTick(judgedTick);
            EndAbilityIfRunning(target, currentTick);

            return true;
        }

        private void EndAbilityIfRunning(GameEntity target, uint tick)
        {
            if (target.hasCombatActionState == false)
                return;

            CombatActionState action = target.combatActionState.Value;

            if (action.ActionId == (ushort)CombatActionId.Ability)
                target.ReplaceCombatActionState(_combatActionStateMachine.EndedEarly(action, tick));
        }
    }
}
