using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public sealed class FactionPackGroupRelations : IPackGroupRelations
    {
        public MobFactionRelation GetRelation(GameEntity source, GameEntity target)
        {
            return MobFactionRules.GetRelation(source, target);
        }
    }
}
