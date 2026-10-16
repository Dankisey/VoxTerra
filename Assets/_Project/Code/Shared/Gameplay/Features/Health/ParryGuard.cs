using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Одно правило расходования окна для ближнего удара и отражения летящего снаряда.</summary>
    public sealed class ParryGuard
    {
        private readonly CombatCatalogData _definitions;

        public ParryGuard(CombatCatalogData definitions)
        {
            _definitions = definitions;
        }

        public bool TryCatch(GameEntity target, uint judgedTick, uint currentTick, out ushort replyId)
        {
            replyId = 0;
            int windowIndex = ParryWindowRules.IndexOfOpenWindowAt(target, _definitions, judgedTick);

            if (windowIndex == ParryWindowRules.NO_WINDOW)
                return false;

            CombatStatusEntry window = target.combatStatuses.Value.EntryAt(windowIndex);
            StatusDefinition definition = _definitions.StatusById(window.StatusId);

            if (definition != null && definition.TryGetLastingEffect(out ParryWindowLastingEffectData parry))
                replyId = CombatDefinition.IdOf(parry.Reply);

            StatusRemover.RemoveAt(target, windowIndex);
            target.ReplaceParryCaughtAtTick(judgedTick);
            EndAbilityIfRunning(target, currentTick);

            return true;
        }

        private static void EndAbilityIfRunning(GameEntity target, uint tick)
        {
            if (target.hasCombatActionState == false)
                return;

            CombatActionState action = target.combatActionState.Value;

            if (action.ActionId == (ushort)CombatActionId.Ability)
                target.ReplaceCombatActionState(CombatActionStateMachine.EndedEarly(action, tick));
        }
    }
}
