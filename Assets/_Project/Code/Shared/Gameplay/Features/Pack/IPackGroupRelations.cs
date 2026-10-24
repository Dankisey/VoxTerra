using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public interface IPackGroupRelations
    {
        MobFactionRelation GetRelation(GameEntity source, GameEntity target);
    }
}
