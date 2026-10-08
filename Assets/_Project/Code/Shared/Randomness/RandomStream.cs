namespace _Project.Code.Shared.Randomness
{
    /// <summary>Поток случайности: у каждой подсистемы свой.</summary>
    /// <remarks>
    /// Поток входит в ключ броска, поэтому новый бросок в одном потоке не сдвигает выдачу
    /// другого — golden-тесты ИИ переживают правку соседней подсистемы. Номера заданы явно
    /// и не меняются: новый поток получает следующий свободный номер.
    /// </remarks>
    public enum RandomStream : uint
    {
        Patrol = 1,
        AttackChoice = 2,
        Spawn = 3,
        DecisionJitter = 4,
        WaySearch = 5,
        RangedAim = 6
    }
}
