namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Как кисти держат то, что в них: по нему слой поворачивает ведущую кисть и ставит вторую.</summary>
    public enum PoseTrackGrip
    {
        /// <summary>Кисти пусты и поворачиваются по телу.</summary>
        EmptyHands = 0,

        /// <summary>Ведущая кисть держит клинок: поворот по направлению и крену клинка.</summary>
        Blade = 1,

        /// <summary>Ведущая кисть держит лук вдоль выстрела, вторая тянет тетиву на нок стрелы.</summary>
        Bow = 2,

        /// <summary>Нужного оружия нет: кисти дорожки не ставятся.</summary>
        NoHands = 3
    }
}
