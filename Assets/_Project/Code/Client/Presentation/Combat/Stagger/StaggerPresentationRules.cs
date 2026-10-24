using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    public sealed class StaggerPresentationRules
    {
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatantDeathRules _combatantDeathRules;

        public StaggerPresentationRules(CharacterCapabilityRules characterCapabilityRulesDependency, CombatantDeathRules combatantDeathRulesDependency)
        {
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _combatantDeathRules = combatantDeathRulesDependency;
        }

        public bool IsActiveAt(GameEntity combatant, uint tick, out bool isDead)
        {
            isDead = _combatantDeathRules.IsDead(combatant);

            return IsActiveAt(combatant, tick);
        }

        public bool IsActiveAt(GameEntity combatant, uint tick)
        {
            bool hasAction = combatant != null && combatant.isEnabled && combatant.hasCombatActionState;

            return hasAction && IsActiveAt(combatant.combatActionState.Value, combatant.isDead, tick);
        }

        public bool IsActiveAt(CombatActionState action, bool isDead, uint tick)
        {
            bool isInPhase = tick >= action.PhaseStartedAtTick && tick < action.PhaseEndsAtTick;

            return isDead == false && _characterCapabilityRules.IsStaggered(action) && isInPhase;
        }
    }
}
