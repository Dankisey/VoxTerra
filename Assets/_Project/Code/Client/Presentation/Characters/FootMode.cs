namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Что стопа делает в этом кадре.</summary>
    public enum FootMode
    {
        /// <summary>Стоит на земле. Точка не меняется вообще.</summary>
        Planted = 0,

        /// <summary>Идёт по дуге в найденную цель за отведённое время.</summary>
        Stepping = 1,

        /// <summary>Сглаженно тянется к желаемой точке: воздух и прыжок пояса.</summary>
        Chasing = 2
    }
}
