using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class TeamRelation
    {
        private readonly MobFactionRules _mobFactionRules;
        private readonly MobProvocation _mobProvocation;
        private readonly TeamAllianceJudge _teamAllianceJudge;

        public TeamRelation(
            MobFactionRules mobFactionRulesDependency,
            MobProvocation mobProvocationDependency,
            TeamAllianceJudge teamAllianceJudgeDependency
        )
        {
            _mobFactionRules = mobFactionRulesDependency;
            _mobProvocation = mobProvocationDependency;
            _teamAllianceJudge = teamAllianceJudgeDependency;
        }

        public bool AreAllies(GameEntity left, GameEntity right)
        {
            return _teamAllianceJudge.AreAllies(left, right);
        }

        public bool AreEnemies(GameEntity source, GameEntity target)
        {
            if (source == target)
                return false;

            if (_mobProvocation.IsProvokedBy(source, target))
                return true;

            return AreEnemiesBySide(source, target);
        }

        public bool AreEnemiesBySide(GameEntity source, GameEntity target)
        {
            if (source == target)
                return false;

            bool isBetweenPlayers = source != null && target != null && source.isPlayer && target.isPlayer;

            if (isBetweenPlayers == false && _mobFactionRules.TryGetRelation(source, target, out MobFactionRelation relation))
                return relation == MobFactionRelation.Hostile;

            return AreAllies(source, target) == false;
        }

        public bool AreAllies(byte leftTeam, byte rightTeam)
        {
            return _teamAllianceJudge.AreAllies(leftTeam, rightTeam);
        }

        public bool Matches(GameEntity source, GameEntity candidate, CombatTargetSide side)
        {
            if (side == CombatTargetSide.Everyone)
                return true;

            if (side == CombatTargetSide.SameFaction)
                return _mobFactionRules.AreSameFaction(source, candidate);

            return side == CombatTargetSide.Allies ? AreAllies(source, candidate) : AreEnemies(source, candidate);
        }
    }
}
