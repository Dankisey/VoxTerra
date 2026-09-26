namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Номера трёх способностей игрока в порядке кнопок; ноль — пустой слот.</summary>
    /// <remarks>Набор принадлежит игроку, а не каталогу: из порядка definition его не вывести.</remarks>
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
