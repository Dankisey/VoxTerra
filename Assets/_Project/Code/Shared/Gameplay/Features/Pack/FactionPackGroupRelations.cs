using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Отдаёт стае отношения фракций из состояния существ; команды PvP здесь не участвуют.</summary>
    public sealed class FactionPackGroupRelations : IPackGroupRelations
    {
        public MobFactionRelation GetRelation(GameEntity source, GameEntity target)
        {
            return MobFactionRules.GetRelation(source, target);
        }
    }
}
