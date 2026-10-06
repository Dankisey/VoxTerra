namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Принадлежность в системе отношений мобов; команды игроков в PvP существуют отдельно.</summary>
    public enum MobFaction : byte
    {
        None = 0,
        Players = 1,
        Creatures = 2,
        Wildlife = 3
    }
}
