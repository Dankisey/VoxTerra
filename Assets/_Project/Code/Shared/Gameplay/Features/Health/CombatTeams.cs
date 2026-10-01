namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Номера команд, у которых есть смысл сверх «союзник — тот же номер».</summary>
    /// <remarks>
    /// Союзника по-прежнему решает только <see cref="TeamRelation"/>. Здесь лишь номер, который
    /// игроку не выдают никогда: так существо не оказывается союзником ни одному игроку, а все
    /// существа союзники друг другу и не задевают своих.
    /// </remarks>
    public static class CombatTeams
    {
        public const byte CREATURES = byte.MaxValue;
    }
}
