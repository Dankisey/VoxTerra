using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Net.Input;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public struct PlayerCombatState
    {
        public ushort EquippedWeaponId;

        public CombatActionState Action;

        public uint ActionTargetNetworkId;

        public uint BufferedInputUntilTick;

        public PlayerInputButtons BufferedButtons;

        public float BufferedActionYaw;
    }
}
