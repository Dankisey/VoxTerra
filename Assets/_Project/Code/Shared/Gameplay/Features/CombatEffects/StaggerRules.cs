using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <remarks>Неуязвимость здесь не проверяется: чужое прерывание на неуязвимого не ложится ещё в <c>CombatEffectEmitter</c>.</remarks>
    public static class StaggerRules
    {
        public static void StaggerIfAlive(GameEntity target, int durationTicks, uint tick)
        {
            bool canBeStaggered = LivingEntityFinder.IsLiving(target) && target.hasCombatActionState;

            if (canBeStaggered == false)
                return;

            CombatActionState action = target.combatActionState.Value;
            target.ReplaceCombatActionState(CombatActionStateMachine.Staggered(action, tick, durationTicks));
        }
    }
}
