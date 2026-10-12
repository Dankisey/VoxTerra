namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>От чего отсчитывается точка ключа: от тела или от якоря, который находит код.</summary>
    /// <remarks>Дорожка мир не ищет: опоры, стену и прицел ей даёт код, а ключ лишь смещается от них.</remarks>
    public enum PoseSpace
    {
        /// <summary>Оси тела от ступней: X вправо, Y вверх, Z вперёд.</summary>
        Body = 0,

        /// <summary>X и Z — в осях тела, Y — высота над землёй под этой точкой.</summary>
        Ground = 1,

        /// <summary>Смещение от места стопы в обычной стойке. Только для стоп.</summary>
        StanceFoot = 2,

        /// <summary>Голова следит за взглядом, а ключ лишь добавляет наклон. Только для головы.</summary>
        Look = 3
    }
}
