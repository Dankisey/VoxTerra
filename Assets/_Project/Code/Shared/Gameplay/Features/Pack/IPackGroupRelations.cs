using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Направленное отношение для состава стаи и её общей цели.</summary>
    public interface IPackGroupRelations
    {
        MobFactionRelation GetRelation(GameEntity source, GameEntity target);
    }
}
