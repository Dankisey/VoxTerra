namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public struct AbilityCooldownState
    {
        public byte SlotOneCharges;

        public byte SlotTwoCharges;

        public byte SlotThreeCharges;

        public uint SlotOneReadyAtTick;

        public uint SlotTwoReadyAtTick;

        public uint SlotThreeReadyAtTick;
    }
}
