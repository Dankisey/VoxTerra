using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    public sealed class StaggerRules
    {
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly LivingEntityFinder _livingEntityFinder;

        public StaggerRules(CombatActionStateMachine combatActionStateMachineDependency, LivingEntityFinder livingEntityFinderDependency)
        {
            _combatActionStateMachine = combatActionStateMachineDependency;
            _livingEntityFinder = livingEntityFinderDependency;
        }

        public void StaggerIfAlive(GameEntity target, int durationTicks, uint tick)
        {
            bool canBeStaggered = _livingEntityFinder.IsLiving(target) && target.hasCombatActionState;

            if (canBeStaggered == false)
                return;

            CombatActionState action = target.combatActionState.Value;
            target.ReplaceCombatActionState(_combatActionStateMachine.Staggered(action, tick, durationTicks));
        }
    }
}
