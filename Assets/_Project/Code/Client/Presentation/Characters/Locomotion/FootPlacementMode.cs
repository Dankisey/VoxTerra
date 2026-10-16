namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Сценарий шагателя; состояние каждой стопы и пояса остаётся независимым.</summary>
    public enum FootPlacementMode
    {
        Ground,
        Air,
        Landing,
        StepUp
    }
}
