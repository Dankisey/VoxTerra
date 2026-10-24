using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public sealed class PackGroupRules
    {
        private readonly MobProvocation _mobProvocation;

        public PackGroupRules(MobProvocation mobProvocationDependency)
        {
            _mobProvocation = mobProvocationDependency;
        }

        public bool CanShare(GameEntity left, GameEntity right, IPackGroupRelations relations)
        {
            bool isLeftPeaceful = IsPeaceful(relations.GetRelation(left, right));
            bool isRightPeaceful = IsPeaceful(relations.GetRelation(right, left));

            return isLeftPeaceful && isRightPeaceful;
        }

        public bool IsHostile(GameEntity source, GameEntity target, IPackGroupRelations relations)
        {
            if (_mobProvocation.IsProvokedBy(source, target))
                return true;

            return relations.GetRelation(source, target) == MobFactionRelation.Hostile;
        }

        private bool IsPeaceful(MobFactionRelation relation)
        {
            return relation == MobFactionRelation.Friendly || relation == MobFactionRelation.Neutral;
        }
    }
}
