namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public readonly struct AbilityLoadout
    {
        public readonly ushort FirstId;
        public readonly ushort SecondId;
        public readonly ushort ThirdId;

        public AbilityLoadout(ushort firstId, ushort secondId, ushort thirdId)
        {
            FirstId = firstId;
            SecondId = secondId;
            ThirdId = thirdId;
        }
    }
}
