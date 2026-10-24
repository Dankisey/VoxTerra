namespace _Project.Code.Client.Presentation.Combat.Death
{
    public sealed class CombatantDeathRules
    {
        public bool IsDead(GameEntity combatant)
        {
            return combatant != null && combatant.isEnabled && combatant.isDead;
        }
    }
}
