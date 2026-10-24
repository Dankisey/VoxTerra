using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class TeamAllianceJudge
    {
        private readonly MobFactionRules _mobFactionRules;
        public TeamAllianceJudge(MobFactionRules mobFactionRulesDependency)
        {
            _mobFactionRules = mobFactionRulesDependency;
        }

        public bool AreAllies(GameEntity left, GameEntity right)
        {
            if (left == null || right == null)
                return false;
            if (left == right)
                return true;
            bool isBetweenPlayers = left.isPlayer && right.isPlayer;
            if (isBetweenPlayers == false && _mobFactionRules.TryGetRelation(left, right, out MobFactionRelation relation))
                return relation == MobFactionRelation.Friendly;
            return left.hasTeamId && right.hasTeamId && AreAllies(left.teamId.Value, right.teamId.Value);
        }

        public bool AreAllies(byte leftTeam, byte rightTeam)
        {
            return leftTeam == rightTeam;
        }
    }
}
