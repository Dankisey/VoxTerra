using System;

namespace _Project.Code.Shared.Net.Input
{
    /// <summary>Кнопки намерения в команде одного тика: боевые и нырок.</summary>
    /// <remarks>
    /// Состояние удержания и факт нажатия едут отдельными масками: луку нужно первое,
    /// а буферу действий — второе. Значения — протокол сети, не переставлять их.
    /// </remarks>
    [Flags]
    public enum PlayerInputButtons : byte
    {
        None = 0,
        PrimaryAttack = 1 << 0,
        Dodge = 1 << 1,
        AbilityOne = 1 << 2,
        AbilityTwo = 1 << 3,
        AbilityThree = 1 << 4,
        SwitchWeapon = 1 << 5,

        /// <summary>Удерживаемая.</summary>
        SwimDown = 1 << 6
    }
}
