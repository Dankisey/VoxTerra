namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class PlayerInteraction
    {
        private readonly TeamRelation _teamRelation;

        public PlayerInteraction(TeamRelation teamRelationDependency)
        {
            _teamRelation = teamRelationDependency;
        }

        public bool CanAffect(GameEntity source, GameEntity target)
        {
            bool isBetweenPlayers = IsBetweenPlayers(source, target);

            if (isBetweenPlayers == false || _teamRelation.AreAllies(source, target))
                return true;

            return IsMutualPvP(IsPvPEnabled(source), IsPvPEnabled(target));
        }

        public bool CanDamage(GameEntity source, GameEntity target)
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

        public bool CanPlayerDamagePlayer(byte sourceTeam, bool isSourcePvPEnabled, byte targetTeam, bool isTargetPvPEnabled)
        {
            bool bothWantPvP = IsMutualPvP(isSourcePvPEnabled, isTargetPvPEnabled);
            bool areOpponents = _teamRelation.AreAllies(sourceTeam, targetTeam) == false;

            return bothWantPvP && areOpponents;
        }

        public bool IsMutualPvP(bool isSourcePvPEnabled, bool isTargetPvPEnabled)
        {
            return isSourcePvPEnabled && isTargetPvPEnabled;
        }

        private bool IsBetweenPlayers(GameEntity source, GameEntity target)
        {
            bool isSourcePlayer = source != null && source.isEnabled && source.isPlayer;
            bool isTargetPlayer = target != null && target.isEnabled && target.isPlayer;

            return isSourcePlayer && isTargetPlayer;
        }

        private bool IsPvPEnabled(GameEntity player)
        {
            return player.hasPvPEnabled && player.pvPEnabled.Value;
        }
    }
}
