namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Три идентификатора способностей игрока в порядке кнопок.</summary>
    /// <remarks>
    /// <b>Набор принадлежит игроку, а не каталогу.</b> Способности динамические: игрок сам
    /// решает, какую поставить в какой слот, и открываться они будут постепенно, — поэтому
    /// вывести набор из порядка definition в каталоге нельзя ни серверу, ни клиенту. Сервер
    /// берёт стартовый набор из <c>PlayerSettings</c>, кладёт его в сущность и рассылает
    /// полями моста; все остальные читают уже назначенное.
    ///
    /// Ноль в слоте означает «слот пуст», и это рабочее состояние, а не ошибка.
    /// </remarks>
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
