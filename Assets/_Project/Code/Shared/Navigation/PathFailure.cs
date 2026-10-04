namespace _Project.Code.Shared.Navigation
{
    /// <summary>Почему путь до цели не найден; видна в отладке пути.</summary>
    public enum PathFailure : byte
    {
        None = 0,

        /// <summary>Под телом и рядом нет клетки, где оно стоит.</summary>
        StartNotStandable = 1,

        /// <summary>Просмотрено предельное число клеток; путь мог бы найтись дальше.</summary>
        NodeLimit = 2,

        /// <summary>Все достижимые клетки просмотрены, цели среди них нет.</summary>
        Unreachable = 3
    }
}
