namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Может ли один игрок задеть другого: помочь, толкнуть, ранить.</summary>
    /// <remarks>
    /// Союзнику помогать можно всегда, а на чужого игрока любой эффект ложится только при
    /// взаимном PvP — иначе без PvP пинок толкал бы, а метка вешалась, хотя урона нет.
    /// Урон строже: своей команде он не проходит даже при PvP. Не игроков это правило не касается.
    /// </remarks>
    public static class PlayerInteraction
    {
        public static bool CanAffect(GameEntity source, GameEntity target)
        {
            bool isBetweenPlayers = IsBetweenPlayers(source, target);

            if (isBetweenPlayers == false || TeamRelation.AreAllies(source, target))
                return true;

            return IsMutualPvP(IsPvPEnabled(source), IsPvPEnabled(target));
        }

        /// <remarks>Без команды урон между игроками не проходит: не бить, пока непонятно.</remarks>
        public static bool CanDamage(GameEntity source, GameEntity target)
        {
            bool isBetweenPlayers = IsBetweenPlayers(source, target);

            if (isBetweenPlayers == false)
                return true;

            bool haveTeams = source.hasTeamId && target.hasTeamId;

            if (haveTeams == false)
                return false;

            return CanPlayerDamagePlayer(
                source.teamId.Value,
                IsPvPEnabled(source),
                target.teamId.Value,
                IsPvPEnabled(target)
            );
        }

        /// <summary>Та же проверка, что <see cref="CanAffect(GameEntity, GameEntity)"/>, по сторонам из полей мостов.</summary>
        public static bool CanAffect(in CombatParty source, in CombatParty target)
        {
            bool isBetweenPlayers = source.IsPlayer && target.IsPlayer;

            if (isBetweenPlayers == false || TeamRelation.AreAllies(source.TeamId, target.TeamId))
                return true;

            return IsMutualPvP(source.IsPvPEnabled, target.IsPvPEnabled);
        }

        /// <summary>Та же проверка, что <see cref="CanDamage(GameEntity, GameEntity)"/>, по сторонам из полей мостов.</summary>
        /// <remarks>Существо PvP не касается: игрок бьёт его и оно бьёт игрока при любом флаге.</remarks>
        public static bool CanDamage(in CombatParty source, in CombatParty target)
        {
            bool isBetweenPlayers = source.IsPlayer && target.IsPlayer;

            if (isBetweenPlayers == false)
                return true;

            return CanPlayerDamagePlayer(source.TeamId, source.IsPvPEnabled, target.TeamId, target.IsPvPEnabled);
        }

        /// <remarks>Та же проверка для тех, кто знает команды из полей моста, а не из сущностей.</remarks>
        public static bool CanPlayerDamagePlayer(byte sourceTeam, bool isSourcePvPEnabled, byte targetTeam, bool isTargetPvPEnabled)
        {
            bool bothWantPvP = IsMutualPvP(isSourcePvPEnabled, isTargetPvPEnabled);
            bool areOpponents = TeamRelation.AreAllies(sourceTeam, targetTeam) == false;

            return bothWantPvP && areOpponents;
        }

        /// <summary>Включён ли PvP у обоих игроков: без этого на чужого не ложится ничего.</summary>
        public static bool IsMutualPvP(bool isSourcePvPEnabled, bool isTargetPvPEnabled)
        {
            return isSourcePvPEnabled && isTargetPvPEnabled;
        }

        private static bool IsBetweenPlayers(GameEntity source, GameEntity target)
        {
            bool isSourcePlayer = source != null && source.isEnabled && source.isPlayer;
            bool isTargetPlayer = target != null && target.isEnabled && target.isPlayer;

            return isSourcePlayer && isTargetPlayer;
        }

        private static bool IsPvPEnabled(GameEntity player)
        {
            return player.hasPvPEnabled && player.pvPEnabled.Value;
        }
    }
}
