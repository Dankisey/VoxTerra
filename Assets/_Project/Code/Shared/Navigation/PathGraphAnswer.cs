namespace _Project.Code.Shared.Navigation
{
    /// <summary>Что граф связности ответил на поиск.</summary>
    public enum PathGraphAnswer : byte
    {
        /// <summary>Граф не спрашивали или он не знает: старт, цель или путь заходят туда, где графа нет.</summary>
        Unknown = 0,

        /// <summary>Путь есть; подробный поиск идёт по коридору.</summary>
        Route = 1,

        /// <summary>Пути нет наверняка; подробный поиск ведёт к ближайшей достижимой области.</summary>
        NoRoute = 2
    }
}
