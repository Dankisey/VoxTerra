using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public sealed class FactionPackGroupRelations : IPackGroupRelations
    {
        private readonly MobFactionRules _mobFactionRules;

        public FactionPackGroupRelations(MobFactionRules mobFactionRulesDependency)
        {
            _mobFactionRules = mobFactionRulesDependency;
        }

        public MobFactionRelation GetRelation(GameEntity source, GameEntity target)
        {
            return _mobFactionRules.GetRelation(source, target);
        }
    }
}
