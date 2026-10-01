namespace _Project.Code.Shared.Combat
{
    /// <summary>Стабильные идентификаторы действий симуляции.</summary>
    public enum CombatActionId : ushort
    {
        None = 0,
        Katana = 1,
        Bow = 2,
        Dodge = 3,
        Ability = 4,

        /// <summary>Атака существа: боевое действие из его вида, без связки, слотов и предсказания.</summary>
        CreatureAttack = 5
    }
}
