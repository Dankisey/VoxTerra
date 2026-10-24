using System;

namespace _Project.Code.Shared.Net.Input
{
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

        SwimDown = 1 << 6
    }
}
