namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Как отладочный водитель гоняет существо.</summary>
    public enum CreatureDebugMode
    {
        /// <summary>Стоит на месте: видно стойку и старт с места.</summary>
        Stay = 0,

        /// <summary>Бегает по кругу: видно постоянный поворот.</summary>
        Circle = 1,

        /// <summary>Ходит по прямой туда и обратно: видно ровный шаг и разворот.</summary>
        Line = 2,

        /// <summary>Идёт за игроком и останавливается рядом: видно старты и остановки.</summary>
        FollowPlayer = 3,

        /// <summary>Идёт в точку под прицелом: так его заводят на склон и на ступени.</summary>
        ToCrosshair = 4
    }
}
