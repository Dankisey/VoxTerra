namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Сторона участника боя так, как её знает тот, у кого нет его сущности: из полей моста.</summary>
    /// <remarks>
    /// Нужна предсказанной косметике: у зрителя нет ни <c>TeamId</c>, ни флага игрока в чужих
    /// сущностях, а правило «кто кого может ранить» обязано быть тем же, что на сервере
    /// (<see cref="PlayerInteraction"/>).
    /// </remarks>
    public readonly struct CombatParty
    {
        public readonly byte TeamId;
        public readonly bool IsPlayer;
        public readonly bool IsPvPEnabled;

        private CombatParty(byte teamId, bool isPlayer, bool isPvPEnabled)
        {
            TeamId = teamId;
            IsPlayer = isPlayer;
            IsPvPEnabled = isPvPEnabled;
        }

        public static CombatParty Player(byte teamId, bool isPvPEnabled)
        {
            return new CombatParty(teamId, true, isPvPEnabled);
        }

        /// <remarks>Флага PvP у существа нет: его добровольно включает только игрок.</remarks>
        public static CombatParty Creature(byte teamId)
        {
            return new CombatParty(teamId, false, false);
        }
    }
}
