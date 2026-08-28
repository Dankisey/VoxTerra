namespace _Project.Code.Shared.Combat
{
    /// <summary>Стабильные идентификаторы действий симуляции.</summary>
    public enum CombatActionId : ushort
    {
        None = 0,
        Katana = 1,
        Bow = 2,
        Dodge = 3,
        Ability = 4
    }

    /// <summary>Фаза, которая сейчас владеет движением и отменами действия.</summary>
    public enum CombatActionPhase : byte
    {
        Neutral = 0,
        Windup = 1,
        Active = 2,
        Recovery = 3,
        Draw = 4,
        Hold = 5,
        Release = 6,
        Dodge = 7,
        Stagger = 8,
        Dead = 9
    }
}
