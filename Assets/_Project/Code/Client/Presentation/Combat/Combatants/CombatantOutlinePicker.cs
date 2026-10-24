using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Stats;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public sealed class CombatantOutlinePicker
    {
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatMark _combatMark;
        private readonly ParryWindowRules _parryWindowRules;

        public CombatantOutlinePicker(
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatMark combatMarkDependency,
            ParryWindowRules parryWindowRulesDependency
        )
        {
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatMark = combatMarkDependency;
            _parryWindowRules = parryWindowRulesDependency;
        }

        public CombatantOutline Pick(GameEntity combatant, CombatCatalogData definitions, uint tick)
        {
            if (_combatInvulnerability.IsInvulnerable(combatant, definitions, tick))
                return CombatantOutline.Invulnerable;

            bool isParrying = _parryWindowRules.IndexOfOpenWindowAt(combatant, definitions, tick) != ParryWindowRules.NO_WINDOW;

            if (isParrying)
                return CombatantOutline.Parrying;

            if (_combatMark.IsMarked(combatant, definitions, tick))
                return CombatantOutline.Marked;

            return CombatantOutline.None;
        }
    }
}
