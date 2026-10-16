namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Какое состояние бойца показывает обводка. Обводка одна, поэтому и состояние одно.</summary>
    public enum CombatantOutline : byte
    {
        None = 0,
        Invulnerable = 1,
        Parrying = 2,
        Marked = 3
    }
}
