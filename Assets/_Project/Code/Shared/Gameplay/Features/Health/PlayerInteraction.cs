namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public static class PlayerInteraction
    {
        public static bool CanAffect(GameEntity source, GameEntity target)
        {
            bool isBetweenPlayers = IsBetweenPlayers(source, target);

            if (isBetweenPlayers == false || TeamRelation.AreAllies(source, target))
                return true;

            return IsMutualPvP(IsPvPEnabled(source), IsPvPEnabled(target));
        }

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

        public static bool CanPlayerDamagePlayer(byte sourceTeam, bool isSourcePvPEnabled, byte targetTeam, bool isTargetPvPEnabled)
        {
            bool bothWantPvP = IsMutualPvP(isSourcePvPEnabled, isTargetPvPEnabled);
            bool areOpponents = TeamRelation.AreAllies(sourceTeam, targetTeam) == false;

            return bothWantPvP && areOpponents;
        }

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
