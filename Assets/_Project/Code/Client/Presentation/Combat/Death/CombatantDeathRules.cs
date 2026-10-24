namespace _Project.Code.Client.Presentation.Combat.Death
{
    public static class CombatantDeathRules
    {
        public static bool IsDead(GameEntity combatant)
        {
            return combatant != null && combatant.isEnabled && combatant.isDead;
        }
    }
}
